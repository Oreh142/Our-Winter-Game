using System;
using UnityEngine;

namespace Vysota
{
    public static class Farm
    {
        public static readonly Vector3 Spawn = new Vector3(0,0,-4);
        internal static float SprayRadius => GameRules.Current.Cultivation.SprayRadius;
        internal static float BeaconRadius => GameRules.Current.Cultivation.BeaconRadius;

        public static void RestoreRules(WorldState world)
        {
            var rules = GameRules.Current;
            world.Dispatch = Mathf.Min(world.Dispatch,rules.World.TrainDuration);
            world.Workshop.Rank = Mathf.Min(world.Workshop.Rank,rules.Production.MachineLimit);
            world.Nursery.Rank = Mathf.Min(world.Nursery.Rank,rules.Fishing.BroodRanks);
            world.Nursery.Roe = Mathf.Min(world.Nursery.Roe,rules.Fishing.RoeCapacity);
            var career = world.Career;
            career.Level = Mathf.Min(career.Level,rules.Progression.MaxRank);
            career.XP = Mathf.Min(career.XP,Progression.RankCost(rules.Progression.MaxRank));
            for (int i = 0; i < career.Skills.Length; i++)
                career.Skills[i] = Mathf.Min(career.Skills[i],rules.Progression.MaxSkill);
            foreach (var worker in world.Workers)
            {
                PackEconomy.NormalizePack(world,worker.Pack);
                worker.Hp = Mathf.Min(worker.Hp,rules.Workers.Health);
                worker.Water = Mathf.Min(worker.Water,rules.World.WaterCapacity);
            }
            foreach (var site in world.Sites)
                if (site.Kind == SiteKind.Sprinkler) site.Tank = Mathf.Min(site.Tank,IrrigationTanks.TankCapacity);
            if (world.Time >= rules.World.DayLength)
            {
                world.Day += Mathf.FloorToInt(world.Time / rules.World.DayLength);
                world.Time %= rules.World.DayLength;
            }
            foreach (var record in world.Absent) PackEconomy.NormalizePack(world,record.Pack);
        }

