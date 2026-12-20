using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MelonLoader;
using HarmonyLib;
using Newtonsoft.Json;
using GameplayVisuals.Battle;
using GwentGameplay;
using GwentGameplay.AI;
using GwentVisuals;
using GwentCore;

[assembly: MelonInfo(typeof(Rivals), "GWENT Beta Restoration", "4.7.0", "GWENT Beta Restoration contributors")]
[assembly: MelonGame("CDProjektRED", "Gwent")]

public sealed partial class Rivals : MelonMod
{
    internal sealed class Rival
    {
        public string name, faction, theme, plan, bias, persona, difficulty, pace, trait, division;
        public int id, rank, level, side, leader, depth, lead, deficit;
        public int[] cards, early, late;
        public ulong avatar, border, title;
        public float hand, seconds, risk;
        public int rating,core;
        public Rival ForTale(Rival host,Tale t){
            var bot=(Rival)MemberwiseClone();
            bot.name=host.name;
            bot.avatar=host.avatar;bot.border=host.border;bot.title=host.title;
            bot.lead=t.lead;
            bot.theme=t.name;
            return bot;
        }
    }
    sealed class PracticeAI : AIPersonality
    {
        public Rival Profile;
        public int turn,previousGap,lines;
        public float nextLine;
    }

    static string Folder;
    static Rival[] roster;
    [ThreadStatic] static BattleDefinition pending;
    [ThreadStatic] static Rival current;
    [ThreadStatic] static PlayerInfo opponent;

    bool initialized;
    public override void OnLateUpdate()
    {
        if (initialized) { TickQueue(); if(ladder!=null) TickSeason(); return; }
        // Installing the factory patches invokes its static settings reader.
        try { if (RedTools.GwentSettings.Instance == null) return; }
        catch (Exception) { return; }
        initialized=true;
        Install();
    }
    static void Install()
    {
        try
        {
            Folder=Path.Combine(Directory.GetParent(UnityEngine.Application.dataPath).FullName,@"UserData\Rivals");
            roster = JsonConvert.DeserializeObject<Rival[]>(File.ReadAllText(Path.Combine(Folder,"roster.json")));
            if (roster.Length != 10000 || roster.Any(x => x.cards.Length != 25)) throw new InvalidDataException("Unexpected roster");
            var h = new HarmonyLib.Harmony("solo.rivals.beta432");
            h.Patch(AccessTools.Method(typeof(BaseEvaluator),"GetGenericPreferenceScore"),postfix:Hook("ScorePlay"));
            h.Patch(AccessTools.Method(typeof(BattleDefinitionHolder),"GetRandomPracticeBattle"),postfix:Hook("Mark"));
            h.Patch(AccessTools.Method(typeof(BattleSetupFactory),"GetPersonalityForPlayerSettings"),
                prefix:Hook("UseProfile"),postfix:Hook("Tune"));
            h.Patch(AccessTools.Method(typeof(BattleSetupFactory),"CreateVsAI"),prefix:Hook("Prepare"),finalizer:Hook("Clear"));
            h.Patch(AccessTools.Method(typeof(AIPlayer),"OnPlayCardRequestReceived"),prefix:Hook("Think"));
            MelonLogger.Msg("Loaded " + roster.Length + " Practice rivals.");
        }
        catch(Exception e) { MelonLogger.Error("Practice rivals unavailable: "+e); return; }
        try { LocalMenus(); } catch(Exception e) { MelonLogger.Error("Queue unavailable: "+e); }
    }

    static HarmonyMethod Hook(string name) { return new HarmonyMethod(typeof(Rivals),name); }
    static BattleDefinition chapterBattle;
    static void Mark(ref BattleDefinition __result) {
        if(chapterBattle)UnityEngine.Object.Destroy(chapterBattle);
        if(launching && mission!=null && __result)
            __result=chapterBattle=UnityEngine.Object.Instantiate(__result);
        pending=__result;
    }
    static void Clear() { current = null; opponent = null; }

    static string lastPool;
    static Rival[] order;
    static int position;
    internal static Rival Choose(string folder,Rival[] pool)
    {
        var filter=File.ReadAllText(Path.Combine(folder,"select.txt")).Trim().ToLowerInvariant();
        return filter=="off" ? null : Draw(folder,pool,filter,"practice");
    }

