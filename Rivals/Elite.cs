using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using GwentUnity;
using GwentUnity.Vanity;
using GwentWebServiceClient.DTO;
using GwentWebServiceClient.client.DTO;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using Object=UnityEngine.Object;

public sealed partial class Rivals
{
    static readonly int[] limits={1,10,100,500,1000};
    static readonly string[] honors={"The Uncrowned","Ashwing","Frostfang","Coil of Jade","The Antlered"};
    static readonly string[] emblems={"Crown","Phoenix","Wolf","Serpent","Stag"};
    static readonly Color32[] inks={new Color32(255,205,55,255),new Color32(255,83,62,255),new Color32(115,211,255,255),new Color32(68,235,151,255),new Color32(205,145,245,255)};
    internal static int EliteTier(int position)
    {
        return position<1?-1:Array.FindIndex(limits,x=>position<=x);
    }
    static void EliteRewards(List<RewardDefinition> list)
    {
        for(int i=0;i<limits.Length;i++){
            var value=new EventValueSeasonEndElite{SeasonId=1,PositionFrom=i==0?1:limits[i-1]+1,PositionTo=limits[i],VanityGroup=5-i};
            var prize=new Reward{Currencies=new List<CurrencyReward>(),Cards=new List<CardRewardDefinition>(),
                ItemDefinitions=new List<EntityId>{new EntityId((ulong)(49801+i)),new EntityId((ulong)(39801+i)),new EntityId((ulong)(29801+i))}};
            var def=new RewardDefinition{EventType=GrantRewardEventType.season_end_elite_vanity,
                RewardData=new Rewards{List=new List<RewardOption>{new RewardOption{Chance=1,Rewards=prize}}}};
            def.SetEventValue(value);
            list.Add(def);
        }
    }
    internal static int CloseMonth(Season data,int rating,int month)
    {
        if(month<=data.eliteMonth)return -1;
        int tier=-1;
        if(data.eliteMonth>0 && data.elitePlayed){
            // Page() puts Solo ahead of opponents at the same rating.
            data.lastPlace=1+data.score.Count(x=>x>rating);
            tier=EliteTier(data.lastPlace);
            if(tier>=0)data.eliteMask|=1<<tier;
        }
        data.elitePlayed=false;
        data.eliteMonth=month;
        return tier;
    }
    static void CheckMonth()
    {
        var now=DateTime.UtcNow;
        int month=now.Year*12+now.Month;
        if(month<=season.eliteMonth)return;
        bool first=season.eliteMonth==0;
        int tier=CloseMonth(season,ladder.rating,month);
        if(first && File.Exists(history)){
            foreach(var row in File.ReadAllLines(history)){
                DateTime local;
                if(DateTime.TryParse(row.Split('\t')[0],out local)){
                    var utc=local.ToUniversalTime();
                    if(utc.Year*12+utc.Month==month){season.elitePlayed=true;break;}
                }
            }
        }
        SaveLocal(seasonFile,season);
        if(tier>=0)resultMessage="Season finish #"+season.lastPlace+"   "+honors[tier]+"   Avatar, border and title earned.";
    }

    static string scoreLine,rankLine;
    internal static string RankProgress(int before,int rating)
    {
        int old=1+(before-1000)/100,rank=1+(rating-1000)/100;
        string prefix="Rank "+(rank==old?"":old+" to ")+rank;
        return prefix+(rank==21?"   MAX":"   "+(rating%100)+"/100");
    }
    static void ScorePanel(UIOutcomeScores __instance)
    {
        if(scoreLine==null)return;
        __instance.Player1Name.text=displayName+"   "+scoreLine;
        __instance.Player1Title.SetRawText(rankLine);
        __instance.Player1Title.gameObject.SetActive(true);
    }

