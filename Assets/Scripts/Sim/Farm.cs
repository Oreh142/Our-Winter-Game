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
            if(p!=null) w.Workers.Remove(p);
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
            if(!Finite(a.x)||!Finite(a.z)||Mathf.Abs(a.x)>12f||a.z< -10||a.z>13) return false;
            if(a.x>=4.5f && a.z>=0f && a.z<=7.5f) return false; // house and porch
            if(Near(a,AirPad,3.1f)) return false;
            if(Near(a,Well,2f)||Near(a,Spawn,.9f)) return false;
            foreach(var s in w.Sites) if(Near(s.Pos,a,1.35f)) return false;
            return true;
        }

        public static float GrowTime(Tool t) => t==Tool.Rye?20f:t==Tool.Beet?30f:46f;

        static void Grow(WorldState w, float dt)
        {
            foreach(var s in w.Sites)
            {
                if(s.Cooldown>0) s.Cooldown=Mathf.Max(0,s.Cooldown-dt);
                if(s.Kind==SiteKind.Sprinkler && s.Cooldown<=0)
                {
                    foreach(var plant in w.Sites)
                        if(plant.Kind==SiteKind.Plot && Near(s.Pos,plant.Pos,SprayRadius))
                            plant.Watered=true;
                    s.Cooldown=2f;
                }
                if(s.Kind==SiteKind.Plot && s.Watered && s.Growth<1)
                {
                    float rate=s.Crop==Tool.Moon && w.Phase==Phase.Night ? 2f:1f;
                    s.Growth=Mathf.Min(1,s.Growth+dt*rate/GrowTime(s.Crop));
                }
                if(s.Kind==SiteKind.Beacon && s.Cooldown<=0)
                {
                    Beast closest=null;
                    float distance=BeaconRadius*BeaconRadius;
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
            // Saves from the old repeating boss cycle can contain a third active
            // visitor. Retire it once, without awarding another drop or losing kills.
            if(w.BossOrder>2)
            {
                w.BossOrder=2;
                w.Beasts.RemoveAll(b=>Boss(b.Kind));
            }
            while(dt>0)
            {
                float step=Mathf.Min(dt,.1f);
                dt-=step;
                Clock(w,step);
                AirTick(w,step);
                foreach(var p in w.Workers)
                {
                    p.HurtCd=Mathf.Max(0,p.HurtCd-step);
                    p.AttackCd=Mathf.Max(0,p.AttackCd-step);
                    if(p.Hp>0) continue;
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
        }

        public static bool RaidNight(WorldState w) => w.Day>0 && w.Day%3==0;
        static bool BossPending(WorldState w) => w.Orders<=2 && w.Orders>w.BossOrder && w.Bosses<w.Orders;

        static void Clock(WorldState w,float dt)
        {
            w.Time+=dt;
            if(w.Time>=DayLength)
            {
                w.Time-=DayLength;
                w.Day++;
                w.Wave=0;
                w.Beasts.RemoveAll(b=>!Boss(b.Kind));
                foreach(var p in w.Workers) if(p.Hp>0) p.Hp=Mathf.Min(100,p.Hp+25);
                Announce(w,"Рассвет. Здоровье +25");
            }
            w.Phase=w.Time<NightAt?(w.Time<SunsetAt?Phase.Day:Phase.Sunset):Phase.Night;
            if(w.Wave==0 && w.Time>=SunsetAt)
            {
                Announce(w,RaidNight(w)?"Сирена! К ночи ждём налёт. Подготовьте маяк":
                    "Сводка с вышки. Ночь тихая, клёв ожидается хороший");
                w.Wave=1;
            }
            if(w.Wave==1&&w.Time>=NightAt&&!RaidNight(w)){
                w.Wave=2;
                Announce(w,"Ночная рыбалка   ·   F у «Жигулей» слева от поля");
            }
            if(w.Wave==1 && w.Time>=NightAt && RaidNight(w))
            {
                Raid(w);
                Announce(w,"На поле идут машины. Уходите из зоны удара");
                w.Wave=2;
            }
            w.Dispatch=Mathf.Max(0,w.Dispatch-dt);
            if(BossPending(w) && w.Dispatch<=TrainDuration-6f)
            {
                w.BossOrder=w.Orders;
                var kind=w.BossOrder==1?BeastKind.Bell:BeastKind.Reaper;
                SpawnBeast(w,kind,new Vector3(-7,0,11));
                Announce(w,Name(kind)+" вышел у платформы");
            }
        }

        static void Raid(WorldState w)
        {
            // One incursion every third night. A defeated squad never respawns that night.
            int count=Mathf.Min(4,2+w.Workers.Count/3);
            for(int i=0;i<count;i++)
            {
                int side=(i+w.Day)%2==0 ? 1:-1;
                var start=i==2?new Vector3(0,0,-13):new Vector3(side*14,0,-2*i);
                SpawnBeast(w,i%2==1?BeastKind.Wisp:BeastKind.Mite,start);
            }
        }
    }
}
