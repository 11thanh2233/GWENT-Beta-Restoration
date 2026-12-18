using System;
using System.IO;
using System.Linq;
using GwentUnity;
using GwentUnity.Social;
using GwentVisuals;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

public sealed partial class Rivals
{
    // Developer smoke test. Consumed once, only on entering Multiplayer.
    static int checkStep;
    static float checkTime;
    static void ArmCheck()
    {
        string flag=Path.Combine(Folder,"check-tabs.once");
        if(checkStep!=0 || !File.Exists(flag))return;
        File.Delete(flag);
        checkStep=1;
        checkTime=Time.realtimeSinceStartup+2;
        MelonLogger.Msg("Checking native menus");
    }
    static object ReadField(object o,string name)
    {
        return AccessTools.Field(o.GetType(),name).GetValue(o);
    }
    static void CheckTabs()
    {
        if(checkStep==0 || Time.realtimeSinceStartup<checkTime)return;
        if(waiting!=null||launching||arenaPlaying){checkStep=0;return;}
        checkTime=Time.realtimeSinceStartup+2.5f;
        int step=checkStep++;
        try {
            var setup=(AppMatchSetupState)ReadField(multi,"m_MatchSetupState");
            if(step==2||step==3){
                if(leaveBoard==null){checkStep=4;MelonLogger.Warning("No board active");return;}
                var controller=ReadField(ReadField(multi,"m_LeaderboardState"),"m_LeaderboardController");
                var table=(RankTableController)ReadField(controller,"m_RankTableController");
                var page=table.CurrentPlayerRecordsPage;
                MelonLogger.Msg("Tab check: leaderboard active="+((UIMainMenuLeaderboardPanel)ReadField(controller,"m_LeaderboardPanel")).gameObject.activeInHierarchy+
                    " page="+page.PageIndex+" ready="+page.IsInitialzied+" first="+page.Records[0].Username);
                if(step==2)Call(controller,"HandleNextPageRequested");
                else leaveBoard();
                return;
            }
            if(step==5) {
                var panel=Panel();
                MelonLogger.Msg("Tab check: Contacts open="+(panel!=null&&panel.IsWindowOpen));
                if(panel!=null&&panel.IsWindowOpen)panel.ToggleWindowOpen();
                return;
            }
            if(step==7||step==9){
                if(localSetup==null){MelonLogger.Warning("Setup absent");return;}
                var panel=(UIMatchSetupPanel)ReadField(setup,"m_MatchSetupPanel");
                MelonLogger.Msg("Tab check: "+(ranked?"Ranked":"Casual")+" deck picker active="+(panel!=null && panel.gameObject.activeInHierarchy));
                Call(setup,"HandleBackRequested");
                return;
            }
            if(step==11) {
                checkStep=0;
                MelonLogger.Msg("Tab check: Arena draft visible="+Resources.FindObjectsOfTypeAll<UIArenaBuildDeckMainContent>().Any(p=>p.gameObject.activeInHierarchy));
                return;
            }
            if(!menu||leaveBoard!=null){checkStep=0;MelonLogger.Warning("Tab check paused outside Multiplayer");return;}
            switch(step){
                case 1: Call(multi,"OnLeaderboardPanePressed");break;
                case 4: Call(multi,"OnInvitePanePressed");break;
                case 6: Call(multi,"OnCasualPanelPressed");break;
                case 8: Call(multi,"OnRankedPanelPressed");break;
                case 10:
                    if(File.Exists(runFile)){checkStep=0;MelonLogger.Msg("Existing draft preserved");return;}
                    checkTime+=6;
                    Call(multi,"<OnArenaPanePressed>m__0");break;
            }
        }catch(Exception e){
            MelonLogger.Error("Tab check "+step+": "+e);
            if(leaveBoard!=null)leaveBoard();
            checkStep=0;
        }
    }
}