    internal static Rival Draw(string folder,Rival[] pool,string filter,string mode)
    {
        string path=Path.Combine(folder,mode+"-10000.txt");
        string key=path+":"+filter;
        if(lastPool!=key || position>=order.Length)
        {
            var choices=pool.Where(x=>filter=="random" || filter=="" || filter==x.id.ToString()
                || filter=="rank "+x.rank || filter==x.name.ToLowerInvariant() || filter==x.theme.ToLowerInvariant()
                || filter==x.faction.ToLowerInvariant() || filter==x.plan.ToLowerInvariant()
                || filter==x.trait.ToLowerInvariant() || filter==x.pace.ToLowerInvariant()
                || filter==x.division.ToLowerInvariant() || filter==x.difficulty.ToLowerInvariant()).ToArray();
            if(choices.Length==0) throw new InvalidDataException("Unknown selector: "+filter);
            if(choices.Length==1) {lastPool=null;return choices[0];}
            var saved=File.Exists(path)? File.ReadAllLines(path):new string[0];
            int seed=0,offset=0;
            if(saved.Length!=3 || saved[0]!=filter || !int.TryParse(saved[1],out seed) ||
               !int.TryParse(saved[2],out offset) || offset<0 || offset>=choices.Length)
            { seed=dice.Next(); offset=0; }
            var random=new Random(seed);
            for(int i=choices.Length-1;i>0;i--) {
                int j=random.Next(i+1);
                var tmp=choices[i];choices[i]=choices[j];choices[j]=tmp;
            }
            lastPool=key;
            position=offset;
            order=choices;
            rotationSeed=seed;
        }
        var result=order[position++];
        File.WriteAllText(path,filter+"\n"+rotationSeed+"\n"+position);
        return result;
    }
    static int rotationSeed;

    internal static BattleDeck MakeDeck(Rival r)
    {
        return new BattleDeck((EFactionId)r.side, new CardDefinition(r.leader,false),
            r.cards.Select(c=>new CardDefinition(c,false)).ToList(), r.theme);
    }

    internal static PlayerInfo MakeInfo(Rival r, PlayerVanityData original)
    {
        var vanity = new PlayerVanityData(original) { AvatarId=r.avatar, BorderId=r.border, TitleId=r.title };
        return new PlayerInfo(r.name, "", r.level, r.rating, r.rank, vanity, r.persona);
    }

    static void Prepare(BattleDefinition __0)
    {
        bool practice = ReferenceEquals(pending,__0);
        pending = null;
        Clear();
        if (!practice || __0 == null) return;
        try
        {
            ratedMatch=null;
            var r=launching?found:Choose(Folder,roster);
            if(r==null) return;
            activeTale=null;
            if(launching && mission!=null){
                activeTale=mission;
                r=r.ForTale(r,mission);
                if(mission.group=="Puzzle")__0.Settings.P1.Deck=MakeDeck(Loan(mission,roster));
                Formation(mission,__0.Settings);
            }
            else if(launching && !ranked && !drafting && r==challenge && taleHost==r.id && selectedTale!=null){
                activeTale=selectedTale;
                r=roster[activeTale.bot-1].ForTale(r,activeTale);
            }
            var player=__0.Settings.P2;
            var info=MakeInfo(r,player.Info.Vanity ?? PlayerVanityData.MOCKUP_DEFAULT_VANITY_DATA);
            arenaPlaying=false;
            var deck=drafting && launching?BotDraft(r):MakeDeck(r);
            if(drafting && launching) {
                __0.Settings.P1.Deck=DraftDeck(run.picks,library);
                arenaPlaying=true;arenaOpponent=r.id;
            }
            player.Info=opponent=info;
            player.Deck=deck;
            scoreLine=rankLine=null;
            roundSource=null;
            current=r;
            if(ladder!=null) Remember(r);
            if(launching && ranked) ratedMatch=r;
            if(launching && !ranked) challenge=null;
            MelonLogger.Msg("Practice #"+r.id+" "+r.name+" | rank "+r.rank+" | "+r.theme+" | "+r.plan);
        }
        catch(Exception e) { MelonLogger.Warning("Using standard practice: "+e.Message); }
    }

    static void UseProfile(ref PlayerInfo __0) { if(current!=null) __0=opponent; }

    static void Tune(ref AIPersonality __result)
    {
        if(current==null) return;
        if(__result==null) { MelonLogger.Warning("Missing personality: "+current.persona); return; }
        try {
            __result = MakeAI(current,__result);
            MelonLogger.Msg("Applied "+current.difficulty+" AI to #"+current.id+" with "+current.depth+" search depth.");
        }
        catch(Exception e) { MelonLogger.Warning("Using standard AI: "+e.Message); }
    }

    static void ScorePlay(AIPersonality ___m_Personality, Card __1, Node __2, ref float __result)
    {
        var personality=___m_Personality as PracticeAI;
        if(personality==null || __1==null || __2==null) return;
        var player=__2.ExecutingPlayer;
        if(player==null || player.Id!=EPlayerId.P2) return;
        int id=__1.Definition.TemplateId;
        var r=personality.Profile;
        if(Array.IndexOf(r.early,id)<0 && Array.IndexOf(r.late,id)<0) return;
        int hand=player.GetCardsInLocation(ELocation.Hand,false).Count;
        int gap=player.CurrentScore-player.OpponentPlayer.CurrentScore;
        __result+=Timing(r,id,hand,gap);
    }

