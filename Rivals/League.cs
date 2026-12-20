using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GwentGameplay;
using GwentGameplay.AI;
using GwentUnity.Vanity.Taunts;
using GwentUnity;
using GwentVisuals;
using HarmonyLib;
using MelonLoader;
using Newtonsoft.Json;
using UnityEngine;
using Random=System.Random;

public sealed partial class Rivals
{
    internal sealed class Ladder
    {
        public int rating=1300, wins, losses, draws, lastId;
        public int Rank { get { return 1+(rating-1000)/100; } }
        public int Finish(int rivalRating,double score)
        {
            var expected=1/(1+Math.Pow(10,(rivalRating-rating)/400.0));
            int before=rating;
            rating=Math.Max(1000,Math.Min(3099,rating+(int)Math.Round(80*(score-expected))));
            if(score==1) wins++; else if(score==0) losses++; else draws++;
            return rating-before;
        }
    }

    static readonly Random dice=new Random();
    static string ladderFile { get { return Path.Combine(Folder,"ladder.json"); } }
    static string history { get { return Path.Combine(Folder,"history.tsv"); } }
    static Ladder ladder;
    static readonly string[] divisions=new string[22];
    static MatchSetupVSAIConfigData localSetup;
    static AppMatchSetupState waiting;
    static bool ranked, launching, menu;
    static Rival found, ratedMatch;
    static float deadline;
    static CrimsonUI.PopupData spinner;
    static readonly MethodInfo startMatch=AccessTools.Method(typeof(AppMatchSetupState),"HandleStartMatch");

    sealed class Profile { public string username,server_ip,gwent_path; }
    internal static bool IsSolo(string config,string game)
    {
        if(!File.Exists(config)) return false;
        var p=JsonConvert.DeserializeObject<Profile>(File.ReadAllText(config));
        return p!=null && p.username=="Solo" && p.server_ip=="127.0.0.1" &&
            String.Equals(p.gwent_path,game.TrimEnd('\\','/'),StringComparison.OrdinalIgnoreCase);
    }