    static readonly Dictionary<string,string> eliteText=new Dictionary<string,string>();
    static bool TranslateElite(string __0,ref string __result)
    {
        if(__0=="Reward_Progress_right_half"){__result="/ {0} ROUNDS PLAYED";return false;}
        if(__0==null || !__0.StartsWith("solo_elite_",StringComparison.Ordinal))return true;
        return !eliteText.TryGetValue(__0,out __result);
    }
    static Sprite Emblem(string name)
    {
        var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!ImageConversion.LoadImage(image,File.ReadAllBytes(Path.Combine(Folder,"Elite/"+name+".png")),true))
            throw new InvalidDataException(name);
        image.wrapMode=TextureWrapMode.Clamp;
        var icon=Sprite.Create(image,new Rect(0,0,image.width,image.height),new Vector2(.5f,.5f),100f,0,SpriteMeshType.FullRect);
        icon.name="solo_elite_"+name;
        return icon;
    }
    static GameObject eliteRoot;
    static void LoadEliteArt(VanityAssetsLoader __instance)
    {
        try{
            var avatars=(Dictionary<ulong,AvatarDefinition>)ReadField(__instance,"m_Avatars");
            var borders=(Dictionary<ulong,BorderDefinition>)ReadField(__instance,"m_Borders");
            var titles=(Dictionary<ulong,TitleDefinition>)ReadField(__instance,"m_Titles");
            if(avatars.Count==0 || avatars.ContainsKey(49801))return;
            var portrait=avatars.Values.First(x=>x && x.AvatarIcon && !x.IsSinglePlayer);
            var frame=borders.OrderBy(x=>x.Key).Select(x=>x.Value).First(x=>x && x.BorderPrefab && x.BorderPrefab.BorderImage && x.BorderIcon);
            if(eliteRoot)Object.Destroy(eliteRoot);
            eliteRoot=new GameObject("Solo Elite borders");
            eliteRoot.SetActive(false);
            Object.DontDestroyOnLoad(eliteRoot);
            for(int i=0;i<limits.Length;i++){
                string key="solo_elite_"+i;
                eliteText[key]=honors[i];
                string[] colors={"Imperial gold","Ember red","Glacier blue","Jade green","Amethyst"};
                eliteText[key+"_avatar"]=emblems[i];
                eliteText[key+"_border"]=emblems[i]+" frame";
                eliteText[key+"_desc"]=colors[i]+" / Finish "+(i==0?"first":(limits[i-1]+1)+"-"+limits[i])+" on the global Solo leaderboard in a ranked season.";
                var a=Object.Instantiate(portrait);
                a.BaseAssetId=(ulong)(49801+i);
                a.AvatarIcon=Emblem("avatar"+i);
                a.AvatarTauntSelectorIcon=a.AvatarIcon;
                a.NameLocalizationKey=key+"_avatar";
                a.DescriptionLocalizationKey=key+"_desc";
                a.AdditionalDescriptionLocalizationKey=String.Empty;
                var b=Object.Instantiate(frame);
                b.BaseAssetId=(ulong)(39801+i);
                b.BorderIcon=Emblem("border"+i);
                b.BorderPrefab=Object.Instantiate(frame.BorderPrefab,eliteRoot.transform,false);
                b.BorderPrefab.BorderImage.sprite=b.BorderIcon;
                b.BorderTitleLocalizationKey=key+"_border";
                b.BorderDescriptionLocalizationKey=key+"_desc";
                var title=ScriptableObject.CreateInstance<TitleDefinition>();
                title.BaseAssetId=(ulong)(29801+i);
                title.TitleColor=inks[i];
                title.TitleLocalizationKey=key;
                title.TitleDescriptionLocalziationKey=key+"_desc";
                avatars.Add(a.BaseAssetId,a);
                borders.Add(b.BaseAssetId,b);
                titles.Add(title.BaseAssetId,title);
                string taleKey="solo_elite_tale_"+i;
                eliteText[taleKey]=taleTitles[i];
                eliteText[taleKey+"_desc"]="Complete "+milestonesTales[i]+" distinct Tales in Friend Match.";
                var story=ScriptableObject.CreateInstance<TitleDefinition>();
                story.BaseAssetId=(ulong)(29811+i);
                story.TitleColor=inks[4-i];
                story.TitleLocalizationKey=taleKey;
                story.TitleDescriptionLocalziationKey=taleKey+"_desc";
                titles.Add(story.BaseAssetId,story);
            }
            MelonLogger.Msg("Registered five Elite cosmetic sets.");
        }catch(Exception e){MelonLogger.Error("Elite cosmetics: "+e);}
    }
    static void EliteHooks(HarmonyLib.Harmony h)
    {
        h.Patch(AccessTools.Method(typeof(UIOutcomeScores),"SetupPlayerInfo"),postfix:Hook("ScorePanel"));
        Patch(h,typeof(Localization.LocalizationManager),"GetTranslationText","TranslateElite");
        h.Patch(AccessTools.Method(typeof(VanityAssetsLoader),"Init"),postfix:Hook("LoadEliteArt"));

    }
}
