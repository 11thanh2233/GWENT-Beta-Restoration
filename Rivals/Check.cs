using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Newtonsoft.Json;
using GwentGameplay;
using GwentGameplay.AI;
class Check
{
    static string game;
    static void Main(string[] args) {
        game = Path.GetFullPath(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve += (sender,e) => {
            var file=new AssemblyName(e.Name).Name+".dll";
            foreach(var folder in new[]{"Gwent_Data/Managed","MelonLoader"}) {
                var path=Path.Combine(game,folder,file);
                if(File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        try { Run(); } catch(Exception e) { Console.Error.WriteLine(e); Environment.ExitCode=1; }
    }
    static void Run(){
        if(Rivals.PlayerName("  Aster-17 ")!="Aster-17" || Rivals.PlayerName("<b>")!="Solo" ||
            Rivals.PlayerName("01234567890123456")!="Solo" || Rivals.PlayerName("")!="Solo")
            throw new Exception("Display name");
        var mod=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PracticeRivals.dll"));
        foreach(var dep in mod.GetReferencedAssemblies())
            if(dep.Name=="mscorlib" && dep.Version.Major!=2) throw new Exception("Wrong Unity runtime");
        if(mod.GetType("Rivals",true).BaseType.Name!="MelonMod") throw new Exception("Missing entry point");
        Console.WriteLine("Compiled mod targets Unity's legacy runtime.");
        for(int count=1;count<=12;count++){
            float scale=Rivals.GridScale(count);
            if(scale*((count+2)/3)>2.0001f || count<=6 && scale!=1f)throw new Exception("Shop grid scale");
        }
        var heartbeat=Environment.GetEnvironmentVariable("SOLO_TEST_HEARTBEAT");
        if(!String.IsNullOrEmpty(heartbeat) && JsonConvert.DeserializeObject<GwentWebServiceClient.DTO.User.Heartbeat>(heartbeat).RetryTime!=60)
            throw new Exception("Heartbeat retry");
        var adapter=Assembly.LoadFrom(Path.Combine(game,"Mods/GwentBetaRestorationMod.dll"))
            .GetType("GwentBetaRestorationMod.Patch_VirtualCurrencyPurchaseController_OnStartTransactionSuccess",true);
        var delivery=adapter.GetMethod("OnDeliverySuccess",BindingFlags.NonPublic|BindingFlags.Static);
        if(delivery.GetParameters()[0].ParameterType!=typeof(GwentUnity.VirtualCurrencyPurchaseController) ||
            typeof(GwentUnity.BaseShopPurchaseFlow).GetMethod("FinishTransactionSuccessfully",BindingFlags.NonPublic|BindingFlags.Instance)==null)
            throw new Exception("Delivery methods");
        var art=typeof(Rivals).GetMethod("RankArt",BindingFlags.NonPublic|BindingFlags.Static);
        var sprites=(GwentUnity.SpriteList)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GwentUnity.SpriteList));
        var list=Enumerable.Repeat<UnityEngine.Sprite>(null,21).ToList();
        typeof(GwentUnity.SpriteList).GetField("m_Sprites",BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).SetValue(sprites,list);
        for(int i=0;i<2;i++)art.Invoke(null,new object[]{sprites,21});
        if(list.Count!=22)throw new Exception("Rank icon fallback");
        Console.WriteLine("Delivery bindings and rank art passed.");
        var rewards=JsonConvert.DeserializeObject<GwentWebServiceClient.DTO.GOGItemCollection<GwentWebServiceClient.client.DTO.RewardDefinition>>(
            File.ReadAllText(Path.Combine(game,"../LocalServer/deploy/rewards.json")));
        if(rewards==null || rewards.Items==null) throw new Exception("Solo reward page");
        var callback=typeof(GwentWebServiceClient.Services.GwentWSFacade).GetMethod("GetRewardDefinitions").GetParameters()[0];
        if(callback.ParameterType!=mod.GetType("Rivals").GetMethod("SoloRewards",BindingFlags.NonPublic|BindingFlags.Static).GetParameters()[0].ParameterType)
            throw new Exception("Solo reward callback");
        Console.WriteLine("Solo reward page and client callback passed.");
        var shop=Environment.GetEnvironmentVariable("SOLO_TEST_SHOP");
        if(!String.IsNullOrEmpty(shop)){
            var products=JsonConvert.DeserializeObject<GwentWebServiceClient.DTO.GOGItemCollection<GwentWebServiceClient.DTO.ShopProduct>>(shop).Items;
            if(products.Count!=15||products.Select(x=>x.Id).Distinct().Count()!=15 ||
                products.Any(x=>x.Items[0].Count<=0||x.Prices[0].Currency!="VIRTUAL"||x.ProductTranslation==null) ||
                products.Count(x=>x.Category.Id==GwentWebServiceClient.DTO.ShopProductCategoryType.Gems && x.Prices[0].Price==0)!=6)
                throw new Exception("Shop product decoding");
            Console.WriteLine("Live Solo catalogue decoded using client product types.");
        }
        var seasonData=Environment.GetEnvironmentVariable("SOLO_TEST_SEASON");
        if(!String.IsNullOrEmpty(seasonData)){
            var seasons=JsonConvert.DeserializeObject<GwentWebServiceClient.DTO.GOGItemCollection<GwentWebServiceClient.DTO.Season>>(seasonData);
            var brackets=seasons.Items.Single(x=>x.Id==1).RankBrackets;
            for(int i=1;i<=21;i++)
                if(brackets[i].Id!=(ulong)i||brackets[i].ScoreFrom!=900+i*100)throw new Exception("Preview rank "+i);
            Console.WriteLine("All 21 rank and season reward brackets decoded.");
        }
        var grants=Rivals.Catalogue();
        if(grants.Count!=151||grants[0].RewardData.List[0].Rewards.Currencies[0].Id!=2 ||
           GwentUnity.RewardDefinitionsExtensions.GetDailyProgressionSmallRewardEventValue(grants[4]).ProgressionStage!=4 ||
           GwentUnity.RewardDefinitionsExtensions.GetLevelUpEventValue(grants[5]).Level!=2 ||
           GwentUnity.RewardDefinitionsExtensions.GetRankUpEventValue(grants[104]).RankId!=1)throw new Exception("Rewards preview");
        var cosmeticIds=new HashSet<ulong>();
        int first=1;
        for(int i=0;i<5;i++){
            var prize=grants[146+i];
            var range=GwentUnity.RewardDefinitionsExtensions.GetSeasonEndEliteEventValue(prize);
            if(range.PositionFrom!=first || range.SeasonId!=1 || Rivals.EliteTier(first)!=i || Rivals.EliteTier(range.PositionTo)!=i)
                throw new Exception("Elite range");
            first=range.PositionTo+1;
            foreach(var item in prize.RewardData.List.Single().Rewards.ItemDefinitions)
                if(!cosmeticIds.Add(item.Id))throw new Exception("Duplicate cosmetic");
            var scores=Enumerable.Repeat(2101,range.PositionTo-1).Concat(new[]{2100,2099}).ToArray();
            var test=new Rivals.Season{score=scores,eliteMonth=22,elitePlayed=true};
            if(Rivals.CloseMonth(test,2100,23)!=i || test.eliteMask!=(1<<i) ||
               Rivals.CloseMonth(test,1000,23)!=-1 || Rivals.CloseMonth(test,3000,24)!=-1 ||
               test.eliteMask!=(1<<i))throw new Exception("Elite reset");
        }
        if(first!=1001 || cosmeticIds.Count!=15 || Rivals.EliteTier(1001)!=-1 ||
            Rivals.RankProgress(1290,1310)!="Rank 3 to 4   10/100" ||
            Rivals.RankProgress(1300,1290)!="Rank 4 to 3   90/100" ||
            Rivals.RankProgress(3000,3020)!="Rank 21   MAX")throw new Exception("Elite or result");
        Console.WriteLine("Elite ranges, 15 items, ties, rollover and rank progress passed.");
        for(int day=1;day<=12;day++){
            var j=new Rivals.Journal{day=day,best=3};
            if(Rivals.Messages(j).Count!=3)throw new Exception("Slots");
            for(int i=0;i<66;i++)Rivals.Advance(j,true,true,false,false,3);
            for(int i=0;i<4;i++)Rivals.Advance(j,false,true,i%2==0,i%2!=0,4);
            if(j.earned[1]!=470||j.earned[2]!=180)throw new Exception("Daily payouts "+j.earned[1]+" "+j.earned[2]);
        }
        Console.WriteLine("Reward tabs, 12 quest rotations and milestones passed.");
        var roster=JsonConvert.DeserializeObject<Rivals.Rival[]>(File.ReadAllText(Path.Combine(game,"UserData/Rivals/roster.json")));
        var tales=JsonConvert.DeserializeObject<Rivals.Tale[]>(File.ReadAllText(Path.Combine(game,"UserData/Rivals/tales.json")));
        if(tales.Length!=218 || tales.Select(x=>x.template).Distinct().Count()!=218 || tales.Select(x=>x.bot).Distinct().Count()!=218)throw new Exception("Tales catalog");
        var native=new GwentUnity.CategoryDef();
        var line=new GwentUnity.ChallengeDef();
        Rivals.Put(native,"m_challenges",new List<GwentUnity.ChallengeDef>{line});
        Rivals.Put(line,"m_matches",new List<GwentUnity.MatchDef>{new GwentUnity.MatchDef()});
        var allIds=new HashSet<int>();
        for(int mode=0;mode<3;mode++){
            var routes=Rivals.Routes(mode);
            foreach(var route in routes){
                for(int i=0;i<route.count;i++)if(!allIds.Add(route.start+i))throw new Exception("Duplicate mission");
                for(int mask=0;mask<(1<<route.count);mask++){
                    var j=new Rivals.Journal();
                    for(int i=0;i<route.count;i++)if((mask & (1<<i))!=0)j.tales.Add(tales[route.start+i].template);
                    var category=Rivals.BuildPage(new List<GwentUnity.CategoryDef>{native},tales,j,new[]{route},mode).Single();
                    var nodes=category.Challenges.SelectMany(x=>x.Matches).ToArray();
                    if(nodes.Length!=route.count || nodes.Count(x=>x.LocalState==GwentUnity.MatchState.Completed)!=j.tales.Count ||
                       (j.tales.Count<route.count && !nodes.Any(x=>x.LocalState==GwentUnity.MatchState.Unlocked)) ||
                       nodes.Where((x,i)=>x.Rewards[0].Number!=10*tales[route.start+i].target).Any())throw new Exception("Campaign rewards or route");
                }
            }
        }
        if(allIds.Count!=218 || native.Challenges[0].Matches.Count!=1)throw new Exception("Campaign coverage");
        Console.WriteLine("All 218 campaign nodes, unlock combinations and ore values passed.");
        var indices=Rivals.chapterStart.SelectMany((start,i)=>Enumerable.Range(start,Rivals.chapterSize[i])).ToArray();
        if(indices.Distinct().Count()!=218 || indices.Min()!=0 || indices.Max()!=217)throw new Exception("Chapter coverage");
        foreach(var t in tales){
            var settings=new GwentGameplay.Settings.BattleSettings();
            if(String.IsNullOrEmpty(Rivals.Formation(t,settings)) ||
                !settings.TopSide.Melee.Concat(settings.TopSide.Siege).Concat(settings.TopSide.Ranged).Any(x=>x.TemplateId>0) ||
                !settings.BottomSide.Melee.Concat(settings.BottomSide.Siege).Concat(settings.BottomSide.Ranged).Any(x=>x.TemplateId>0))
                throw new Exception("Empty formation: "+t.name);
            if(t.group=="Puzzle" && (settings.P1.ShuffleDeck || settings.P2.ShuffleDeck))throw new Exception("Puzzle shuffle");
            if(t.group=="Puzzle")Rivals.MakeDeck(Rivals.Loan(t,roster));
            var bot=roster[t.bot-1].ForTale(roster[0],t);
            Rivals.MakeDeck(bot);
            if(t.Goal()==null || t.Meets(new[]{1}) ||
               !(t.Meets(new[]{2,9}) || t.Meets(new[]{-1,10,12}))) throw new Exception("Impossible objective");
        }
        Console.WriteLine("218 Tales loaded and checked.");
        var source=new AIPersonality();
        var seen=new HashSet<int>();
        foreach(var r in roster) {
            var d=Rivals.MakeDeck(r);
            var fast=Rivals.Seconds(r,8,12,1);
            var slow=Rivals.Seconds(r,2,1,3);
            if(fast<0.55f || slow>4.2f || fast==slow) throw new Exception("Pacing "+r.id);
            var info=Rivals.MakeInfo(r,new PlayerVanityData());
            var ai=Rivals.MakeAI(r,source);
            ai.FlattenInheritedValues((EInheritanceFlatteningMethod)28);
            if(Rivals.Timing(r,r.early[0],8,0)<=Rivals.Timing(r,r.early[0],1,0) ||
                Rivals.Timing(r,r.late[0],8,0)>=Rivals.Timing(r,r.late[0],1,0) ||
                Rivals.Timing(r,-1,4,0)!=0)throw new Exception("Timing "+r.id);
            if(d.Cards.Count!=25 || d.Leader.TemplateId!=r.leader || (int)d.FactionId!=r.side ||
                info.Name!=r.name || info.Rank!=r.rank || info.Level!=r.level || info.Vanity.TitleId!=r.title ||
                info.Vanity.BorderId!=r.border || info.Vanity.AvatarId!=r.avatar || info.Personality.PersonalityName!=r.persona ||
                ai.DepthOfCheckingInherited!=r.depth || ai.MaxTimeAllowedInherited!=r.seconds ||
                ai.IntendedDifficultyLevelInherited.ToString()!=r.difficulty || source.DepthOfChecking!=1)
                throw new Exception("Mismatch "+r.id);
        }
        Console.WriteLine("Constructed "+roster.Length+" opponents with the game assemblies.");
        string dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());
        Directory.CreateDirectory(dir);
        var cfg=Path.Combine(dir,"test.json");
        foreach(string user in new[]{"Solo","Other"}) {
            File.WriteAllText(cfg, JsonConvert.SerializeObject(new {username=user,server_ip="127.0.0.1",gwent_path=game}));
            if(Rivals.IsSolo(cfg,game)!=(user=="Solo") || Rivals.IsSolo(cfg,dir)) throw new Exception("Solo profile");
        }
        File.WriteAllText(cfg,JsonConvert.SerializeObject(new {username="Solo",server_ip="192.0.2.1",gwent_path=game}));
        if(Rivals.IsSolo(cfg,game)) throw new Exception("Non-local");
        File.Delete(cfg);
        var matches=Rivals.Search(roster,"grandmaster skellige");
        if(matches.Length==0 || Array.Exists(matches,r=>r.rank!=21 || r.faction!="Skellige") ||
            Rivals.Search(roster,"10000")[0].id!=10000 || Rivals.Search(roster,"Jora oak")[0].id!=850)
            throw new Exception("Player search");
        Console.WriteLine("Local profile guard and player search passed.");
        var select=Path.Combine(dir,"select.txt");
        File.WriteAllText(select,"random");
        for(int i=0;i<10000;i++) seen.Add(Rivals.Choose(dir,roster).id);
        if(seen.Count!=10000)throw new Exception("Duplicate draws");
        File.WriteAllText(select,"rank 21");
        if(Rivals.Choose(dir,roster).rank!=21)throw new Exception();
        File.WriteAllText(select,"700");
        if(Rivals.Choose(dir,roster).id!=700)throw new Exception();
        File.WriteAllText(select,"off");
        if(Rivals.Choose(dir,roster)!=null)throw new Exception();
        File.WriteAllText(select,"grandmaster");
        if(Rivals.Choose(dir,roster).rank!=21)throw new Exception("Grandmaster");
        var rng=new Random(19);
        var table=new Rivals.Ladder();
        for(int i=0;i<200;i++){
            var rival=Rivals.Match(roster,table,rng);
            if(Math.Abs(rival.rank-table.Rank)>2 || rival.id==table.lastId) throw new Exception("Match");
            table.lastId=rival.id;
            table.Finish(rival.rating,i<90?1:i<110?0.5:0);
            if(i==89 && table.Rank!=21)throw new Exception("Promotion");
        }
        if(table.Rank!=1 || table.wins!=90 || table.draws!=20 || table.losses!=90) throw new Exception("Standings");
        Console.WriteLine("200 local ranked pairings and results passed.");
        var valid=new ushort[]{7,8,9};
        if(!Rivals.Repair(valid,null,0,1,true).SequenceEqual(new ushort[]{7}) ||
            !Rivals.Repair(valid,new List<ushort>{99,8,8},2,2,true).SequenceEqual(new ushort[]{8,7}) ||
            Rivals.Repair(valid,null,0,1,false).Any() || Rivals.Repair(new ushort[0],null,0,1,true).Any() ||
            !Rivals.Repair(valid,new List<ushort>{9},0,1,true).SequenceEqual(new ushort[]{9}))
            throw new Exception("Repair");
        Console.WriteLine("Choices passed. Chatter counts: "+String.Join(", ",roster.GroupBy(Rivals.Chatter).OrderBy(g=>g.Key).Select(g=>g.Count().ToString()).ToArray()));
        var lib=JsonConvert.DeserializeObject<Rivals.Pick[]>(File.ReadAllText(Path.Combine(game,"UserData/Rivals/draft.json")));
        for(int j=0;j<50;j++) {
            var picks=new List<int>();
            for(int i=0;i<27;i++) {
                var options=Rivals.Offer(lib,j,i);
                if(options.Select(p=>p.id).Distinct().Count()!=4 || options.Any(p=>(p.tier==1)!=(i==26))) throw new Exception("Draft");
                picks.Add(options[rng.Next(4)].id);
            }
            var trial=new Rivals.Run{seed=j,picks=picks};
            for(int w=1;w<9;w++){
                trial.wins=w;
                int a,b;
                var offer=Rivals.Upgrade(trial,lib,out a);
                var same=Rivals.Upgrade(JsonConvert.DeserializeObject<Rivals.Run>(JsonConvert.SerializeObject(trial)),lib,out b);
                if(a!=b||a<0||a>=26||offer.id!=same.id||picks.Contains(offer.id)||offer.tier==1)throw new Exception("Trade");
                picks[a]=offer.id;
            }
            if(Rivals.DraftDeck(picks,lib).Cards.Count!=26)throw new Exception("Arena");
        }
        for(int w=0;w<=9;w++)for(int l=0;l<=3;l++) {
            var run=new Rivals.Run {wins=w,losses=l};
            for(int j=0;j<w;j++)run.defeated.Add(5001+j);
            var encounters=Rivals.Encounters(run,roster);
            if(encounters.LivesCount!=3-l||encounters.GetMatchWins()!=w ||
               encounters.MatchesData.Count(x=>x.IsPlayable)!=(run.Done?0:1))throw new Exception("Encounter state");
        }
        Console.WriteLine("50 Arena drafts and 40 encounter states passed.");

        var before=roster.Select(x=>x.rank).ToArray();
        Rivals.StartSeason(roster,null,1);
        var top=Rivals.Page(roster,table,0,20,GwentWebServiceClient.DTO.LeaderboardContinent.GLOBAL);
        var bottom=Rivals.Page(roster,table,500,20,GwentWebServiceClient.DTO.LeaderboardContinent.GLOBAL);
        if(top.TotalCount!=10001||top.Items.Count!=20||bottom.Items.Count!=1||bottom.Items[0].Position!="10001")throw new Exception("Paging");
        foreach(var x in roster) {
            var parts=Rivals.ProfileFor(x,13).Components;
            if(parts.Item1.PublicProfileCollectionStats.CollectionStats.FactionStats.Count!=6 ||
                parts.Item3.PublicProfile.Stats.Wins.Count!=5)throw new Exception("Faction history");
            if(parts.Item5.Username!=x.name||parts.Item3.PublicProfile.Progress.Level!=x.level||
               parts.Item4.ProfileInventory.EquippedItems[0].ItemDefinition.Id!=x.avatar)throw new Exception("Profile "+x.id);
        }
        Console.WriteLine("Native leaderboard pages and all profiles passed.");
        var data=Rivals.Simulate(57600,rng);
        int moved=roster.Where((r,i)=>r.rank!=before[i]).Count();
        if(moved==0 || data.wins.Sum()!=data.losses.Sum() || data.wins.Sum()*2+data.draws.Sum()!=2*data.games ||
            roster.Any(x=>x.rank!=1+(x.rating-1000)/100))throw new Exception("Season");
        var copy=JsonConvert.DeserializeObject<Rivals.Season>(JsonConvert.SerializeObject(data));
        Rivals.StartSeason(roster,copy,2);
        if(!roster.Select(r=>r.rating).SequenceEqual(data.score))throw new Exception("Reload");
        Console.WriteLine(data.games+" simulated matches; "+moved+" changed ranks. Reload passed.");
        File.Delete(select);File.Delete(Path.Combine(dir,"practice-10000.txt"));Directory.Delete(dir);
        Console.WriteLine("Rotation, rank, exact ID and off passed.");
    }
}
