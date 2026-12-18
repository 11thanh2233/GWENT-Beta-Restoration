using System;
using System.IO;
using System.Linq;
using GwentGameplay;
using GwentUnity;
using Newtonsoft.Json;

public sealed partial class Rivals
{
    internal sealed class Tale {
        public string name,group,relic,source;
        public int template,rule,target,bot,lead;
        public string Goal(){
            return new[]{"Win the duel","Win in two rounds","Lose the opener and win","Win in three rounds",
                "Win a round by "+target+" or less and win the duel","Win the last round by "+target+" or more and win",
                "Win round one and the duel","Win two rounds by "+target+" or more"}[rule];
        }
        public bool Meets(int[] margins){
            if(margins.Length<2)return false;
            switch(rule){
                case 1:return margins.Length==2;
                case 2:return margins[0]<0;
                case 3:return margins.Length==3;
                case 4:return margins.Any(x=>x>0 && x<=target);
                case 5:return margins.Last()>=target;
                case 6:return margins[0]>0;
                case 7:return margins.Count(x=>x>=target)>=2;
                default:return true;
            }
        }
    }
    static Tale[] tales;
    static Tale selectedTale,activeTale;
    static int taleHost;
    static readonly int[] milestonesTales={1,7,34,100,218};
    static readonly string[] taleTitles={"Keeper of Embers","Rider of the Longest Night","The Last Riddle","Marshal of Lost Roads","The Unwritten King"};
    static string TaleCommand(string q,int host){
        if(q=="/tales off"){selectedTale=null;return "Standard duels restored.";}
        if(tales==null)tales=JsonConvert.DeserializeObject<Tale[]>(File.ReadAllText(Path.Combine(Folder,"tales.json")));
        ResetJournal();
        int n;
        if(q=="/tales" || q=="/tales next")n=Array.FindIndex(tales,x=>!logbook.tales.Contains(x.template))+1;
        else if(!int.TryParse(q.Substring(6).Trim(),out n))n=0;
        if(n<1 || n>tales.Length)return "Choose /tales 1 to 218 or /tales off. Cleared "+logbook.tales.Count+"/218.";
        taleHost=host;
        var t=selectedTale=tales[n-1];
        return "#"+n+" "+t.name+" ("+t.group+"). "+t.Goal()+". "+
            (logbook.tales.Contains(t.template)?"Cleared. ":"First win +"+t.target*10+" ore. ")+"Challenge me to duel. /tales off to cancel.";
    }
    static void FinishTale(bool victory,RoundInfo[] rounds){
        var t=activeTale;
        var margins=rounds.Select(x=>(x.WinnerId==EPlayerId.P1?1:x.WinnerId==EPlayerId.P2?-1:0)*
            Math.Abs(x.PlayerScores[0]-x.PlayerScores[1])).ToArray();
        if(!victory || !t.Meets(margins)){resultMessage=t.name+" / Retry - "+t.Goal();return;}
        ResetJournal();
        resultMessage=t.name+" completed.";
        if(logbook.tales.Contains(t.template))return;
        logbook.tales.Add(t.template);
        logbook.earned[1]+=t.target*10;
        SaveLocal(journalPath,logbook);
        oreWon+=t.target*10;
        int i=Array.IndexOf(milestonesTales,logbook.tales.Count);
        if(i>=0)resultMessage+=" Title earned - "+taleTitles[i];
        resultMessage+=" "+logbook.tales.Count+"/218";
        tasks.Enqueue(()=>InventoryManager.Instance.FetchUserCurrencies());
    }
}