    internal static float Seconds(Rival r,int hand,int gap,int turn)
    {
        float jitter=((r.id*17+turn*37)%101-50)/50f;
        float pause=r.pace=="Variable"?0.64f:0.14f;
        float close=Math.Abs(gap)<=5?0.25f:0;
        float reserve=hand<=3?0.22f:0;
        if(r.trait=="Planner" && hand>=6) pause+=0.15f;
        if(r.trait=="Closer" && hand<=3) reserve+=0.4f;
        if(r.trait=="Bluffer" && gap>0) close+=0.5f;
        return Math.Max(0.55f,Math.Min(4.2f,r.seconds+close+reserve+jitter*pause));
    }

    static void Think(AIPlayer __instance)
    {
        var ai=__instance.Personality as PracticeAI;
        if(ai==null || __instance.Id!=EPlayerId.P2 || __instance.OpponentPlayer==null) return;
        ai.MaxTimeAllowed=Seconds(ai.Profile,__instance.GetCardsInLocation(ELocation.Hand,false).Count,
            __instance.CurrentScore-__instance.OpponentPlayer.CurrentScore,++ai.turn);
        if(ladder!=null) Speak(ai,__instance.CurrentScore-__instance.OpponentPlayer.CurrentScore,
            __instance.GetCardsInLocation(ELocation.Hand,false).Count);
    }

    internal static float Timing(Rival r,int id,int hand,int gap)
    {
        bool setup=Array.IndexOf(r.early,id)>=0;
        if(!setup && Array.IndexOf(r.late,id)<0) return 0;
        // Score simulated moves, never force a play or inspect hidden enemy cards.
        float runway=Math.Min(1f,hand/7f);
        float priority=setup ? runway : 1f-runway;
        if(r.plan=="Tempo" && gap<0 && !setup) priority+=0.35f;
        if(r.plan=="Pressure" && gap<6 && setup) priority+=0.30f;
        if(r.plan=="Patience" && !setup && hand>3) priority-=0.2f*r.hand;
        if(r.plan=="Carryover" && setup && hand>=3) priority+=0.30f;
        if(r.plan=="Counterplay" && !setup && gap<0) priority+=0.30f;
        float nerve=r.risk*0.45f;
        switch(r.trait)
        {
            case "Opportunist": if(Math.Abs(gap)<6 && !setup) priority+=nerve; break;
            case "Planner": if(setup && hand>=5) priority+=nerve; break;
            case "Bluffer": if(!setup && gap>0) priority-=nerve; break;
            case "Conserver": if(hand>=4 && !setup) priority-=nerve; break;
            case "Brawler": if(gap<0) priority+=nerve; break;
            case "Gambler": priority+=((id+hand+r.id)%3-1)*nerve*0.6f; break;
            case "Closer": if(!setup && hand<=3) priority+=nerve; break;
            case "Tactician": if(!setup && gap<0 && gap>=-12) priority+=nerve; break;
            case "Builder": if(setup && gap>=0) priority+=nerve; break;
            case "Raider": if(setup && gap<4) priority+=nerve; break;
        }
        return (priority-0.3f)*(0.6f+r.rank*0.14f);
    }

