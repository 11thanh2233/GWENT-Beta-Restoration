using System;
using System.Linq;
using System.Collections.Generic;
using GwentUnity;
using GwentGameplay.Settings;
using HarmonyLib;
using CrimsonUI;
using UnityEngine;
using TMPro;
using MelonLoader;
using RedInput;

public sealed partial class Rivals
{
    internal sealed class Route {
        public int book,start,count;
        public string name;
    }
    internal static List<Route> Routes(int mode){
        var list=new List<Route>();
        for(int i=firstBook[mode];i<firstBook[mode+1];i++){
            int remaining=chapterSize[i],at=chapterStart[i],parts=(remaining+5)/6;
            for(int p=0;p<parts;p++){
                int size=(remaining+parts-p-1)/(parts-p);
                list.Add(new Route{book=i,start=at,count=size,name=books[i]+(parts>1?" "+new[]{"I","II","III"}[p]:"")});
                remaining-=size;at+=size;
            }
        }
        return list;
    }
    internal static bool Accessible(int position,bool[] won){
        if(won[position] || position<2)return true;
        if(position==2)return won[0]||won[1];
        if(position<5)return won[2];
        return won[3]||won[4];
    }
    static int campaign=-1,volume;
    static List<Route> routes;
    static AppMainMenuSingleplayerState singleState;
    static AppChallengesSelectMatchState chapterState;
    static Tale queuedStory;
    static float startAt;
    static bool painting;
    static readonly Dictionary<MatchDef,int> missions=new Dictionary<MatchDef,int>();
    static void CampaignHooks(HarmonyLib.Harmony h){
        var state=typeof(AppChallengesSelectMatchState);
        h.Patch(AccessTools.Method(state,"InitializeUI"),prefix:Hook("BeginCampaign"),postfix:Hook("BindCampaign"));
        h.Patch(AccessTools.Method(typeof(ChallengeService),"GetChallengeCategories"),postfix:Hook("CampaignRows"));
        h.Patch(AccessTools.Method(state,"OnLeaveState"),postfix:Hook("CloseCampaign"));
        h.Patch(AccessTools.Method(typeof(AppChallengesState),"HandleMatchSelected"),prefix:Hook("ProtectCampaign"));
    }
    internal static void Put(object instance,string field,object value){
        AccessTools.Field(instance.GetType(),field).SetValue(instance,value);
    }
    static string Word(string key,string text){
        key="solo_elite_story_"+key;
        eliteText[key]=text;
        return key;
    }
    static void OpenShelf(AppMainMenuSingleplayerState state,int mode){
        ResetJournal();
        routes=Routes(mode);
        volume=Math.Max(0,routes.FindIndex(r=>Enumerable.Range(r.start,r.count).Any(i=>!logbook.tales.Contains(tales[i].template))))/5;
        campaign=mode;
        try{Call(state,"OnChallengesPanePressed");}
        catch(Exception e){campaign=-1;MelonLogger.Error("Campaign entry: "+e);}
    }
    static void BeginCampaign(AppChallengesSelectMatchState __instance){
        if(campaign<0)return;
        painting=true;
        chapterState=__instance;
        missions.Clear();
    }
    static void CloseCampaign(){
        if(campaign<0)return;
        if(chapterState!=null)Put(chapterState,"m_LastSelectedCategory",null);
        painting=false;campaign=-1;chapterState=null;missions.Clear();
    }
    static string BattleName(int n,Tale t){
        var label=t.name.Split('/')[0].Trim();
        if(label=="Gwentbattle")return new[]{"The Deserter","The Ferryman","A Debt of Salt","The False Envoy","The Empty Chair"}[n-136];
        if(label.StartsWith("Fragment "))return "Lost Dispatch "+(n-140);
        if(label.StartsWith("Shupe"))return label+" "+(n-183);
        if(t.group=="Faction challenge")return new[]{"The Vanguard","A False Retreat","The Marshal","First Blood","Reserves","The Standard"}[(n-41)%6];
        return label.Replace("Reinfrcements","Reinforcements").Replace("Nilgaardian","Nilfgaardian").Replace("Starting Scene","Beyond the Pass").Replace("Meet Shop","The Quartermaster");
    }
    static void CampaignRows(ref List<CategoryDef> __result){
        if(!painting)return;
        painting=false;
        try{
            var result=BuildPage(__result,tales,logbook,routes.Skip(volume*5).Take(5),campaign);
            var focus=result.FirstOrDefault(x=>x.Challenges.Any(row=>row.Matches.Any(m=>m.LocalState!=MatchState.Completed)));
            Put(chapterState,"m_LastSelectedCategory",focus??result[0]);
            __result=result;
            MelonLogger.Msg("Campaign "+modes[campaign]+" volume "+(volume+1)+" mapped "+missions.Count+" battles.");
        }catch(Exception e){MelonLogger.Error("Campaign rows: "+e);CloseCampaign();}
    }
    internal static List<CategoryDef> BuildPage(List<CategoryDef> source,Tale[] tales,Journal logbook,IEnumerable<Route> page,int campaign){
            var art=source.SelectMany(x=>x.Challenges).SelectMany(x=>x.Matches).Select(x=>x.MatchVisual).ToArray();
            var result=new List<CategoryDef>();
            foreach(var r in page){
                int offset=result.Count;
                var skin=source[offset%source.Count];
                var cat=new CategoryDef();
                Put(cat,"m_CategoryBanner",skin.CategoryBanner);
                Put(cat,"m_localizationKey",Word("section"+offset,r.name));
                var rows=new List<ChallengeDef>();
                Put(cat,"m_challenges",rows);
                var done=Enumerable.Range(r.start,r.count).Select(i=>logbook.tales.Contains(tales[i].template)).ToArray();

                for(int row=0;row*3<r.count;row++){
                    var def=new ChallengeDef();
                    var entries=new List<MatchDef>();
                    Put(def,"m_matches",entries);
                    Put(def,"m_ChallengeVisual",skin.Challenges[row%skin.Challenges.Count].ChallengeVisual);
                    Put(def,"m_titleLocalizationKey",Word("row"+offset+"_"+row,row==0?books[r.book]:"The crossing"));
                    Put(def,"m_descriptionLocalizationKey",Word("desc"+offset+"_"+row,row==0?stories[r.book]:r.count==6?"Win either opener to reach the third battle. Take either lower path to the final battle.":"Win either opener, then clear the third battle to open the lower road."));
                    for(int j=row*3;j<Math.Min(r.count,row*3+3);j++){
                        int n=r.start+j;
                        var t=tales[n];
                        var match=new MatchDef();
                        Put(match,"m_localizationKey",Word("battle"+n,BattleName(n,t)));
                        Put(match,"m_MatchVisual",art[(n*7+campaign*3)%art.Length]);
                        Put(match,"m_rewards",new[]{new RewardDef(RewardType.Ore,t.target*10)});
                        match.LocalState=done[j]?MatchState.Completed:Accessible(j,done)?MatchState.Unlocked:MatchState.Locked;
                        entries.Add(match);
                        missions.Add(match,n);
                    }
                    rows.Add(def);
                }
                result.Add(cat);
            }
            return result;
    }
    static void BindCampaign(AppChallengesSelectMatchState __instance,UIChallengesPanel ___m_ChallengesPanel){
        painting=false;
        if(campaign<0 || missions.Count==0)return;
        var panel=___m_ChallengesPanel;
        var picks=new RedTools.Event<MatchDef>();
        picks.AddListener(match=>ChooseCampaign(match),false,0);
        Put(panel,"OnMatchSelected",picks);
        panel.OnMatchHovered.AddListener(match=>ShowBrief(panel,match),false,0);
        int pages=(routes.Count+4)/5;
        string title=modes[campaign].ToUpperInvariant()+(pages>1?"    "+(volume+1)+" / "+pages:"");
        foreach(var text in panel.GetComponentsInChildren<TextMeshProUGUI>(true)){
            if(!String.Equals((text.text??"").Trim(),"CHALLENGES",StringComparison.OrdinalIgnoreCase))continue;
            var loc=text.GetComponent<Localization.LocalizedTextMeshPro>();
            if(loc)loc.enabled=false;
            text.text=title;
        }
        if(pages>1){
            var buttons=(InputButtonContainer)ReadField(panel,"m_buttonsPanel");
            buttons.AddPairBinding(Word("prev","Previous"),EInputKey.LB,()=>ChangeVolume(-1,panel),(Rewired.InputActionEventType)3,-1,false,true);
            buttons.AddPairBinding(Word("next","Next"),EInputKey.RB,()=>ChangeVolume(1,panel),(Rewired.InputActionEventType)3,-1,false,true);
        }
    }
    static void ChangeVolume(int delta,UIChallengesPanel old){
        tasks.Enqueue(()=>{
            if(chapterState==null || !old || !ReferenceEquals(ReadField(chapterState,"m_ChallengesPanel"),old))return;
            int pages=(routes.Count+4)/5;
            volume=(volume+delta+pages)%pages;
            Call(chapterState,"UnInitializeUI");
            Call(chapterState,"InitializeUI");
            var panel=(UIChallengesPanel)ReadField(chapterState,"m_ChallengesPanel");
            Call(ReadField(chapterState,"m_IdleState"),"Initialize",panel);
            panel.SetEnabled(true);
        });
    }
    static void ShowBrief(UIChallengesPanel panel,MatchDef match){
        int n;
        if(match==null || !missions.TryGetValue(match,out n))return;
        var t=tales[n];
        foreach(var view in panel.GetComponentsInChildren<UIChallengeView>(true)){
            var cells=(List<UIMatchView>)ReadField(view,"m_matchViews");
            if(!cells.Any(x=>ReadField(x,"m_Match")==match))continue;
            var title=(TextMeshProUGUI)ReadField(view,"m_titleText");
            var text=(TextMeshProUGUI)ReadField(view,"m_descriptionText");
            title.text=BattleName(n,t);
            string deck=t.group=="Puzzle"?"Loan deck / "+Loan(t,roster).theme:"Enemy / "+roster[t.bot-1].theme;
            text.text=Formation(t,new BattleSettings())+"\n"+t.Goal()+".\n"+deck;
        }
    }
    static bool ProtectCampaign(MatchDef __0){
        if(!missions.ContainsKey(__0))return true;
        ChooseCampaign(__0);return false;
    }
    static void ChooseCampaign(MatchDef match){
        int i;
        if(queuedStory!=null || !missions.TryGetValue(match,out i) || match.LocalState==MatchState.Locked)return;
        queuedStory=tales[i];
        MelonLogger.Msg("Campaign selection: "+BattleName(i,queuedStory));
        Call(chapterState,"HandleCancelPressed");
    }
    static void StartStory(){
        opening=queuedStory;queuedStory=null;
        try{Call(singleState,"OnPracticePanePressed");}
        finally{opening=null;}
    }
}
