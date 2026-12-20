using System;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using RewardPage = GwentWebServiceClient.DTO.GOGItemCollection<GwentWebServiceClient.client.DTO.RewardDefinition>;
using System.Collections.Generic;
using GwentUnity;
using GwentUnity.Social;
using GwentWebServiceClient.DTO;
using GwentWebServiceClient.DTO.Interfaces;
using HarmonyLib;
using SocialFeatures.Manager;
using UnityEngine;
using MelonLoader;

public sealed partial class Rivals
{
    static AppMainMenuMultiplayerState multi;
    static string resultMessage;
    static readonly Queue<Action> tasks=new Queue<Action>();
    static void TickSocial()
    {
        CheckTabs();
        int n=tasks.Count;
        for(int i=0;i<n;i++) {
            try {tasks.Dequeue()();} catch(Exception e){MelonLogger.Error("Solo callback "+e);}
        }
        if((menu || singleMenu) && (oreWon>0 || scrapsWon>0)){
            resultMessage=(resultMessage??"")+"  Earned "+oreWon+" ore and "+scrapsWon+" scraps.";
            oreWon=scrapsWon=0;
        }
        if((menu || singleMenu) && resultMessage!=null) {string s=resultMessage;resultMessage=null;Notify(s);}
    }
    static bool SoloRewards(Action<RewardPage> __0)
    {
        string path=Path.Combine(Folder,"../../../LocalServer/deploy/rewards.json");
        RewardPage page;
        try {
            page=JsonConvert.DeserializeObject<RewardPage>(File.ReadAllText(path));
            if(page==null || page.Items==null) throw new InvalidDataException("Invalid Solo reward definitions");
            MelonLogger.Msg("Loaded Solo reward definitions from disk.");
        } catch(Exception e) {
            MelonLogger.Warning("Using empty Solo rewards: "+e.Message);
            page=new RewardPage { Items=new List<GwentWebServiceClient.client.DTO.RewardDefinition>(),Limit=2000,PageToken="1" };
        }
        try {
            page.Items.AddRange(Catalogue());
            page.TotalCount=(ulong)page.Items.Count;
        }catch(Exception e){MelonLogger.Error("Reward catalogue: "+e);}
        tasks.Enqueue(()=>__0(page));
        return false;
    }
    static void BeforeSocialLogin(SocialController __instance)
    {
        var messages=__instance.MessagesController;
        if(messages!=null && (bool)ReadField(messages,"m_isInitialized"))
            Call(__instance,"OnLogout");
    }
    static void NativeMenus(HarmonyLib.Harmony h)
    {
        LoadSocial();
        ProgressHooks(h);
        Patch(h,typeof(GwentWebServiceClient.Services.GwentWSFacade),"GetRewardDefinitions","SoloRewards");
        Patch(h,typeof(SocialController),"OnLogin","BeforeSocialLogin");
        h.Patch(AccessTools.Method(typeof(LeaderboardController),"OpenLeaderboard"),prefix:Hook("BeginBoard"),finalizer:Hook("EndBoardOpen"));
        Patch(h,typeof(LeaderboardController),"CloseLeaderboard","BoardClosed");
        Patch(h,typeof(RankedPlayerRecordsPage),"FetchData","BoardPage");
        Patch(h,typeof(CurrentPlayerRankRecord),"FetchData","SoloRecord");
        Patch(h,typeof(RankTableController),"Initialize","SeasonReady");
        Patch(h,typeof(AppMainMenuMultiplayerState),"OnInvitePanePressed","FriendTab");
        Patch(h,typeof(AppMainMenuMultiplayerState),"PrepareUI","PrepareSocial");
        Patch(h,typeof(ContactsFacade),"FindUser","SearchNative");
        Patch(h,typeof(ContactsFacade),"InviteContactToFriends","AddFriend");
        Patch(h,typeof(ContactsFacade),"RemoveContactFromFriends","RemoveFriend");
        Patch(h,typeof(ContactsWindow),"BeforeShow","PopulateContacts");
        Patch(h,typeof(ContactsController),"HandleChallengeToDuel","Duel");
        Patch(h,typeof(PublicProfileManager),"GetPublicProfileData","Inspect");
        Patch(h,typeof(ConversationController),"SendMessage","LocalChat");
        Patch(h,typeof(ConversationController),"RequestHistoricalMessages","LocalMessages");
        NativeArena(h);
        try {EliteHooks(h);}catch(Exception e){MelonLogger.Error("Elite hooks: "+e);}
    }
    static void Patch(HarmonyLib.Harmony h,Type type,string method,string hook)
    {
        try {h.Patch(AccessTools.Method(type,method),prefix:Hook(hook));}
        catch(Exception e){MelonLogger.Error("Solo "+method+": "+e);}
    }
    static object Call(object obj,string method,params object[] args)
    {
        return AccessTools.Method(obj.GetType(),method).Invoke(obj,args);
    }
    static int boardSession;
    static Action leaveBoard;
    static RankedLeaderboardRecord MyRow()
    {
        return Row(null,1+roster.Count(x=>x.rating>ladder.rating),
            1+roster.Count(x=>x.rating>ladder.rating && Region(x)==LeaderboardContinent.AS),ladder);
    }
    static void BeginBoard(Action __0)
    {
        boardSession++;
        leaveBoard=__0;
        // OpenLeaderboard checks this record before it even constructs the panel.
        var manager=AccessTools.Field(typeof(ProfileManager),"m_RankManager").GetValue(ProfileManager.Instance);
        var record=AccessTools.Field(manager.GetType(),"m_CurrentUserLeaderboardRecord");
        MelonLogger.Msg("Leaderboard opening. Previous rank record present: "+(record.GetValue(manager)!=null));
        record.SetValue(manager,MyRow());
    }
    static void BoardClosed()
    {
        boardSession++;
        leaveBoard=null;
    }
    static void RecoverBoard(string error)
    {
        MelonLogger.Error(error);
        var close=leaveBoard;
        if(close==null)return;
        int session=boardSession;
        tasks.Enqueue(()=>{if(session==boardSession)close();});
    }
    static Exception EndBoardOpen(Exception __exception, UIMainMenuLeaderboardPanel ___m_LeaderboardPanel)
    {
        if(__exception!=null || ___m_LeaderboardPanel==null)
            RecoverBoard("Leaderboard could not open: "+__exception);
        return null;
    }
    static void BoardUpdate(object target,object data)
    {
        int session=boardSession;
        tasks.Enqueue(()=>{
            if(session!=boardSession)return;
            try { Call(target,"DataUpdated",data); }
            catch(Exception e){ RecoverBoard("Leaderboard update failed: "+e); }
        });
    }
    static void SeasonReady(ref GwentWebServiceClient.DTO.Season ___m_CurrentSeason)
    {
        if(___m_CurrentSeason==null) ___m_CurrentSeason=new GwentWebServiceClient.DTO.Season{
            Id=1,Name="Solo",StartDate=DateTime.UtcNow.Date,EndDate=DateTime.UtcNow.AddYears(1)};
    }
    internal static RankedLeaderboardRecord Row(Rival r,int pos,int regional,Ladder me)
    {
        int i=r==null?-1:r.id-1;
        return new RankedLeaderboardRecord{
            Username=r==null?displayName:r.name,Score=r==null?me.rating:r.rating,Level=r==null?100:r.level,
            RankId=(ulong)(r==null?me.Rank:r.rank),Position=pos.ToString(),ContinentalPosition=regional.ToString(),
            WinCount=r==null?me.wins:season.wins[i],LostCount=r==null?me.losses:season.losses[i],
            DrawCount=r==null?me.draws:season.draws[i],TitleId=r==null?(ulong?)null:r.title,
            RankPlatform=RankPlatformType.all_platforms,PlayerPlatformType=LeaderboardPlatformType.GOG,
            Continent=r==null?LeaderboardContinent.AS:Region(r)};
    }
    static LeaderboardContinent Region(Rival r)
    {
        return new[]{LeaderboardContinent.EU,LeaderboardContinent.NA,LeaderboardContinent.AS,
            LeaderboardContinent.SA,LeaderboardContinent.OC,LeaderboardContinent.AF}[r.id%6];
    }
    internal static GOGItemCollection<RankedLeaderboardRecord> Page(Rival[] pool,Ladder me,int page,int count,LeaderboardContinent region)
    {
        var result=new GOGItemCollection<RankedLeaderboardRecord>{Items=new List<RankedLeaderboardRecord>(),Limit=(ulong)count};
        int pos=0;
        int[] regions=new int[256];
        foreach(var rival in pool.Concat(new Rival[]{null}).OrderByDescending(x=>x==null?me.rating:x.rating).ThenBy(x=>x==null?0:x.id)) {
            pos++;
            var area=rival==null?LeaderboardContinent.AS:Region(rival);
            int local=++regions[(int)area];
            if(region!=LeaderboardContinent.GLOBAL && region!=LeaderboardContinent.Unknown && region!=area)continue;
            int index=(int)result.TotalCount++;
            if(index>=page*count && result.Items.Count<count)result.Items.Add(Row(rival,pos,local,me));
        }
        return result;
    }
    static bool BoardPage(RankedPlayerRecordsPage __instance)
    {
        var data=Page(roster,ladder,__instance.PageIndex,__instance.RecordsCount,__instance.RegionFilter);
        MelonLogger.Msg("Leaderboard page "+__instance.PageIndex+" rows "+data.Items.Count+" total "+data.TotalCount);
        Call(__instance,"set_LastRefreshTime",Time.unscaledTime);
        BoardUpdate(__instance,data);
        return false;
    }
    static bool SoloRecord(CurrentPlayerRankRecord __instance)
    {
        var data=MyRow();
        Call(__instance,"set_LastRefreshTime",Time.unscaledTime);
        BoardUpdate(__instance,data);
        return false;
    }
}