    static string displayName="Solo";
    internal static string PlayerName(string value){
        string name=(value??"").Trim();
        return System.Text.RegularExpressions.Regex.IsMatch(name,@"^[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd} _.-]{0,15}$")?name:"Solo";
    }
    static void PlayerLabel(ref string __result){__result=displayName;}
    static void LocalMenus()
    {
        string file=Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE"),
            @"AppData\LocalLow\CDProjektRED\Gwent\Gwent Beta Launcher\gwent_launcher.json");
        if(!IsSolo(file,Directory.GetParent(UnityEngine.Application.dataPath).FullName)) return;
        Season saved=null;
        if(File.Exists(seasonFile)) {
            try {saved=JsonConvert.DeserializeObject<Season>(File.ReadAllText(seasonFile));}
            catch(JsonException) {saved=JsonConvert.DeserializeObject<Season>(File.ReadAllText(seasonFile+".bak"));}
        }
        StartSeason(roster,saved,DateTime.UtcNow.Ticks);
        if(saved==null) {
            if(File.Exists(history)) foreach(var line in File.ReadAllLines(history)) {
                var fields=line.Split('\t');
                int id,change;
                if(fields.Length==7 && int.TryParse(fields[1],out id) && id>=1 && id<=roster.Length && int.TryParse(fields[5],out change))
                    Result(id-1,fields[4]=="Win"?0:fields[4]=="Loss"?1:.5,-change);
            }
            SaveLocal(seasonFile,season);
        }
        ladder=File.Exists(ladderFile)? JsonConvert.DeserializeObject<Ladder>(File.ReadAllText(ladderFile)) : new Ladder();
        if(ladder==null || ladder.rating<1000 || ladder.rating>3099) throw new InvalidDataException("Invalid local rating");
        CheckMonth();
        var h=new HarmonyLib.Harmony("solo.rivals.queue432");
        var panel=typeof(AppMainMenuMultiplayerState);
        var setup=typeof(AppMatchSetupState);
        h.Patch(AccessTools.Method(typeof(AppMatchState),"HandleGameEnded"),postfix:Hook("Record"));
        h.Patch(AccessTools.Method(setup,"OnLeaveState"),prefix:Hook("Leave"));
        h.Patch(AccessTools.Method(setup,"HandleBackRequested"),prefix:Hook("Cancel"));
        h.Patch(startMatch,prefix:Hook("Queue"));
        h.Patch(AccessTools.Method(panel,"OnEnterState"),postfix:Hook("EnterMenu"));
        h.Patch(AccessTools.Method(panel,"OnLeaveState"),prefix:Hook("ExitMenu"));
        h.Patch(AccessTools.Method(panel,"OnCasualPanelPressed"),prefix:Hook("Casual"));
        h.Patch(AccessTools.Method(panel,"OnRankedPanelPressed"),prefix:Hook("Ranked"));
        // This pane now opens our own local ladder, independent of the retired seasons.
        h.Patch(AccessTools.Method(panel,"ShouldEnableRankedPane"),postfix:Hook("EnableLocalPane"));
        h.Patch(AccessTools.Method(panel,"ShouldEnableLeaderboardPane"),postfix:Hook("EnableLocalPane"));
        h.Patch(AccessTools.Method(panel,"CreateArenaPane"),prefix:Hook("ArenaPane"));
        h.Patch(AccessTools.Method(typeof(AIModule_TreeSearch),"DoCardChoicesRequest"),prefix:Hook("Choices"));
        h.Patch(AccessTools.Method(typeof(TauntsManager),"Initialize"),postfix:Hook("VoiceReady"));
        NativeMenus(h);
        try{
            string nameFile=Path.Combine(Folder,"display-name.txt");
            if(File.Exists(nameFile))displayName=PlayerName(File.ReadAllText(nameFile));
            h.Patch(AccessTools.Method(typeof(ProfileManager),"get_NameToDisplay"),postfix:Hook("PlayerLabel"));
        }catch(Exception e){MelonLogger.Warning("Profile label: "+e.Message);}
        InstallChapters(h);
        MelonLogger.Msg("Solo matchmaking ready. Casual and Ranked use local AI.");
    }

    static void EnableLocalPane(ref bool __result) { __result=true; }
    static void EnterMenu(AppMainMenuMultiplayerState __instance) { menu=true; multi=__instance; ArmCheck(); }
    static void ExitMenu() { menu=false; }
    static bool Casual(AppMainMenuMultiplayerState __instance,AppMatchSetupState ___m_MatchSetupState)
    { return OpenQueue(__instance,___m_MatchSetupState,false); }
    static bool Ranked(AppMainMenuMultiplayerState __instance,AppMatchSetupState ___m_MatchSetupState)
    { return OpenQueue(__instance,___m_MatchSetupState,true); }

    static bool OpenQueue(AppMainMenuMultiplayerState panel,AppMatchSetupState setup,bool competitive)
    {

        ranked=competitive;
        drafting=false;
        localSetup=new MatchSetupVSAIConfigData(competitive?"mainmenu_ranked_title":"mainmenu_casual_title",
            competitive? MatchSetupCenterImage.EImage.Ranked : MatchSetupCenterImage.EImage.Casual,null);
        setup.SetMatchConfig(localSetup);
        AccessTools.Method(typeof(AppMainMenuMultiplayerState),"PlayMultiplayer").Invoke(panel,null);
        return false;
    }

    internal static Rival Match(Rival[] pool,Ladder record,Random random)
    {
        int target=record.Rank;
        var near=pool.Where(x=>Math.Abs(x.rank-target)<=2 && x.id!=record.lastId).ToArray();
        return near[random.Next(near.Length)];
    }

    static bool Queue(AppMatchSetupState __instance, MatchSetupConfigData ___m_MatchSetupConfig)
    {
        if(launching || localSetup==null || !ReferenceEquals(___m_MatchSetupConfig,localSetup)) return true;
        if(waiting!=null) return false;
        try {
            found=mission!=null?roster[mission.bot-1]:ranked||drafting? Match(roster,ladder,dice) : (challenge ?? Draw(Folder,roster,"random","casual"));
            deadline=mission!=null?Time.realtimeSinceStartup:Time.realtimeSinceStartup+2f+(float)dice.NextDouble()*2;
            waiting=__instance;
            if(mission==null)spinner=GwentUIManager.Instance.PopupManager.ShowLoadingPopup(ranked?"Ranked":challenge!=null?"Friend Match":"Casual", "Searching for an AI opponent...",false,false);
        } catch(Exception e) { Notify("Local search failed: "+e.Message); }
        return false;
    }

    static void CloseSpinner() {
        if(spinner!=null) GwentUIManager.Instance.PopupManager.ClosePopup(spinner);
        spinner=null;
    }
    static void Cancel() { if(!launching) { mission=null; CloseSpinner(); waiting=null; found=null; challenge=null; } }
    static void Leave() { Cancel(); localSetup=null; }

    static void TickQueue()
    {
        TickSocial();
        if(queuedStory!=null && singleMenu && Time.realtimeSinceStartup>=startAt)StartStory();
        if(waiting==null || Time.realtimeSinceStartup<deadline) return;
        CloseSpinner();
        var state=waiting;
        waiting=null;
        launching=true;
        try { startMatch.Invoke(state,null); }
        catch(Exception e) { ratedMatch=null; MelonLogger.Error("Solo search: "+e); Notify("Match could not start."); }
        finally { launching=false; found=null; mission=null; }
    }

    static void Notify(string text) {
        GwentUIManager.Instance.PopupManager.ShowAcceptPopup("GWENT Beta",text,false,false,false);
    }
    static void Record(EPlayerId __0,EEndGameReason __1)
    {
        try{CommitRounds(__0==EPlayerId.P1 && __1==EEndGameReason.Normal);}
        catch(Exception e){MelonLogger.Warning("Round history: "+e);}
        finally{activeTale=null;}
        bool completed=__1==EEndGameReason.Normal;
        var r=ratedMatch;
        ratedMatch=null;
        if(completed && r==null)Progress(false,__0==EPlayerId.P1,false,arenaPlaying);
        if(arenaPlaying) {
            arenaPlaying=false;
            if(__1==EEndGameReason.Normal||__1==EEndGameReason.PlayerForfeit) {
                if(__0==EPlayerId.P1)run.wins++;else if(__0==EPlayerId.P2)run.losses++;
                if(__0==EPlayerId.P1)run.defeated.Add(arenaOpponent);
                try {SaveLocal(runFile,run);} catch(Exception e){MelonLogger.Warning(e.Message);}
            }
            return;
        }
        if(r==null || (__1!=EEndGameReason.Normal && __1!=EEndGameReason.PlayerForfeit)) return;
        double score=__0==EPlayerId.P1?1:__0==EPlayerId.P2?0:0.5;
        CheckMonth();
        season.elitePlayed=true;
        int change=ladder.Finish(r.rating,score);
        ladder.lastId=r.id;
        if(completed)Progress(false,score==1,true,false);
        Result(r.id-1,1-score,-change);
        string result=score==1?"Win":score==0?"Loss":"Draw";
        scoreLine=ladder.rating+" ("+change.ToString("+0;-0;0")+")";
        rankLine=RankProgress(ladder.rating-change,ladder.rating);
        try {
            SaveLocal(ladderFile,ladder);
            SaveLocal(seasonFile,season);
            File.AppendAllText(history,String.Join("\t",new[]{DateTime.Now.ToString("s"),r.id.ToString(),
                r.name,r.theme,result,change.ToString(),ladder.rating.ToString()})+Environment.NewLine);
        } catch(Exception e) { MelonLogger.Warning("Could not save local standings: "+e.Message); }
    }

    static Rival challenge;
    internal static Rival[] Search(Rival[] pool,string input)
    {
        int id;
        var term=input.Trim();
        if(Int32.TryParse(term,out id)) return pool.Where(x=>x.id==id).ToArray();
        var words=term.ToLowerInvariant().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        return pool.Where(x=>{
            string description=String.Join(" ", new[]{x.name,x.division,x.theme,x.plan,x.trait,x.pace,x.faction}).ToLowerInvariant();
            return words.All(w=>description.Contains(w));
        }).OrderBy(x=>x.name).ToArray();
    }

}