        public static WorldState Create(int seed,System.Collections.Generic.IEnumerable<Vector3> grove=null,FarmLayout layout=null)
        {
            layout??=FarmLayout.Standard();
            layout.Validate();
            var w=new WorldState { Seed=seed,Layout=layout };
            w.Cars.Add(new ParkedCar {Pos=layout.Bays[0].Pos,Yaw=layout.Bays[0].Yaw});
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
                    var point=new Vector3(x,0,z);
                    if(!layout.Reserved(point,0))
                        Add(w,(i%2==0)==(side<0)?SiteKind.Stump:SiteKind.Scrap,point);
                }
            }
            Production.CreateHomeTables(w);
            Forestry.SeedGrove(w,grove);
            Forestry.OuterGrove(w);
            Meadow.Seed(w);
            FarmObject.Spawn(w);
            w.DispatchDepot=w.Objects[layout.Slots<RailwayStation>()[0]].Id;
            return w;
        }

        internal static Site Add(WorldState w,SiteKind kind,Vector3 pos)
        {
            var site=new Site { Id=++w.NextId, Kind=kind, Pos=pos };
            w.Sites.Add(site);
            return site;
        }

        public static Worker Join(WorldState w,ulong id,string name,string profile=null)
        {
            var p=WorldQuery.Player(w,id);
            if(p!=null) return p;
            profile ??= "local:" + id;
            if (w.Workers.Exists(worker => worker.Profile == profile))
                throw new InvalidOperationException("Player already in session");
            var saved = w.Absent.Find(entry => entry.Profile == profile);
            p=new Worker { Id=id, Name=name??"", Pos=Spawn, Profile=profile, Pack=saved?.Pack ?? PackInventory.Starter() };
            if (saved != null) w.Absent.Remove(saved);
            PackEconomy.NormalizePack(w,p.Pack);
            w.Workers.Add(p);
            return p;
        }

        public static void Leave(WorldState w,ulong id)
        {
            var p=WorldQuery.Player(w,id);
            if(p==null) return;
            FarmObject.Release(w,p);
            RescueLines.CutLines(w,p);
            if(w.Works.Puller==id)Hauling.Park(w);
            SchoolFlight.Release(w,id);
            if(p.Tractor)TractorActions.ParkTractor(w,p);
            CrewActions.HandOver(w,p);
            if (p.Profile != null) w.Absent.Add(new StoredPack { Profile=p.Profile, Pack=p.Pack });
            w.Workers.Remove(p);
        }

        internal static void Announce(WorldState w,string message)
        {
            w.Notice=message;
            w.NoticeId++;
        }

        internal static float DistanceSq(Vector3 a,Vector3 b)
        {
            float x=a.x-b.x, z=a.z-b.z;
            return x*x+z*z;
        }

        internal static bool Near(Vector3 a,Vector3 b,float reach) => DistanceSq(a,b)<=reach*reach;
        internal static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

        public static bool CanPlace(WorldState w,Vector3 point)=>CanPlace(w,point,false);
        internal static bool CanPlace(WorldState w,Vector3 point,bool byTractor)
        {
            var a=WorldQuery.Snap(point);
            if(!Finite(a.x)||!Finite(a.z))return false;
            if(FishBreeding.PenBlocked(w,a)||IslandPlan.Blocked(w,a,.71f))return false;
            foreach(var site in w.Sites)
                if(site.Kind==SiteKind.Workbench&&Near(site.Pos,a,1.95f))return false;
            if(IslandPlots.IslandAt(a)!=0||BusPier.Reserved(a,Vector2.one*.71f))return false;
            if(Near(a,TractorActions.TractorHome,2.6f)||Near(a,IslandPlan.CartHome,1.85f))return false;
            if(!Near(a,Vector3.zero,IslandPlots.Radius-1.5f))return false;
            if(a.x>=4.5f && a.x<=12.5f && a.z>=-1 && a.z<=7.5f) return false;
            if(Near(a,new Vector3(-17.7f,0,11.25f),3))return false;
            if(w.Layout.Reserved(a,.7f)||Near(a,Spawn,.9f))return false;
            foreach(var rail in w.Layout.Stations)
                if(Mathf.Abs(rail.Local(a).z-RailTrajectory.TrackOffset)<2.5f)return false;
            if((!byTractor&&w.Works.HasTractor&&Near(w.Tractor.Pos,a,1.65f))||(w.Works.HasCart&&Near(w.Works.CartAt,a,1.33f)))return false;
            foreach(var car in w.Cars)if(Near(car.Pos,a,2.25f))return false;
            foreach(var s in w.Sites)if(Near(s.Pos,a,1.35f))return false;
            return true;
        }

        public static float GrowTime(Tool t) => t==Tool.Rye?GameRules.Current.Cultivation.RyeGrowthSeconds:t==Tool.Beet?GameRules.Current.Cultivation.BeetGrowthSeconds:GameRules.Current.Cultivation.MoonGrowthSeconds;

        static void Grow(WorldState w, float dt)
        {
            float radius=Progression.Irrigation(w),beacon=Progression.BeaconRange(w);
            foreach(var s in w.Sites)
            {
                if(s.Cooldown>0) s.Cooldown=Mathf.Max(0,s.Cooldown-dt);
                if(s.Kind==SiteKind.Tree)Forestry.GrowTree(w,s,dt);
                if(s.Kind==SiteKind.Sprinkler && s.Cooldown<=0 && s.Tank>0)
                    IrrigationTanks.Irrigate(w,s,radius);
                if(s.Kind==SiteKind.Plot && s.Watered && s.Growth<1)
                {
                    float rate=s.Crop==Tool.Moon && w.Phase==Phase.Night ? GameRules.Current.Cultivation.NightGrowthMultiplier:1f;
                    s.Growth=Mathf.Min(1,s.Growth+dt*rate*(1+GameRules.Current.Cultivation.FieldMasteryBonus*Progression.Mastery(w,Discipline.Field))/GrowTime(s.Crop));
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
                        Combat.Damage(w,closest,GameRules.Current.Cultivation.BeaconDamage);
                        s.Cooldown=GameRules.Current.Cultivation.BeaconCooldown;
                    }
                }
            }
        }

        // Split long host frames so a hitch cannot skip a windup, a train arrival or daybreak.
        public static void Tick(WorldState w,float dt)
        {
            if(!Finite(dt)) return;
            while(dt>0)
            {
                float step=Mathf.Min(dt,GameRules.Current.World.MaxTimeStep);
                dt-=step;
                float previousTime=w.Time;
                Clock(w,step);
                BusTrip.Tick(w,step);
                BenchSeats.BenchTick(w,step);
                RescueLines.AutoTick(w,step);
                SkyFishing.AirTick(w,step);
                RescueLines.LineTick(w,step);
                TractorActions.TractorTick(w,step);
                Fieldwork.Tick(w,step);
                Trails.Tick(w,previousTime);
                Meadow.Tick(w,previousTime);
                CapyVisits.Tick(w,step);
                Hauling.Tick(w,step);
                Milling.Tick(w,step);
                NurseryCycle.Tick(w,step);
                FishBreeding.HatcheryTick(w,step);
                Market.Tick(w,step);
                TrainIncursions.TrainTick(w,step);
                Freight.Tick(w,step);
                TrainRiders.TrackRiders(w,step);
                foreach(var p in w.Workers)
                {
                    CrewEmotes.Tick(p,step);
                    p.HurtCd=Mathf.Max(0,p.HurtCd-step);
                    p.AttackCd=Mathf.Max(0,p.AttackCd-step);
                    if(p.Hp>0) continue;
                    p.Speaking=false;
                    FarmObject.Release(w,p);RescueLines.CutLines(w,p);
                    p.Respawn=Mathf.Max(0,p.Respawn-step);
                    if(p.Respawn>0) continue;
                    p.Hp=GameRules.Current.Workers.Health;
                    p.Pos=Spawn;
                    p.HurtCd=GameRules.Current.World.RespawnProtection;
                    p.Water=WorldQuery.WaterCapacity;
                }
                FarmObject.Tick(w,step);
                Grow(w,step);
                foreach(var enemy in w.Beasts) Combat.Behave(w,enemy,step);
            }
        }

        static void Clock(WorldState w,float dt)
        {
            w.Time+=dt;
            if(w.Time>=WorldQuery.DayLength)
            {
                w.Time-=WorldQuery.DayLength;
                w.Day++;
                w.Wave=0;
                foreach(var p in w.Workers) if(p.Hp>0) p.Hp=Mathf.Min(GameRules.Current.Workers.Health,p.Hp+GameRules.Current.World.DawnHealing);
                if(!TrainIncursions.TrainBusy(w)) Announce(w,Loc.Format("World.Dawn", GameRules.Current.World.DawnHealing));
            }
            w.Phase=w.Time<WorldQuery.NightAt?(w.Time<WorldQuery.SunsetAt?Phase.Day:Phase.Sunset):Phase.Night;
            if(w.Wave==0 && w.Time>=WorldQuery.SunsetAt)
            {
                if(!TrainIncursions.TrainBusy(w)) Announce(w,Loc.Get("World.Forecast"));
                w.Wave=1;
            }
            if(w.Wave==1 && w.Time>=WorldQuery.NightAt)
            {
                w.Wave=2;
                if(!TrainIncursions.TrainBusy(w)) Announce(w,Loc.Get("World.NightFishing"));
            }
        }
    }
}
