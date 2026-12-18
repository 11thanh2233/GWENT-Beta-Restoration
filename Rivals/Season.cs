using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using MelonLoader;
using Random=System.Random;

public sealed partial class Rivals
{
    internal sealed class Season
    {
        public long updated;
        public int games,eliteMonth,eliteMask,lastPlace;
        public bool elitePlayed;
        public int[] score, wins, losses, draws, peak;
    }
    static Season season;
    static int[] seedRating;
    static float nextUpdate;
    static string seasonFile { get { return Path.Combine(Folder,"season.json"); } }
    static void SaveLocal(string path,object data)
    {
        string tmp=path+".tmp";
        File.WriteAllText(tmp,JsonConvert.SerializeObject(data));
        if(File.Exists(path)) File.Replace(tmp,path,path+".bak"); else File.Move(tmp,path);
    }
    internal static void StartSeason(Rival[] pool,Season data,long now)
    {
        roster=pool;
        foreach(var r in roster) divisions[r.rank]=r.division;
        seedRating=pool.Select(x=>x.rating).ToArray();
        int n=pool.Length;
        season=data??new Season {updated=now, score=(int[])seedRating.Clone(),wins=new int[n],losses=new int[n],draws=new int[n]};
        if(new[]{season.score,season.wins,season.losses,season.draws}.Any(a=>a==null||a.Length!=n)
           || season.score.Any(s=>s<1000||s>3099)) throw new InvalidDataException("Invalid season file");
        if(season.peak==null || season.peak.Length!=n)season.peak=pool.Select(x=>x.rank).ToArray();
        for(int i=0;i<n;i++) SetScore(i,0);
    }
    static void SetScore(int i,int change)
    {
        var r=roster[i];
        r.rating=season.score[i]=Math.Max(1000,Math.Min(3099,season.score[i]+change));
        r.rank=1+(r.rating-1000)/100;
        season.peak[i]=Math.Max(season.peak[i],r.rank);
        r.division=divisions[r.rank];
        r.depth=r.rank<=5?1:r.rank<=13?2:r.rank<=19?3:4;
        r.difficulty=r.rank<=6?"Easy":r.rank<=14?"Normal":"Hard";
    }
    static void Result(int i,double score,int delta)
    {
        if(score==1) season.wins[i]++; else if(score==0) season.losses[i]++; else season.draws[i]++;
        SetScore(i,delta);
    }
    // Background games sample three rounds. No Unity battles run on the menu thread.
    static double RoundValue(int i,int round,Random random)
    {
        var p=roster[i];
        double v=(seedRating[i]-2000)/110.0+p.core*.32;
        if(round==1 && (p.plan=="Tempo"||p.plan=="Pressure")) v+=3;
        if(round==2 && p.plan=="Carryover") v+=4;
        if(round==3 && (p.plan=="Patience"||p.trait=="Closer")) v+=4;
        var priority=round==1?p.early:p.late;
        for(int k=0;k<4;k++) if(Array.IndexOf(priority,p.cards[random.Next(p.cards.Length)])>=0) v+=2;
        return v+(random.NextDouble()-.5)*(18+8*p.risk);
    }
    internal static Season Simulate(int count,Random random)
    {
        for(int k=0;k<count;k++) {
            int a=random.Next(roster.Length), b=-1;
            var first=roster[a];
            for(int j=0;j<48;j++) {
                int other=random.Next(roster.Length);
                if(other!=a && roster[other]!=ratedMatch && Math.Abs(roster[other].rating-first.rating)<=160) {b=other;break;}
            }
            if(first==ratedMatch||b<0) continue;
            int left=0,right=0;
            for(int round=1;round<=3 && left<2 && right<2;round++) {
                double diff=RoundValue(a,round,random)-RoundValue(b,round,random);
                if(diff>=-0.35) left++;
                if(diff<=0.35) right++;
            }
            double outcome=left==right?.5:left>right?1:0;
            int delta=(int)Math.Round(28*(outcome-1/(1+Math.Pow(10,(roster[b].rating-first.rating)/400.0))));
            Result(a,outcome,delta);
            Result(b,1-outcome,-delta);
            season.games++;
        }
        return season;
    }
    static void TickSeason()
    {
        if(season==null || Time.realtimeSinceStartup<nextUpdate) return;
        nextUpdate=Time.realtimeSinceStartup+60;
        CheckMonth();
        long now=DateTime.UtcNow.Ticks;
        int minutes=(int)Math.Min(1440,(now-season.updated)/TimeSpan.TicksPerMinute);
        if(minutes<1) return;
        Simulate(minutes*40,dice);
        season.updated=now;
        try { SaveLocal(seasonFile,season); }
        catch(Exception e) {MelonLogger.Warning("Season save: "+e.Message);}

    }

}