    internal static AIPersonality MakeAI(Rival r, AIPersonality source)
    {
        // Beta Clone() returns the original object. Resolve inherited values into a fresh personality.
        var ai = new PracticeAI { Profile=r };
        foreach(var field in typeof(AIPersonality).GetFields(BindingFlags.Public|BindingFlags.Instance))
        {
            if(field.IsInitOnly || field.Name=="Parent" || field.Name=="ParentName") continue;
            var inherited = typeof(AIPersonality).GetProperty(field.Name+"Inherited");
            field.SetValue(ai,inherited==null ? field.GetValue(source) : inherited.GetValue(source,null));
        }
        ai.Name=r.name;
        ai.Faction=(EFactionId)r.side;
        ai.IntendedDifficultyLevel=(ECombatDifficulty)Enum.Parse(typeof(ECombatDifficulty),r.difficulty);
        ai.DepthOfChecking=r.depth;
        ai.TreeSearchType=AITreeSearchType.AlphaBeta;
        ai.AllowPruning=r.depth>1;
        ai.MaxTimeAllowed=r.seconds;
        ai.FirstRoundWinPointDiffBeforePassingThreshold=r.lead;
        ai.FirstRoundLosePointDiffBeforePassingThreshold=r.deficit;
        ai.NumCardsInHandScoringWeight=r.hand;
        ai.CanDryPassOnRound2=r.plan=="Patience" || r.plan=="Carryover";
        ai.PointDiffScoringWeight=r.plan=="Tempo"?1.9f:1.1f;
        ai.PointDiffBetweenRoundsScoringWeight=r.plan=="Carryover"?2f:1.1f;
        ai.SemanticEvaluatorScoringWeight=1f+0.045f*r.rank;
        ai.PlayingIntoHazardsPreference=-4f-0.2f*r.rank;
        ai.GoldPreference=r.plan=="Patience"?-1f:0;
        ai.UnitCardPreference=r.plan=="Pressure"?1.15f:0;
        ai.EventCardPreference=r.plan=="Counterplay"?1.25f:0;
        ai.WeatherCardPreference=0;
        ai.LeaderPreference=0;
        ai.MeleePreference=0;
        ai.PlayingIntoBoonsPreference=2;
        ai.BronzePreference=0;
        ai.NumCardsInGraveyardScoringWeight=0.8f;
        ai.DisloyalCardPreference=0;
        ai.SiegePreference=0;
        ai.AmbushCardPreference=0;
        ai.RowStackingPreference=-0.15f;
        ai.WinPointDiffBeforePassingThreshold=r.lead+(r.trait=="Raider"?4:0);
        ai.LosePointDiffBeforePassingThreshold=r.deficit+(int)(4*r.risk);
        switch(r.trait)
        {
            case "Bluffer": ai.CanDryPassOnRound2=true; ai.FirstRoundWinPointDiffBeforePassingThreshold-=3; break;
            case "Brawler": ai.FirstRoundLosePointDiffBeforePassingThreshold+=5; break;
            case "Planner": ai.BronzePreference+=0.75f; break;
            case "Conserver": ai.GoldPreference-=1.25f; ai.LeaderPreference-=1; break;
            case "Closer": ai.LeaderPreference-=1.4f; break;
            case "Builder": ai.UnitCardPreference+=0.7f; break;
            case "Tactician": ai.EventCardPreference+=0.7f; break;
            case "Opportunist": ai.SilverPreference+=0.55f; break;
            case "Raider": ai.FirstRoundWinPointDiffBeforePassingThreshold+=4; break;
            case "Gambler": ai.PlayingIntoHazardsPreference+=r.risk*2; break;
        }
        switch(r.bias)
        {
            case "ambush": ai.AmbushCardPreference+=2.2f; break;
            case "movement": ai.RowStackingPreference=-0.5f; break;
            case "damage": ai.UnitEventCardPreference+=1.3f; break;
            case "scorch": ai.EventCardPreference+=1.1f; break;
            case "draw": ai.LeaderPreference+=0.55f; break;
            case "items": ai.EventCardPreference+=1f; break;
            case "witchers": case "coven": ai.SilverPreference+=1.2f; break;
            case "theft": ai.DisloyalCardPreference+=0.8f; break;
            case "nova": ai.GoldPreference-=0.7f; break;
            case "singleton": ai.SilverPreference+=0.4f; break;
            case "weather": ai.WeatherCardPreference=2.1f; ai.PlayWeatherOntoWeatherPreference=-25; break;
            case "boons": ai.PlayingIntoBoonsPreference=4; ai.RowStackingPreference=0.35f; break;
            case "consume": ai.UnitCardPreference+=1; ai.MeleePreference=0.6f; break;
            case "spies": ai.DisloyalCardPreference=2.2f; ai.NumCardsInHandScoringWeight+=0.4f; break;
            case "reveal": ai.LeaderPreference=1.25f; ai.CloseScoresPreference=0.75f; break;
            case "spells": ai.EventCardPreference+=1.45f; break;
            case "siege": ai.SiegePreference=0.7f; ai.UnitCardPreference+=1; break;
            case "armor": ai.UnitCardPreference+=0.85f; ai.PlayingIntoBoonsPreference=3.2f; break;
            case "hand": ai.NumCardsInHandScoringWeight+=0.8f; ai.GoldPreference-=0.4f; break;
            case "swarm": ai.UnitCardPreference+=1.4f; ai.BronzePreference=0.6f; break;
            case "wounds": ai.PointDiffBetweenRoundsScoringWeight+=0.8f; ai.RowStackingPreference=0.25f; break;
            case "clan": ai.BronzePreference=1.2f; ai.PointDiffBetweenRoundsScoringWeight+=0.5f; break;
            case "grave": ai.NumCardsInGraveyardScoringWeight=1.75f; ai.LeaderPreference=1.4f; break;
        }
        return ai;
    }
}

