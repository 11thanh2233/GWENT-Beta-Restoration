using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GwentUnity;
using GwentUnity.Social;
using GwentGameplay;
using GwentWebServiceClient.DTO;
using GwentWebServiceClient.client.DTO;
using Newtonsoft.Json;
using HarmonyLib;
using MelonLoader;

public sealed partial class Rivals
{
    internal sealed class Journal {
        public int day, rounds, roundWins, games, wins, rankedGames, arenaGames, best, month;
        public List<int> tales=new List<int>();
        public int[] earned=new int[4];
    }
    static Journal logbook;
    static string journalPath {get{return Path.Combine(Folder,"journal.json");}}
    static readonly int[] milestones={6,18,42,66};
    static readonly int[] tierOre={100,75,50,50};
    static readonly string[] objectives={"Play {0} rounds","Win {0} rounds","Finish {0} matches","Win {0} matches","Finish {0} ranked matches","Finish {0} Arena matches"};
    static int Target(int day,int i){return new[]{6+day%3*2,3+day%3,3,2,2,1}[i];}
    internal static int[] Today(int day){return new[]{0,1+day%2,3+(day/2)%3};}
    static int Value(Journal j,int i){return new[]{j.rounds,j.roundWins,j.games,j.wins,j.rankedGames,j.arenaGames}[i];}
    static int Prize(int i){return i==0?40:i<=2?50:65;}
    static void ResetJournal()
    {
        var now=DateTime.UtcNow;
        int day=(int)(now.Ticks/TimeSpan.TicksPerDay);
        if(logbook==null && File.Exists(journalPath)) logbook=JsonConvert.DeserializeObject<Journal>(File.ReadAllText(journalPath));
        if(logbook!=null && logbook.day==day)return;
        int month=now.Year*12+now.Month;
        var old=logbook;
        logbook=new Journal{day=day,month=month,best=ladder.Rank};
        if(old!=null){
            logbook.earned=old.earned;
            logbook.tales=old.tales;
            if(old.month==month) logbook.best=old.best;
            else logbook.earned[1]+=old.best*25;
        }
        SaveLocal(journalPath,logbook);
    }
    internal static List<UIMessage> Messages(Journal j)
    {
        var list=new List<UIMessage>();
        foreach(int i in Today(j.day)){
            int goal=Target(j.day,i),value=Math.Min(goal,Value(j,i));
            ulong id=(ulong)(90001+i);
            list.Add(new DailyQuestUIMessage{Id=id,QuestEntityId=id,QuestDefinitionId=id,Seen=true,
                Description=String.Format(objectives[i],goal)+(goal==value?" (complete)":""),
                CurrentValue=value,CompleteValue=goal,Progress=value+"/"+goal,Reward=Prize(i),CanAbandonQuest=false});
        }
        return list;
    }
    static DailyQuestsController questController;
    static bool DailyList(DailyQuestsController __instance,ref List<UIMessage> __result)
    {
        ResetJournal();
        questController=__instance;
        __result=Messages(logbook);
        return false;
    }
    internal static void Advance(Journal j,bool round,bool won,bool rated,bool arena,int rank)
    {
        int before=0;
        foreach(int i in Today(j.day))if(Value(j,i)>=Target(j.day,i))before+=Prize(i);
        if(round){
            j.rounds++;
            if(won)j.roundWins++;
            int tier=Array.IndexOf(milestones,j.rounds);
            if(tier>=0)j.earned[1]+=tierOre[tier];
            else if(j.rounds<=18 && j.rounds%2==0 || j.rounds>18 && j.rounds<42 && (j.rounds-18)%4==0)j.earned[2]+=15;
        }else{
            j.games++;
            if(won)j.wins++;
            if(arena)j.arenaGames++;
            if(rated){
                j.rankedGames++;
                while(rank>j.best)j.earned[1]+=10*++j.best;
            }
        }
        foreach(int i in Today(j.day))if(Value(j,i)>=Target(j.day,i))j.earned[1]+=Prize(i);
        j.earned[1]-=before;
    }
    static int oreWon,scrapsWon;
    static void Progress(bool round,bool won,bool rated,bool arena)
    {
        try{
            ResetJournal();
            var j=logbook;
            int a=j.earned[1],b=j.earned[2];
            Advance(j,round,won,rated,arena,ladder.Rank);
            SaveLocal(journalPath,j);
            if(j.earned[1]!=a || j.earned[2]!=b)tasks.Enqueue(()=>InventoryManager.Instance.FetchUserCurrencies());
            oreWon+=j.earned[1]-a;scrapsWon+=j.earned[2]-b;
            if(questController!=null)tasks.Enqueue(()=>questController.OnMessagesUpdated.Invoke());
        }catch(Exception e){MelonLogger.Warning("Progress: "+e.Message);}
    }
    static GameController roundSource;
    static void CaptureRounds(GameController __2){roundSource=__2;}
    static int WelcomeRounds(int ignored){
        ResetJournal();
        MelonLogger.Msg("Welcome progress: "+logbook.rounds+" rounds played.");
        return logbook.rounds;
    }
    static IEnumerable<CodeInstruction> WelcomeBar(IEnumerable<CodeInstruction> instructions)
    {
        foreach(var op in instructions){
            var m=op.operand as System.Reflection.MethodInfo;
            if(m!=null && m.Name=="CrownPiecesToTierInfo"){
                var read=new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(Rivals),"WelcomeRounds"));
                read.labels.AddRange(op.labels);
                op.labels.Clear();
                yield return read;
            }
            yield return op;
        }
    }
    static void CommitRounds(bool victory){
        var source=roundSource;
        roundSource=null;
        if(source==null || source.RoundManager==null){MelonLogger.Warning("Missing round history");return;}
        var rounds=source.RoundManager.Rounds.Where(x=>x!=null && x.Finished).ToArray();
        int count=0;
        foreach(var round in rounds){

            Progress(true,round.WinnerId==EPlayerId.P1,false,false);
            count++;
        }
        if(activeTale!=null)FinishTale(victory,rounds);
        MelonLogger.Msg("Recorded "+count+" finished rounds.");
    }
    static bool CrownCount(ref int __result){ResetJournal();__result=logbook.rounds;return false;}
    static bool SoloRank(ulong __0,ulong __1,ref int __result){
        if(__1==1 && __0>=1 && __0<=21){__result=(int)__0;return false;}
        if(__0!=1||__1<1||__1>21)return true;
        __result=(int)__1;return false;
    }
    static bool FreeQuantity(UIShopPurchaseProductPanel __instance,int __0,ref int __result){
        if(__0!=0)return true;
        __result=2;Call(__instance,"InitializeSwitcher",2);return false;
    }
    static int OfferQuantity(UIShopItemSelector item)
    {
        var product=item.ShopProduct;
        return product.Items.Count>0?Math.Max(1,product.Items[0].Count):1;
    }
    // This beta hardcodes one item for every virtual-currency button.
    static IEnumerable<CodeInstruction> OfferCount(IEnumerable<CodeInstruction> code)
    {
        bool first=true;
        foreach(var op in code){
            if(first && op.opcode==System.Reflection.Emit.OpCodes.Ldc_I4_1){
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Ldarg_0);
                yield return new CodeInstruction(System.Reflection.Emit.OpCodes.Call,AccessTools.Method(typeof(Rivals),"OfferQuantity"));
            }else yield return op;
            first=false;
        }
    }
    static void ProgressHooks(HarmonyLib.Harmony h){
        RepairSolo(h);
        Patch(h,typeof(DailyQuestsController),"GetMessages","DailyList");
        Patch(h,typeof(PlayersScoreAndRoundsComponent),"Initialize","CaptureRounds");
        try{
            foreach(string method in new[]{"InitializePlayerInfo","OnAnimationState_Finished"})
                h.Patch(AccessTools.Method(typeof(UIWelcomePanel),method),transpiler:Hook("WelcomeBar"));
        }
        catch(Exception e){MelonLogger.Warning("Welcome bar: "+e.Message);}
        Patch(h,typeof(ProfileManager),"GetCurrentUserTotalCrownPieces","CrownCount");
        Patch(h,typeof(ProfileManager),"SeasonRankIdToNumber","SoloRank");
        Patch(h,typeof(UIShopPurchaseProductPanel),"CalculateMaxOption","FreeQuantity");
        try{h.Patch(AccessTools.Method(typeof(UIShopItemSelector),"InitializeVirtualCurrency"),transpiler:Hook("OfferCount"));}
        catch(Exception e){MelonLogger.Warning(e.Message);}
    }
    static RewardDefinition Grant(GrantRewardEventType type,BaseJSONAble value,int currency,int amount)
    {
        var money=new CurrencyReward{Amount=amount};
        AccessTools.Field(typeof(EntityId),"id").SetValue(money,(ulong)currency);
        var reward=new Reward{Currencies=new List<CurrencyReward>{money},ItemDefinitions=new List<EntityId>(),Cards=new List<CardRewardDefinition>()};
        var def=new RewardDefinition{EventType=type,RewardData=new Rewards{List=new List<RewardOption>{new RewardOption{Chance=1,Rewards=reward}}}};
        def.SetEventValue(value);
        return def;
    }
    internal static List<RewardDefinition> Catalogue()
    {
        var list=new List<RewardDefinition>();
        list.Add(Grant(GrantRewardEventType.progression_small_reward,new EventValueDailyProgressionSmallReward{ProgressionStage=1},2,15));
        for(int i=1;i<=4;i++)list.Add(Grant(GrantRewardEventType.progression_tier_finished,new EventValueDailyProgressionSmallReward{ProgressionStage=i},1,tierOre[i-1]));
        for(int i=2;i<=100;i++)list.Add(Grant(GrantRewardEventType.level_up,new EventValueLevelUp{Level=i},i%5==0?3:2,i%5==0?100:25));
        for(int i=1;i<=21;i++){
            list.Add(Grant(GrantRewardEventType.rank_up,new EventValueRankUp{RankId=(ulong)i,SeasonId=1},1,i*10));
            list.Add(Grant(GrantRewardEventType.season_end,new EventValueSeasonEnd{RankId=(ulong)i,SeasonId=1},1,i*25));
        }
        EliteRewards(list);
        return list;
    }
}
