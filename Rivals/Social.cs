using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using GwentUnity;
using GwentUnity.Social;
using GwentUnity.Vanity;
using GwentGameplay;
using SocialFeatures.Model;
using SocialFeatures.DataSource;
using SocialFeatures.Manager;
using GwentWebServiceClient.DTO;
using GwentWebServiceClient.Services;
using Newtonsoft.Json;
using HarmonyLib;
using UnityEngine;

public sealed partial class Rivals
{
    const ulong botBase=8700000000000000UL;
    sealed class Book {
        public List<int> friends=new List<int>();
        public List<int> recent=new List<int>();
    }
    static Book book;
    static string bookFile {get{return Path.Combine(Folder,"contacts.json");}}
    static void LoadSocial()
    {
        book=File.Exists(bookFile)?JsonConvert.DeserializeObject<Book>(File.ReadAllText(bookFile)):new Book();
        if(book.recent.Count==0 && File.Exists(history))
            foreach(string line in File.ReadAllLines(history).Reverse()) {
                int id;var fields=line.Split('\t');
                if(fields.Length>1&&int.TryParse(fields[1],out id)&&id>0&&id<=roster.Length&&!book.recent.Contains(id))book.recent.Add(id);
                if(book.recent.Count>=15)break;
            }
    }
    static void Remember(Rival r)
    {
        if(book==null)return;
        book.recent.Remove(r.id);book.recent.Insert(0,r.id);
        if(book.recent.Count>15)book.recent.RemoveAt(15);
        try {SaveLocal(bookFile,book);}catch(IOException e){MelonLoader.MelonLogger.Warning(e.Message);}
    }
    static Rival Lookup(ulong id)
    {
        return id>botBase && id<=botBase+(ulong)roster.Length?roster[(int)(id-botBase)-1]:null;
    }
    static PersonaInfo Persona(Rival r)
    {
        var p=new PersonaInfo(botBase+(ulong)r.id);
        Call(p,"set_Name",r.name);
        return p;
    }
    static void Actions(Contact c,bool friend)
    {
        c.Friendship=friend?Contact.FriendshipType.Friend:Contact.FriendshipType.NotFriend;
        var a=c.AvaialableActions;
        a.Clear();a.Add(ContactActionType.ViewProfile);
        if(!friend)a.Add(ContactActionType.InviteFriend);
        if(friend)a.Add(ContactActionType.Chat);
        a.Add(ContactActionType.ChallengeToDuel);
        if(friend)a.Add(ContactActionType.RemoveFriend);
    }
    static Contact AsContact(Rival r)
    {
        var c=new Contact {Name=r.name,IsOnline=OnlineStatus.Online,Platform=RedTools.Platforms.GOG,
            AccountStatus=Contact.GwentStatusType.HasGwentAccount,Privacy=Contact.PrivacySettings.Available};
        Call(c,"set_Persona",Persona(r));
        Actions(c,book.friends.Contains(r.id));
        var manager=PlayerGameVanityResourcesManager.Instance;
        if(manager!=null)c.PlayerVanityResources=manager.LoadVanityData(new PlayerVanityData{AvatarId=r.avatar,BorderId=r.border,TitleId=r.title});
        return c;
    }
    static void PrepareSocial()
    {
        if(ConfigManager.Features!=null)ConfigManager.Features.Invites=true;
    }
    static SocialPanel Panel()
    {
        return Resources.FindObjectsOfTypeAll<SocialPanel>().FirstOrDefault(p=>p.gameObject.activeInHierarchy);
    }
    static bool FriendTab()
    {
        var panel=Panel();
        if(panel!=null) {
            AccessTools.Field(typeof(SocialPanel),"m_LastViewedPanelSection").SetValue(panel,SocialPanel.ScocialPanelSection.Contacts);
            if(!panel.IsWindowOpen)panel.OpenSocialWindow();
            else if((SocialPanel.ScocialPanelSection)Call(panel,"get_CurrentSection")!=SocialPanel.ScocialPanelSection.Contacts)panel.ToggleContacts();
        }
        else Notify("Open Contacts in the social menu to search for a rival.");
        return false;
    }
    static void PopulateContacts()
    {
        var sections=SocialController.Instance.ContactsController.ContactSections;
        foreach(var kind in new[]{ContactsSection.SectionType.Friend,ContactsSection.SectionType.Recent}) {
            var section=sections.FirstOrDefault(x=>x.Type==kind);
            if(section==null){section=new ContactsSection{Type=kind};sections.Add(section);}
            Fill(section);
        }
        MelonLoader.MelonLogger.Msg("Native contacts opened");
    }
    static void Fill(ContactsSection section)
    {
        if(section.Type==ContactsSection.SectionType.Invitation)return;
        section.Contacts.Clear();
        foreach(int id in section.Type==ContactsSection.SectionType.Friend?book.friends:book.recent)
            if(id>0 && id<=roster.Length)section.Contacts.AddUniqueContact(AsContact(roster[id-1]));
    }
    static bool SearchNative(string __0,Action<Contact> __1)
    {
        var term=(__0??"").Trim();
        var r=roster.FirstOrDefault(x=>String.Equals(x.name,term,StringComparison.OrdinalIgnoreCase));
        if(r==null && term.Length>0)r=Search(roster,term).FirstOrDefault();
        tasks.Enqueue(()=>__1(r==null?null:AsContact(r)));return false;
    }
    static bool SetFriend(Contact c,Action<bool> done,bool value)
    {
        var r=Lookup(c.Persona.ServiceID);
        if(r==null)return true;
        if(value && !book.friends.Contains(r.id))book.friends.Add(r.id);
        if(!value)book.friends.Remove(r.id);
        SaveLocal(bookFile,book);Actions(c,value);
        var controller=SocialController.Instance.ContactsController;
        c.OnContactUpdated.Invoke(c,"moved");
        foreach(var s in controller.ContactSections) {
            Fill(s);
            s.OnSectionUpdated.Invoke(s,"moved contact");
        }
        if(done!=null)done(true);

        return false;
    }
    static bool AddFriend(Contact __0,Action<bool> __1){return SetFriend(__0,__1,true);}
    static bool RemoveFriend(Contact __0,Action<bool> __1){return SetFriend(__0,__1,false);}
    static bool Duel(Contact __0)
    {
        var r=Lookup(__0.Persona.ServiceID);
        if(r==null)return true;
        var panel=Panel();
        if(panel!=null && panel.IsWindowOpen)panel.ToggleWindowOpen();
        if(!menu){Notify("Open Multiplayer, then Friend Match to challenge "+r.name+".");return false;}
        challenge=r;
        var setup=(AppMatchSetupState)AccessTools.Field(typeof(AppMainMenuMultiplayerState),"m_MatchSetupState").GetValue(multi);
        return OpenQueue(multi,setup,false);
    }

