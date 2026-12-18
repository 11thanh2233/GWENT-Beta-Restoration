using System;
using System.IO;
using System.Linq;
using GwentGameplay;
using GwentGameplay.Settings;
using GwentUnity;
using GwentVisuals;
using CrimsonUI;
using HarmonyLib;
using MelonLoader;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;


public sealed partial class Rivals
{
    static readonly string[] modes={"Winter Hunt","War Stories","Trials"};
    static readonly string[] books={
        "The White Stag","Lyria","Aedirn","Mahakam","Angren","Rivia","The Five Wagers",
        "The Breach","The Ash Road","Field Medicine","The Black Vial","Wandering Magic","The Troll Knight",
        "The Orchard Siege","The Last Watch","First Riddles","The Beast Pit","The Broken Horn",
        "Monsters","Nilfgaard","Northern Realms","Scoia'tael","Skellige"};
    internal static readonly int[] chapterStart={0,71,85,101,117,127,136,141,151,161,171,181,191,201,210,7,18,29,41,47,53,59,65};
    internal static readonly int[] chapterSize={7,14,16,16,10,9,5,10,10,10,10,10,10,9,8,11,11,12,6,6,6,6,6};
    static readonly int[] firstBook={0,1,15,23};
    static readonly string[] stories={
        "Track the stag beyond the last fire.",
        "Gascon knows a route through the blockade. His price changes every mile.",
        "Refugees crowd the road to Vengerberg. Hold it until the hospital empties.",
        "The pass is sealed. Win passage from the clans before the thaw.",
        "The marsh has swallowed the road. Defend the last bridge across the Yaruga.",
        "Rivia is within sight. Some of your own soldiers now wear black.",
        "Five commanders meet after the war. Each wagers a secret.",
        "Break the siege before the second engine reaches the wall.",
        "Lead the column through villages burned by the retreating army.",
        "Escort the medicine carts while the enemy holds the high ground.",
        "A poisoned well has emptied the garrison. Take back the supply road.",
        "A travelling mage offers to clear the pass. His spells come at a price.",
        "A troll in stolen armour guards the only ford. Face his final tests.",
        "The orchard has become a fortress. Fight two defenders with one ally.",
        "Hold the line against the last eight warbands. You move first.",
        "Read the opening formation and make the supplied deck work.",
        "Study the beasts already in play. Each loan deck has a fixed draw order.",
        "Master the last twelve positions with a supplied deck.",
        "Survive the brood and the frost. Bring a deck that can clear a crowded row.",
        "Six imperial commanders test how much information you give away.",
        "Disrupt the siege engines before their crews can take aim.",
        "Mind the flanks. The commandos have prepared the road ahead.",
        "The islanders return from the grave. Save a reply for the last round."};
    static Tale opening,mission;
    static bool singleMenu;
    static void InstallChapters(HarmonyLib.Harmony h){
        try{
            h.Patch(AccessTools.Method(typeof(AppMatchSetupState),"SetMatchConfig"),prefix:Hook("StorySetup"));
            h.Patch(AccessTools.Method(typeof(MainMenuSectionState),"OnEnterState"),postfix:Hook("SectionEntered"));
            h.Patch(AccessTools.Method(typeof(MainMenuSectionState),"OnLeaveState"),prefix:Hook("SectionExited"));
            CampaignHooks(h);
            h.Patch(AccessTools.Method(typeof(AppMainMenuSingleplayerState),"PrepareUI"),postfix:Hook("StoryTiles"));
        }catch(Exception e){MelonLogger.Error("Singleplayer chapters: "+e);}
    }
    static void SectionEntered(MainMenuSectionState __instance){singleMenu=__instance is AppMainMenuSingleplayerState;
        if(singleMenu){singleState=(AppMainMenuSingleplayerState)__instance;startAt=Time.realtimeSinceStartup+0.6f;}}
    static void SectionExited(){singleMenu=false;}
    static void StoryTiles(AppMainMenuSingleplayerState __instance){
        try{
            var window=((UIMainMenuSection)ReadField(__instance,"m_Section")).Windows.Last();
            if(window.Panes.Any(x=>x.name=="Solo Winter Hunt"))return;
            if(tales==null)tales=JsonConvert.DeserializeObject<Tale[]>(File.ReadAllText(Path.Combine(Folder,"tales.json")));
            ResetJournal();
            for(int i=0;i<3;i++){
                int m=i;
                var pane=window.CreatePane(EMainMenuPane.Dynamic,()=>OpenShelf(__instance,m),UIMainMenuPane.PaneType.Normal,null);
                pane.name="Solo "+modes[m];
                string subtitle=new[]{"Track the white stag","Campaigns and sieges","Puzzles and factions"}[i];
                pane.SetupForDynamicContent(null,modes[m],subtitle,false);
                var raw=(RawImage)ReadField(pane,"m_RawImage");
                raw.gameObject.SetActive(false);
                var loader=(AssetLoader)ReadField(pane,"m_AssetLoader");
                loader.gameObject.SetActive(true);
                loader.Load("mainmenu_visual_"+new[]{"adventure_save2","campaign","tutorial_combatb"}[m],null,true);
            }
            MelonLogger.Msg("Singleplayer ready: Winter Hunt, War Stories, Trials");
        }catch(Exception e){MelonLogger.Error("Story tiles: "+e);}
    }
    static void StorySetup(ref MatchSetupConfigData __0){
        if(opening==null)return;
        mission=opening;
        ranked=drafting=false;
        challenge=null;
        eliteText["solo_elite_battle"]=mission.name;
        __0=localSetup=new MatchSetupVSAIConfigData("solo_elite_battle",(MatchSetupCenterImage.EImage)3,null);
    }
    internal static Rival Loan(Tale t,Rival[] pool){
        return pool.First(x=>x.side!=pool[t.bot-1].side && x.rank>=12 && x.id>=1+t.template%4000);
    }
    internal static string Formation(Tale t,BattleSettings s){
        bool siege=t.group=="Regular battle", boss=t.group=="Finale",winter=t.group=="Holiday";
        int pattern=t.template%6;
        string name=t.name.ToLowerInvariant();
        if(name.Contains("siege")||name.Contains("gate")||name.Contains("ballista"))pattern=1;
        if(name.Contains("ambush")||name.Contains("eldain"))pattern=2;
        if(name.Contains("skellige")||name.Contains("bear"))pattern=3;
        if(name.Contains("nilfgaard")||name.Contains("imperial"))pattern=4;
        if(name.Contains("ghoul")||name.Contains("burial"))pattern=5;
        int[] foes={132309,122301,142310,152210,162312,132305};
        int[] allies={152304,122316,122308,122310,122302,152315};
        string[] cues={"Wild Hunt warriors patrol the ice.","Ballistae guard the pass.","Archers lie in ambush.",
            "A bear blocks the ford.","Spearmen close the road.","Nekkers emerge from the mine."};
        if(winter){
            int i=Array.IndexOf(new[]{"First Snow","A Trail of Hooves","Lanterns in the Fog","The Longest Night","A Feast for Wolves","The Frozen Ford","Solstice Hunt"},t.name);
            if(i>=0){
                int[] enemy={132309,132403,132301,152405,132403,152403,132309};
                int[] ally={152304,122310,152315,122308,122316,122302,152304};
                if(s!=null){
                    s.StartingPlayer=EStartingPlayer.Top;
                    s.TopSide.Melee[0]=new CardDefinition(enemy[i],false);
                    if(i==1||i==4||i==6)s.TopSide.Melee[1]=new CardDefinition(132403,false);
                    if(i==4||i==6)s.TopSide.Melee[2]=new CardDefinition(132403,false);
                    s.BottomSide.Ranged[0]=new CardDefinition(ally[i],false);
                }
                return new[]{"A lone hunter follows the stag into the snow.","Twin wolves circle your scout.","A foglet waits between the lanterns.","A raging bear bars the mountain path.","Three wolves close in on the stragglers.","A spectral whale stirs beneath the ford.","Break the hunt and lead the stag to safety."}[i];
            }
        }
        if(s!=null){
            var top=s.TopSide;var bottom=s.BottomSide;
            var row=pattern==1?top.Siege:pattern==2?top.Ranged:top.Melee;
            row[0]=new CardDefinition(foes[pattern],false);
            if(boss)row[1]=new CardDefinition(foes[pattern],false);
            if(siege){
                top.Siege[1]=new CardDefinition(t.template%2==0?122301:122302,false);
                cues[pattern]="A ballista supports the enemy line.";
            }
            var friendly=pattern==4?bottom.Siege:pattern==0||pattern==5?bottom.Ranged:bottom.Melee;
            friendly[0]=new CardDefinition(allies[pattern],false);
            if(t.group=="Puzzle"){
                switch(t.template){
                    case 112401:case 112402:case 132316:case 132403:case 132404:case 132405:
                    case 152403:case 152405:case 152406:case 200174:
                        row[0]=new CardDefinition(t.template,false);
                        cues[pattern]="The opposing line opens with "+t.relic+".";
                        break;
                }
            }
            if(boss||t.group=="Puzzle")s.StartingPlayer=EStartingPlayer.Bottom;
            else if(siege)s.StartingPlayer=EStartingPlayer.Top;
            if(t.group=="Puzzle"){s.P1.ShuffleDeck=false;s.P2.ShuffleDeck=false;}
        }
        return cues[pattern];
    }
}
