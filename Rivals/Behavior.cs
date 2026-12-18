using System;
using System.Linq;
using System.Collections.Generic;
using GwentGameplay;
using GwentGameplay.AI;
using GwentGameplay.Vanity.Taunts;
using GwentUnity.Vanity;
using GwentUnity.Vanity.Taunts;
using HarmonyLib;
using MelonLoader;
using UnityEngine;

public sealed partial class Rivals
{
    internal static List<ushort> Repair(IEnumerable<ushort> valid,List<ushort> selected,int min,int max,bool beneficial)
    {
        var allowed=valid.Distinct().ToList();
        var picks=(selected??new List<ushort>()).Where(allowed.Contains).Distinct().Take(max).ToList();
        int need=Math.Min(max,Math.Max(min,beneficial?1:0));
        foreach(var id in allowed) {
            if(picks.Count>=need) break;
            if(!picks.Contains(id)) picks.Add(id);
        }
        return picks;
    }
    static bool Choices(RequestCardChoicesAction __0, AIPlayer ___m_Player, Node ___CurrentSearchingNode,
        ref int ___CurrentCardChoicesDecisionIndex)
    {
        var p=___m_Player;
        if(p==null || p.Id!=EPlayerId.P2 || !(p.Personality is PracticeAI) || __0==null ||
           __0.ValidChoices==null || __0.ValidChoices.Count==0 || __0.MaxChoices<1 ||
           (__0.SelectedChoices!=null && __0.SelectedChoices.Count!=0)) return true;
        int index=___CurrentCardChoicesDecisionIndex;
        var decisions=___CurrentSearchingNode==null?null:___CurrentSearchingNode.CardChoicesDecisionsUsed;
        bool has=decisions!=null && index>=0 && index<decisions.Count;
        var decision=has?decisions[index]:null;
        var ids=decision==null?null:decision.SelectedChoices;
        bool benefit=__0.ChoiceType==ERequestChoiceType.CardToPlay || __0.ChoiceType==ERequestChoiceType.CardToDraw ||
            __0.ChoiceType==ERequestChoiceType.CardToSpawn || __0.ChoiceType==ERequestChoiceType.CardToCopy ||
            __0.ChoiceType==ERequestChoiceType.ChooseCard ||
            (__0.ChoiceType==ERequestChoiceType.CardToMove && __0.ValidChoices.Any(c=>c!=null &&
                (c.GetLocationId()==ELocation.Deck || c.GetLocationId()==ELocation.Graveyard)));
        var valid=__0.ValidChoices.Where(c=>c!=null);
        if(__0.ChoiceType==ERequestChoiceType.CardToPlay && p.Restrictions.ShouldForcePlayCards)
            valid=valid.Where(c=>p.Restrictions.CanPlay(c));
        var fixedIds=Repair(valid.OrderByDescending(c=>benefit?c.Power:0).Select(c=>c.Id),ids,__0.MinChoices,__0.MaxChoices,benefit);
        if(fixedIds.Count==0 || fixedIds.Count<__0.MinChoices || (ids!=null && ids.SequenceEqual(fixedIds))) return true;
        if(has) ___CurrentCardChoicesDecisionIndex++;
        MelonLogger.Msg("Repaired "+__0.ChoiceType+" choice: "+fixedIds.Count);
        foreach(var id in fixedIds) p.AskSelectChoice(__0,__0.ValidChoices.First(c=>c!=null&&c.Id==id),true);
        if(fixedIds.Count<__0.MaxChoices) p.AskFinishChoiceSelection(__0);
        return false;
    }

    static TauntsManager voices;
    static TauntPackDefinition pack;
    static void VoiceReady(TauntsManager __instance,PlayerVanityResources ___m_OpponentVanityResources,
        PlayerVanityResources ___m_LocalPlayerVanityResources)
    {
        voices=__instance;
        pack=___m_OpponentVanityResources==null?null:___m_OpponentVanityResources.TauntPackDefition;
        if(pack==null && ___m_LocalPlayerVanityResources!=null) pack=___m_LocalPlayerVanityResources.TauntPackDefition;
    }
    internal static int Chatter(Rival r)
    {
        int n=(r.id*37+13)%100;
        if(n<22)return 0;
        bool loud=r.trait=="Bluffer"||r.trait=="Brawler"||r.trait=="Raider";
        return n<(loud?43:65)?1:n<(loud?75:95)?2:3;
    }
    static void Speak(PracticeAI ai,int gap,int hand)
    {
        int style=Chatter(ai.Profile);
        int swing=gap-ai.previousGap;
        ai.previousGap=gap;
        float now=Time.realtimeSinceStartup;
        if(style==0 || voices==null || pack==null || now<ai.nextLine || voices.IsOpponentMuted) return;
        if(style==1 && (ai.lines>=2 || (Math.Abs(swing)<12 && hand>2)))return;
        if(style==2 && (ai.lines>=5 || (Math.Abs(swing)<8 && dice.Next(3)!=0)))return;
        var line=ETauntCategoryType.Interesting;
        switch(ai.Profile.trait) {
            case "Bluffer": line=gap>0?ETauntCategoryType.Ridicule:ETauntCategoryType.Threat;break;
            case "Brawler": line=gap<0?ETauntCategoryType.Curses:ETauntCategoryType.Threat;break;
            case "Raider": line=gap>6?ETauntCategoryType.Hurryup:ETauntCategoryType.Threat;break;
            case "Gambler": line=swing>0?ETauntCategoryType.Relief:ETauntCategoryType.Curses;break;
            case "Opportunist": line=swing>6?ETauntCategoryType.Thanks:ETauntCategoryType.Interesting;break;
            default: if(swing<=-8||hand<=2)line=ETauntCategoryType.WellPlayed;
                else if(swing>9)line=ETauntCategoryType.Relief;break;
        }
        ai.nextLine=now+(style==3?4:style==2?16:32);
        try {
            var entry=pack.GetCategoryEntry(line);
            if(entry==null||entry.TauntKeys==null||entry.TauntKeys.Count==0)return;
            var data=new TauntNotificationData{TauntingPlayerId=EPlayerId.P2,CategoryType=line,
                TauntPackId=pack.BaseAssetId,VoiceKey=entry.TauntKeys[dice.Next(entry.TauntKeys.Count)]};
            AccessTools.Method(typeof(TauntsManager),"OnTauntNotification").Invoke(voices,new object[]{data});
            ai.lines++;
        } catch(Exception e){ ai.nextLine=float.MaxValue; MelonLogger.Warning("Taunt skipped: "+e.Message); }
    }
}