    static bool LocalMessages(Conversation __0){return Lookup(__0.Participant.ServiceID)==null;}
    static bool LocalChat(ConversationController __instance,Conversation __0,string __1)
    {
        var r=Lookup(__0.Participant.ServiceID);
        if(r==null)return true;
        var local=(ConversationMessage)Call(__instance,"CreateLocalMessage");
        local.MessageText=__1;
        __0.AddMessage(local);
        string q=__1.ToLowerInvariant();
        string line=q.Contains("deck")||q.Contains("faction")?r.faction+" today. I'm playing "+r.theme+".":
            q.Contains("rank")?r.division+", rank "+r.rank+". "+r.rating+" points.":
            q.Contains("gg")?"GG. Rematch?":q.Contains("play")||q.Contains("duel")?"I'm ready. Pick Challenge to Duel.":
            Reply(r);
        if(q.Trim().StartsWith("/tales") || q.Trim().StartsWith("tales")){
            try{line=TaleCommand("/"+q.Trim().TrimStart('/'),r.id);}
            catch(Exception e){MelonLoader.MelonLogger.Warning("Tales: "+e.Message);line="Could not load the Tales catalog.";}
        }
        tasks.Enqueue(()=>{
            var msg=(ConversationMessage)Call(__instance,"CreateRemoteMessage",AsContact(r),__0.Participant);
            msg.MessageText=line;
            __0.AddMessage(msg);
        });
        return false;
    }
    static string Reply(Rival r)
    {
        switch(r.trait){
            case "Planner":return "Saving a finisher for round three. You?";
            case "Brawler":return "I'm pushing round one. Try to keep up.";
            case "Bluffer":return "Definitely no tricks in this hand.";
            case "Conserver":return "I'll take the pass if it saves a card.";
            case "Gambler":return "One more mulligan. What could go wrong?";
            case "Raider":return "Ready for a short game?";
            case "Closer":return "Keep an eye on the last card.";
            case "Tactician":return "What's your answer to "+r.theme+"?";
            case "Builder":return "Give me a long round and I'll show you the combo.";
            default:return "Hey! Up for a game against "+r.theme+"?";
        }
    }

