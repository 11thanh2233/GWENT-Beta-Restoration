using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using GwentUnity;
using GwentWebServiceClient.DTO;
using GwentWebServiceClient.Services;
using HarmonyLib;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class Rivals
{
    static void RepairSolo(HarmonyLib.Harmony h)
    {
        var delivery=AccessTools.TypeByName("GwentBetaRestorationMod.Patch_VirtualCurrencyPurchaseController_OnStartTransactionSuccess");
        if(delivery!=null)Patch(h,delivery,"OnDeliverySuccess","DeliverSolo");
        else MelonLogger.Error("Solo delivery adapter unavailable");
        Patch(h,typeof(HolidayEventsService),"LoadLocalization","HasHoliday");
        Patch(h,typeof(UIRewardsPreviewRankUpItem),"Initialize","RankArt");
        Patch(h,typeof(UIRewardsPreviewEndOfSeasonItem),"Initialize","RankArt");
        try {
            h.Patch(AccessTools.Method(typeof(UIShopItemsPanel),"UpdateComponentAnimation"),postfix:Hook("FitOffers"));
            Patch(h,typeof(SceneController),"UnregisterScene","BeforeUnregister");
            Patch(h,typeof(AppCMInitializeShop),"OnEnterState","BeginShop");
            Patch(h,typeof(AppCMInitializeShop),"OnLeaveState","FinishShop");
            Patch(h,typeof(AppCMInitializeShop),"OnProductsLoadFail","FinishShop");
            h.Patch(AccessTools.Method(typeof(AppCMInitializeShop),"ProductsLoadSuccess"),postfix:Hook("FinishShop"));
            Patch(h,typeof(TextMeshProUGUI),"OnPreRenderCanvas","ReadyToDraw");
        }catch(Exception e){MelonLogger.Error("Shop layout: "+e);}
    }

    static bool HasHoliday()
    {
        var events=AssetBundleManager.Instance.HolidayEventController;
        var active=events==null?null:ReadField(events,"m_HolidayEvent") as UnityEngine.Object;
        return active!=null && (ReadField(active,"LocalizationFlowchart") as UnityEngine.Object)!=null;
    }

    static void RankArt(SpriteList ___m_RankSprites,int __2)
    {
        if(__2!=21 || ReferenceEquals(___m_RankSprites,null))return;
        var sprites=(List<Sprite>)ReadField(___m_RankSprites,"m_Sprites");
        if(sprites.Count==21)sprites.Add(sprites[20]);
        else if(sprites.Count>21 && sprites[21]==null)sprites[21]=sprites[20];
    }

    internal static float GridScale(int count)
    {
        int rows=(count+2)/3;
        return rows<=2?1f:2f/rows;
    }

    static void FitOffers(UIShopItemsPanel __instance,float __0,List<UIShopItemSelector> ___m_ItemSelectors,
        bool ___m_TransitionFromCategorySelectorAndBack)
    {
        // Adjust only when GWENT just assigned the container's absolute position.
        if(!___m_TransitionFromCategorySelectorAndBack && __0!=0f)return;
        var box=__instance.ItemSelectorContainer;
        if(!box || ___m_ItemSelectors==null)return;
        int count=___m_ItemSelectors.Count;
        float scale=GridScale(count);
        box.localScale=new Vector3(scale,scale,1f);
        if(scale==1f)return;
        var grid=box.GetComponent<GridLayoutGroup>();
        if(!grid)return;
        var rect=box.rect;
        var pad=grid.padding;
        var cell=grid.cellSize;
        int align=(int)grid.childAlignment;
        float center=rect.xMin+pad.left+1.5f*cell.x+(rect.width-pad.horizontal-3*cell.x)*(align%3)*.5f;
        float top=rect.yMax-pad.top-(rect.height-pad.vertical-2*cell.y)*(align/3)*.5f;
        float extra=cell.y*((count+2)/3-2)*(align/3)*.5f;
        box.localPosition+=new Vector3(center*(1-scale),top*(1-scale)-extra*scale,0);
    }

    // Unload listeners may remove the scene before FinalizeSceneUnload returns.
    static bool BeforeUnregister(SceneController __instance,string __0,bool __1)
    {
        return __1 || __0!="CardManagementScene" || __instance.IsSceneRegistered(__0);
    }

    static AppCMInitializeShop loadingShop;
    static readonly HashSet<TextMeshProUGUI> waitingLabels=new HashSet<TextMeshProUGUI>();
    static void BeginShop(AppCMInitializeShop __instance)
    {
        loadingShop=__instance;
    }
    // ScrollRect can request a canvas rebuild while the product panel is loading.
    // Skip only the draw. Rebuild still clears TMP's dirty flags for the next frame.
    static bool ReadyToDraw(TextMeshProUGUI __instance)
    {
        if(loadingShop==null || !__instance || !__instance.isActiveAndEnabled)return true;
        if(__instance.gameObject.scene.name!="CardManagementScene" &&
           !__instance.GetComponentInParent<UICMShopPanel>())return true;
        waitingLabels.Add(__instance);
        return false;
    }
    static void FinishShop(AppCMInitializeShop __instance)
    {
        if(!ReferenceEquals(loadingShop,__instance))return;
        loadingShop=null;
        foreach(var label in waitingLabels){
            if(!label || !label.isActiveAndEnabled)continue;
            if(!label.font || !label.fontSharedMaterial)Call(label,"LoadFontAsset");
            label.havePropertiesChanged=true;
            label.SetVerticesDirty();
        }
        MelonLogger.Msg("Shop labels ready: "+waitingLabels.Count);
        waitingLabels.Clear();
    }

    // Called only after Solo's delivery endpoint acknowledged the saved order.
    static bool DeliverSolo(VirtualCurrencyPurchaseController __0)
    {
        var order=(ShopTransaction)ReadField(__0,"m_CurrentTransaction");
        if(order==null || ReadField(__0,"m_TransactionSucceded")==null)return false;
        var inventory=InventoryManager.Instance;
        var uid=(ulong)ReadField(__0,"m_CurrentUserId");
        try {
            inventory.FetchUserCurrencies();
            var service=(GwentWSFacade)ReadField(inventory,"m_WebServices");
            service.GetUserItems(uid,page=>{
                var kegs=page.Items.Where(x=>x.ItemDefinition!=null && x.ItemDefinition.Id==1).ToList();
                if(kegs.Count>0)Call(inventory,"AddItems",kegs);
            },e=>MelonLogger.Warning("Solo inventory refresh: "+e.Message));
        }catch(Exception e){MelonLogger.Error("Solo inventory refresh: "+e);}
        // The native path stops the notification timer and unbinds both callbacks.
        Call(__0,"FinishTransactionSuccessfully");
        MelonLogger.Msg("Solo delivery completed.");
        return false;
    }
}
