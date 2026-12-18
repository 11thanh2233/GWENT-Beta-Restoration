using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using GwentGameplay;
using GwentUnity;
using HarmonyLib;
using GameplayVisuals.Battle;
using GwentCore;
using GwentVisuals;

public sealed partial class Rivals
{
    internal sealed class Pick
    {
        public string name;
        public int id,side,tier,power;
    }
    internal sealed class Run
    {
        public int seed,wins,losses,decisions,bonus;
        public List<string> spoils=new List<string>();
        public List<int> defeated=new List<int>();
        public List<int> picks=new List<int>();
        public bool Done {get{return wins>=9||losses>=3;}}
    }
    static Run run;
    static Pick[] library;
    static int arenaOpponent;
    static bool drafting,arenaPlaying;
    static string runFile { get{return Path.Combine(Folder,"arena.json");} }
    internal static Pick[] Offer(Pick[] pool,int seed,int index)
    {
        var random=new System.Random(unchecked(seed+index*7919));
        int roll=random.Next(100);
        int tier=index==26?1:roll<18?8:roll<48?4:2;
        return pool.Where(x=>x.tier==tier).OrderBy(x=>random.Next()).Take(4).ToArray();
    }
    static AppArenaState arenaState;
    static bool startingArena;
    static void NativeArena(HarmonyLib.Harmony h)
    {
        var service=typeof(GOGArenaDataRetriever);
        Patch(h,service,"Initialize","LoadContract");
        Patch(h,service,"HasValidQuest","ActiveContract");
        Patch(h,service,"get_IsDeckCreated","ActiveContract");
        Patch(h,service,"get_IsDeckCompleted","DeckReady");
        Patch(h,service,"GetCardsToSelect","GetOffers");
        Patch(h,service,"SelectCard","PickCard");
        Patch(h,service,"AbandonQuest","Abandon");
        Patch(h,typeof(AppArenaState),"SelectAndEnterState","EnterContract");
        Patch(h,typeof(AppArenaState),"HandleArenaCompleted_Impl","AbandonComplete");
        Patch(h,typeof(AppArenaSelectEncounter_BrowseState),"HandleEncounterSelected","PlayArena");
    }
    static bool ActiveContract(ref bool __result){__result=run!=null;return false;}
    static bool DeckReady(ref bool __result){__result=run!=null && run.picks.Count==27;return false;}
    static CollectionCard CollectionPick(GOGArenaDataRetriever service,int id)
    {
        return (CollectionCard)Call(service,"GetCollectionCard",new CardDefinition(id,false).ToFullId());
    }
    internal static ArenaData Encounters(Run contract,Rival[] pool)
    {
        var data=new ArenaData{MaxLivesCount=3,LivesCount=3-contract.losses,MatchesData=new List<ArenaMatchData>()};
        for(int i=0;i<9;i++) {
            var match=new ArenaMatchData{MatchNum=i+1,IsFinished=i<contract.wins,
                IsPlayable=i==contract.wins && !contract.Done,IsLocked=i>contract.wins};
            if(i<contract.defeated.Count && contract.defeated[i]>0) {
                var bot=pool[contract.defeated[i]-1];
                match.OpponentId=botBase+(ulong)bot.id;match.OpponentName=bot.name;match.AvatarId=bot.avatar;
            }
            data.MatchesData.Add(match);
        }
        return data;
    }
    static bool LoadContract(GOGArenaDataRetriever __instance,Action __0,ref ArenaData ____arenaData)
    {
        if(library==null)library=JsonConvert.DeserializeObject<Pick[]>(File.ReadAllText(Path.Combine(Folder,"draft.json")));
        run=File.Exists(runFile)?JsonConvert.DeserializeObject<Run>(File.ReadAllText(runFile)):new Run{seed=dice.Next()};
        while(run.defeated.Count<run.wins)run.defeated.Insert(0,0);
        SaveLocal(runFile,run);
        var data=Encounters(run,roster);
        data.DeckData=new CollectionDeck((ulong)run.seed+1,"Arena",EFactionId.Neutral,new ArenaDeckValidatorRuleSet());
        for(int i=0;i<run.picks.Count;i++) {
            var card=CollectionPick(__instance,run.picks[i]);
            if(i==26)data.DeckData.SetLeaderCard(card);
            else data.DeckData.AddCard(card);
        }
        ____arenaData=data;
        Call(__instance,"set_IsInitialized",true);
        tasks.Enqueue(__0);
        return false;
    }
    static bool GetOffers(GOGArenaDataRetriever __instance,Action<List<CollectionCard>> __0)
    {
        var cards=run.picks.Count>=27?new List<CollectionCard>():
            Offer(library,run.seed,run.picks.Count).Select(c=>CollectionPick(__instance,c.id)).ToList();
        tasks.Enqueue(()=>__0(cards));return false;
    }
    static bool PickCard(GOGArenaDataRetriever __instance,CollectionCard __0,Action<List<CollectionCard>> __1,ArenaData ____arenaData)
    {
        int id=__0.Definition.TemplateId;
        if(run.picks.Count>=27||!Offer(library,run.seed,run.picks.Count).Any(x=>x.id==id))return false;
        run.picks.Add(id);
        SaveLocal(runFile,run);
        if(run.picks.Count==27)____arenaData.DeckData.SetLeaderCard(__0);
        else ____arenaData.DeckData.AddCard(__0);
        return GetOffers(__instance,__1);
    }
    static bool EnterContract(AppArenaState __instance)
    {
        arenaState=__instance;
        startingArena=false;
        if(run.Done) FinishContract(false);
        else if(run.picks.Count==27 && run.wins>run.decisions)ChooseSpoils(__instance);
        else Call(__instance,"SelectAndEnterState_Impl");
        return false;
    }
    internal static Pick Upgrade(Run contract,Pick[] pool,out int index)
    {
        var random=new System.Random(unchecked(contract.seed+contract.wins*4523));
        var eligible=pool.Where(p=>p.tier==2 && contract.picks.Take(26).Contains(p.id)).ToArray();
        if(eligible.Length==0)eligible=pool.Where(p=>p.tier!=1 && contract.picks.Take(26).Contains(p.id)).ToArray();
        var old=eligible[random.Next(eligible.Length)];
        index=contract.picks.IndexOf(old.id);
        int tier=contract.wins%3==0 || contract.wins>=7?8:4;
        return pool.Where(p=>p.tier==tier && !contract.picks.Contains(p.id))
            .OrderByDescending(p=>random.Next(12)+(p.side==old.side?5:0)+(p.side==pool.First(x=>x.id==contract.picks[26]).side?4:0)).First();
    }
    static void ChooseSpoils(AppArenaState state)
    {
        int slot;
        var card=Upgrade(run,library,out slot);
        var old=library.First(x=>x.id==run.picks[slot]);
        int fee=run.wins%3==0?75:35;
        var popup=GwentUIManager.Instance.PopupManager.ShowYesNoPopup("Arena  /  Victory "+run.wins,
            "Trade "+old.name+" for "+card.name+"?  Choose No to keep your deck and bank "+fee+" extra ore on contract completion.",false,false,false);
        popup.OnDialogClosed.AddListener(answer=>{
            bool trade=answer==CrimsonUI.PopupData.EResult.Yes;
            if(trade)run.picks[slot]=card.id;else run.bonus+=fee;
            run.spoils.Add(trade?card.name:fee+" ore");
            run.decisions=run.wins;
            SaveLocal(runFile,run);
            if(trade)Call(state,"ReturnToMainMenu");
            else Call(state,"SelectAndEnterState_Impl");
        },false,0);
    }
    static bool PlayArena(ArenaMatchData __0)
    {
        if(__0==null||__0.IsFinished)return true;
        if(!__0.IsPlayable||startingArena||run.Done||run.picks.Count!=27)return false;
        startingArena=true;
        tasks.Enqueue(()=>{
            try {
                bool boss=run.wins%3==2;
                int target=Math.Min(21,Math.Max(ladder.Rank+run.wins,2+run.wins*2)+(boss?3:0));
                var choices=roster.Where(r=>!run.defeated.Contains(r.id) && Math.Abs(r.rank-target)<=2).ToArray();
                if(choices.Length==0)choices=roster.Where(r=>!run.defeated.Contains(r.id)).OrderBy(r=>Math.Abs(r.rank-target)).Take(100).ToArray();
                found=choices[new System.Random(unchecked(run.seed+run.wins*237+run.losses)).Next(choices.Length)];
                ranked=false;drafting=launching=true;
                var battle=BattleDefinitionHolder.Instance.GetRandomPracticeBattle();
                battle=BattleDefinitionFactory.Create(battle).SetPlayerInfoGOG(EPlayerId.P1).SetVanityCurrent(EPlayerId.P1);
                BattleDefinitionFactory.Create(battle).SetDeckCurrent(EPlayerId.P1);
                var game=BattleSetupFactory.Create((EGameplaySetupMode)0,battle);
                if(!arenaPlaying)throw new InvalidOperationException("Draft was not applied");
                GwentApp.Instance.SetBattle(game);
                Call(arenaState,"OnMatchFound");
            }catch(Exception e){
                startingArena=arenaPlaying=false;
                MelonLoader.MelonLogger.Error(e);
                Notify("Could not load the Arena match. Your draft is saved.");
            }finally{found=null;drafting=launching=false;}
        });
        return false;
    }
    static bool Abandon(Action __0){tasks.Enqueue(__0);return false;}
    static bool AbandonComplete(){FinishContract(true);return false;}
    static void FinishContract(bool abandoned)
    {
        var archive=Path.Combine(Folder,"contracts");
        Directory.CreateDirectory(archive);
        string path=Path.Combine(archive,run.seed+".json");
        if(!File.Exists(path)) SaveLocal(path,run);
        File.Delete(runFile);
        string reward=abandoned?"Contract abandoned.":"One keg and "+(run.wins*20+run.bonus)+" ore on your next Solo launch.";
        var panel=GwentUIManager.Instance.PopupManager.ShowAcceptPopup("Arena",run.wins+" wins, "+run.losses+" losses.  "+reward,false,false,false);
        panel.OnDialogClosed.AddListener(result=>Call(arenaState,"ReturnToMainMenu"),false,0);
    }
    static bool ArenaPane(AppMainMenuMultiplayerState __instance)
    {
        try {
            var panel=AccessTools.Field(__instance.GetType(),"m_Window").GetValue(__instance);
            var create=AccessTools.Method(typeof(MainMenuSectionState),"CreatePane");
            var args=create.GetParameters();
            create.Invoke(__instance,new object[]{panel,Enum.ToObject(args[1].ParameterType,1000),
                new Action(()=>Call(__instance,"<OnArenaPanePressed>m__0")),Enum.ToObject(args[3].ParameterType,260)});
        } catch(Exception e){MelonLoader.MelonLogger.Warning("Arena pane: "+e.Message);}
        return false;
    }
    internal static BattleDeck DraftDeck(List<int> picks,Pick[] pool)
    {
        var leader=pool.First(x=>x.id==picks[26]);
        return new BattleDeck((EFactionId)leader.side,new CardDefinition(leader.id,false),
            picks.Take(26).Select(x=>new CardDefinition(x,false)).ToList(),"Solo Arena");
    }
    static BattleDeck BotDraft(Rival r)
    {
        var picks=new List<int>();
        int seed=unchecked(run.seed+r.id*13+run.wins*101);
        var random=new System.Random(seed);
        for(int i=0;i<26;i++) {
            var options=Offer(library,seed,i);
            if(run.wins%3==2 && i%6==0)
                options=library.Where(c=>c.tier==8).OrderBy(c=>random.Next()).Take(4).ToArray();
            picks.Add(options.OrderByDescending(c=>c.power+(c.side==r.side?4:0)+(Array.IndexOf(r.cards,c.id)>=0?5:0)+random.Next(6)).First().id);
        }
        picks.Add(r.leader);
        return DraftDeck(picks,library);
    }
}