    static UserItem Cosmetic(ulong id,ItemTemplate.ItemCategory category)
    {
        var template=new ItemTemplate(null);
        template.Id=id;template.Category=category;
        return new UserItem{Id=id,ItemDefinition=new ItemDefinition{Id=id,ItemTemplate=template}};
    }
    internal static PublicProfileContainer ProfileFor(Rival r,int wins)
    {
        var p=new PublicProfileContainer(Persona(r));
        var parts=p.Components;
        string faction=r.side==2?"Monster":r.side==8?"NorthernKingdom":r.side==16?"Scoiatael":r.faction;
        var rng=new System.Random(r.id*7919);
        var counts=new Dictionary<string,int>();
        var premiums=new Dictionary<string,int>();
        var victories=new Dictionary<string,int>();
        string[] keys={"Skellige","Scoiatael","NorthernKingdom","Nilfgaard","Monster","Neutral"};
        int[] caps={139,134,137,143,155,167};
        int experience=Math.Min(100,r.level+wins/8);
        for(int i=0;i<keys.Length;i++) {
            string key=keys[i];
            bool main=key==faction;
            int affinity=main?rng.Next(34,58):key=="Neutral"?24:rng.Next(1,24);
            int owned=Math.Min(caps[i],caps[i]*(9+experience*7/10+affinity)/100);
            counts[key]=owned;
            premiums[key]=owned*rng.Next(0,experience/2+2)/100;
            if(key!="Neutral")victories[key]=r.level*affinity*rng.Next(4,16)/100+(main?wins:0);
        }
        var collection=new CollectionStats{FactionStats=counts,
            PremiumFactionStats=premiums,NonPremiumFactionStats=counts.ToDictionary(x=>x.Key,x=>x.Value-premiums[x.Key])};
        Call(parts.Item1,"set_PublicProfileCollectionStats",new PublicProfileCollectionStats{CollectionStats=collection,
            FavouriteCard=new FavouriteCard{CardDefinition=new EntityId(new CardDefinition(r.late[0],false).ToFullId())},FavouriteFaction=faction});
        var rank=new PublicProfileRankStats.UserPublicSeasonStats{Id=(ulong)r.rank,Season=1};
        Call(parts.Item2,"set_PublicProfileRankStats",new PublicProfileRankStats{CurrentSeason=rank,BestSeason=new PublicProfileRankStats.UserPublicSeasonStats{Id=(ulong)season.peak[r.id-1],Season=1}});
        Call(parts.Item3,"set_PublicProfile",new PublicProfile{Progress=new PublicProfile.PublicProgressBar{Level=r.level},
            Stats=new PublicProfile.PublicStats{Wins=victories}});
        Call(parts.Item4,"set_ProfileInventory",new PublicProfileInventory{EquippedItems=new List<UserItem>{
            Cosmetic(r.avatar,ItemTemplate.ItemCategory.Avatar),Cosmetic(r.border,ItemTemplate.ItemCategory.Border),
            Cosmetic(r.title,ItemTemplate.ItemCategory.Title)}});
        Call(parts.Item5,"set_Username",r.name);
        return p;
    }
    static bool Inspect(ulong __0,Action<PublicProfileContainer> __1,Action<Exception> __2)
    {
        var r=Lookup(__0);
        if(r==null)return true;
        tasks.Enqueue(()=>{try{__1(ProfileFor(r,season.wins[r.id-1]));}catch(Exception e){MelonLoader.MelonLogger.Error(e);__2(e);}});
        return false;
    }
}
