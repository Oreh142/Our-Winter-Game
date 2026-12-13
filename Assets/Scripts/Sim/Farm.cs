using System;
using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        static readonly Vector3 Spawn = new Vector3(0,0,-4);
        const float SprayRadius=4.6f, BeaconRadius=6f;

        public static WorldState Create(int seed)
        {
            var w=new WorldState { Seed=seed };
            Add(w, SiteKind.Well, Well);
            Add(w, SiteKind.Depot, Depot);
            // A complete first order, partly grown. Put an unwatered bed straight ahead.
            Add(w, SiteKind.Plot, Vector3.zero).Crop=Tool.Rye;
            var starter=Add(w, SiteKind.Plot,new Vector3(-Grid,0,0));
            starter.Crop=Tool.Rye;
            starter.Watered=true;
            starter.Growth=.48f;
            Add(w, SiteKind.Plot,new Vector3(Grid,0,0)).Crop=Tool.Beet;
            Add(w, SiteKind.Plot,new Vector3(Grid*2,0,0)).Crop=Tool.Moon;

            // The closest wood and iron stay fixed so every seed is viable. Each
            // extra pair occupies its own strip away from the walk back to the well.
            var rnd=new System.Random(seed);
            for(int side=-1; side<=1; side+=2)
            {
                Add(w, SiteKind.Stump,new Vector3(side*11,0,-3));
                Add(w, SiteKind.Scrap,new Vector3(side*11,0,-8));
                for(int i=0; i<4; i++)
                {
                    int x=(2+i*3+rnd.Next(2))*side;
                    int z=-(13+rnd.Next(3)+((i&1)==1 ? 2 : 0));
                    if(x*x+z*z>400) z=-15;
                    Add(w,(i%2==0)==(side<0)?SiteKind.Stump:SiteKind.Scrap,new Vector3(x,0,z));
                }
            }
            EnsureTables(w);
            SeedGrove(w,0);
            return w;
        }

        static Site Add(WorldState w,SiteKind kind,Vector3 pos)
        {
            var site=new Site { Id=++w.NextId, Kind=kind, Pos=pos };
            w.Sites.Add(site);
            return site;
        }

        public static Worker Join(WorldState w,ulong id,string name)
        {
            NormalizePack(w);
            var p=Player(w,id);
            if(p!=null) return p;
            p=new Worker { Id=id, Name=name??"", Pos=Spawn };
            w.Workers.Add(p);
            return p;
        }

        public static void Leave(WorldState w,ulong id)
        {
            var p=Player(w,id);
            if(p==null) return;
            CutLines(w,p);
            if(p.Tractor)ParkTractor(w,p);
            HandOver(w,p);
            w.Workers.Remove(p);
        }

        static void Announce(WorldState w,string message)
        {
            w.Notice=message;
            w.NoticeId++;
        }

        static float DistanceSq(Vector3 a,Vector3 b)
        {
            float x=a.x-b.x, z=a.z-b.z;
            return x*x+z*z;
        }

        static bool Near(Vector3 a,Vector3 b,float reach) => DistanceSq(a,b)<=reach*reach;
        static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

        public static bool CanPlace(WorldState w,Vector3 point)
        {
            var a=Snap(point);
            if(!Finite(a.x)||!Finite(a.z))return false;
            if(PenBlocked(w,a)||InParking(a))return false;
            foreach(var site in w.Sites)
                if(site.Kind==SiteKind.Workbench&&Near(site.Pos,a,1.95f))return false;
            if(IslandAt(a)>0)return IslandPlot(w,a);
            if(Near(a,TractorHome,2.6f))return false;
            if(Mathf.Abs(a.x)>12f||a.z< -10||a.z>13) return false;
            if(a.x>=4.5f && a.z>=0f && a.z<=7.5f) return false; // house and porch
            if(Near(a,AirPad,3.1f)) return false;
            if(Near(a,Well,2f)||Near(a,Spawn,.9f)) return false;
            foreach(var s in w.Sites) if(Near(s.Pos,a,1.35f)) return false;
            return true;
        }

        public static float GrowTime(Tool t) => t==Tool.Rye?38f:t==Tool.Beet?55f:78f;

        static void Grow(WorldState w, float dt)
        {
            float radius=Irrigation(w),beacon=BeaconRange(w);
            foreach(var s in w.Sites)
            {
                if(s.Cooldown>0) s.Cooldown=Mathf.Max(0,s.Cooldown-dt);
                if(s.Kind==SiteKind.Tree)GrowTree(w,s,dt);
                if(s.Kind==SiteKind.Sprinkler && s.Cooldown<=0 && s.Tank>0)
                    Irrigate(w,s,radius);
                if(s.Kind==SiteKind.Plot && s.Watered && s.Growth<1)
                {
                    float rate=s.Crop==Tool.Moon && w.Phase==Phase.Night ? 1.5f:1f;
                    s.Growth=Mathf.Min(1,s.Growth+dt*rate*IslandRate(w,s)*(1+.35f*Mastery(w,Discipline.Field))/GrowTime(s.Crop));
                }
                if(s.Kind==SiteKind.Beacon && s.Cooldown<=0)
                {
                    Beast closest=null;
                    float distance=beacon*beacon;
                    foreach(var b in w.Beasts)
                    {
                        float d=DistanceSq(b.Pos,s.Pos);
                        if(d>distance) continue;
                        closest=b;
                        distance=d;
                    }
                    if(closest!=null)
                    {
                        Damage(w,closest,10);
                        s.Cooldown=2.25f;
                    }
                }
            }
        }

        // Split long host frames so a hitch cannot skip a windup, a train arrival or daybreak.
        public static void Tick(WorldState w,float dt)
        {
            if(!Finite(dt)) return;
            NormalizePack(w);
            while(dt>0)
            {
                float step=Mathf.Min(dt,.1f);
                dt-=step;
                Clock(w,step);
                BenchTick(w,step);
                AutoTick(w,step);
                AirTick(w,step);
                LineTick(w,step);
                TractorTick(w,step);
                HatcheryTick(w,step);
                TrainTick(w,step);
                TrackRiders(w,step);
                foreach(var p in w.Workers)
                {
                    p.HurtCd=Mathf.Max(0,p.HurtCd-step);
                    p.AttackCd=Mathf.Max(0,p.AttackCd-step);
                    if(p.Hp>0) continue;
                    p.Speaking=false;
                    Stow(p);CutLines(w,p);Stand(p);
                    p.Respawn=Mathf.Max(0,p.Respawn-step);
                    if(p.Respawn>0) continue;
                    p.Hp=100;
                    p.Pos=Spawn;
                    p.HurtCd=3f;
                    p.Water=WaterCapacity;
                }
                Grow(w,step);
                foreach(var enemy in w.Beasts) Behave(w,enemy,step);
            }
            SyncPack(w);
        }

        static void Clock(WorldState w,float dt)
        {
            w.Time+=dt;
            if(w.Time>=DayLength)
            {
                w.Time-=DayLength;
                w.Day++;
                w.Wave=0;
                foreach(var p in w.Workers) if(p.Hp>0) p.Hp=Mathf.Min(100,p.Hp+25);
                if(!TrainBusy(w)) Announce(w,"Рассвет. Здоровье +25");
            }
            w.Phase=w.Time<NightAt?(w.Time<SunsetAt?Phase.Day:Phase.Sunset):Phase.Night;
            if(w.Wave==0 && w.Time>=SunsetAt)
            {
                if(!TrainBusy(w)) Announce(w,"Сводка с вышки. Ночью ожидается хороший клёв");
                w.Wave=1;
            }
            if(w.Wave==1 && w.Time>=NightAt)
            {
                w.Wave=2;
                if(!TrainBusy(w)) Announce(w,"Ночная рыбалка   ·   С машины или верхом на рыбе");
            }
        }
    }
}
