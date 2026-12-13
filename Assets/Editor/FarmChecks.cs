using System;
using UnityEngine;

namespace Vysota
{
    // Does not require a live scene. Invoke in the editor or with -executeMethod Vysota.FarmChecks.Run.
    public static class FarmChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check farm simulation")]
#endif
        public static void Run()
        {
            CheckSeed();
            CheckHarvest();
            CheckMachines();
            CheckContracts();
            CheckNight();
            CheckBossAttacks();
            CheckPack();
            CheckOverflow();
            CheckFlight();
            CheckFishing();
            CheckRoutes();
            CheckTimetable();
            CheckIncursion();
            CheckLeviathan();
            CheckTaming();
#if UNITY_EDITOR
            Debug.Log("Vysota farm simulation passed (15 groups)");
#endif
        }

        static void Check(bool ok,string reason)
        {
            if(!ok) throw new InvalidOperationException("Farm: "+reason);
        }

        static void CheckSeed()
        {
            for(int i=0;i<100;i++)
            {
                var a=Farm.Create(i);
                var b=Farm.Create(i);
                Check(a.Sites.Count==b.Sites.Count,"generation count");
                for(int j=0;j<a.Sites.Count;j++)
                {
                    var s=a.Sites[j];
                    Check(s.Pos==b.Sites[j].Pos && s.Kind==b.Sites[j].Kind,"seed reproducibility");
                    Check(s.Id==j+1,"ids");
                    for(int k=0;k<j;k++) Check((s.Pos-a.Sites[k].Pos).sqrMagnitude>=2,"sites overlap");
                }
                Check(!Farm.CanPlace(a,Farm.Well)&&!Farm.CanPlace(a,new Vector3(8,0,3)),"overlap");
                Check(!Farm.CanPlace(a,new Vector3(-13,0,2)),"field edge");
                Check(!Farm.CanPlace(a,Farm.AirPad),"parking spot occupied");
                Check(Farm.CanPlace(a,new Vector3(4.49f,0,-4)),"free site");
            }
        }

        static string Act(WorldState w,Worker p,Verb action,Tool t=Tool.Rye,int target=0,Vector3 pos=default)
        {
            var cmd=new FarmCommand {Action=action,Tool=t,Target=target,Point=pos};
            Check(Farm.Preview(w,p.Id,cmd),action+" "+t+" "+Farm.Hint(w,p.Id,cmd));
            return Farm.Apply(w,p.Id,cmd);
        }

        static void CheckHarvest()
        {
            var w=Farm.Create(7);
            var a=Farm.Join(w,1,"А");
            var b=Farm.Join(w,2,"Б");
            Check(a==Farm.Join(w,1,"А"),"duplicate connection");
            var bed=w.Sites.Find(s=>s.Kind==SiteKind.Plot);
            var cmd=new FarmCommand {Target=bed.Id};
            Check(Farm.Hint(w,a.Id,cmd).Contains("Полить"),"first hint");
            Check(Farm.Preview(w,a.Id,cmd)&&a.Water==6&&!bed.Watered,"preview mutation");
            Farm.Apply(w,a.Id,cmd);
            Farm.Apply(w,b.Id,cmd);
            Check(bed.Watered&&a.Water==5&&b.Water==6,"water race");
            Farm.Tick(w,37.5f);
            Check(bed.Growth<1,"rye growing");
            Farm.Tick(w,1);
            Check(bed.Growth==1,"ripening");
            Farm.Apply(w,b.Id,cmd);
            Farm.Apply(w,a.Id,cmd);
            Check(w.Harvest[0]==2&&w.Seeds[0]==10&&Farm.FindSite(w,bed.Id)==null,"double harvest");
            a.Pos=Farm.Well;
            Act(w,a,Verb.Use,target:w.Sites.Find(s=>s.Kind==SiteKind.Well).Id);
            Check(a.Water==6,"fill");
            Farm.Leave(w,b.Id);
            Check(w.Workers.Count==1&&Farm.Player(w,b.Id)==null,"disconnect");
        }

        static void CheckMachines()
        {
            var w=Farm.Create(39);
            var p=Farm.Join(w,7,"А");
            Act(w,p,Verb.Use,Tool.Sprinkler,pos:new Vector3(0,0,-1.5f));
            var spr=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Check(spr!=null && w.Wood==0&&w.Iron==0,"sprinkler cost");
            Farm.Tick(w,2.1f);
            Check(w.Sites.TrueForAll(s=>s.Kind!=SiteKind.Plot || s.Watered),"irrigation");
            Act(w,p,Verb.Remove,target:spr.Id);
            Check(w.Wood==3&&w.Iron==1,"refund");
            var wood=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            var iron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap);
            p.Pos=wood.Pos;
            Act(w,p,Verb.Use,target:wood.Id);
            Farm.Apply(w,p.Id,new FarmCommand {Target=wood.Id});
            Check(w.Wood==6 && wood.Cooldown>0,"renewal cooldown");
            p.Pos=iron.Pos;
            Act(w,p,Verb.Use,target:iron.Id);
            p.Pos=Vector3.zero;
            Act(w,p,Verb.Use,Tool.Beacon,pos:new Vector3(0,0,-1.5f));
            w.Beasts.Add(new Beast { Id=++w.NextId, Hp=10, MaxHp=10, Pos=p.Pos });
            Farm.Tick(w,.2f);
            Check(w.Kills==1 && w.Iron==1,"beacon and loot");
            Farm.Tick(w,60f);
            Check(wood.Cooldown==0 && iron.Cooldown==0,"resource renewal");
            w.Money=2;
            w.Harvest[1]=1;
            Act(w,p,Verb.Craft,Tool.Fertilizer);
            var tile=new Vector3(0,0,1.5f);
            Act(w,p,Verb.Use,Tool.Moon,pos:tile);
            var bed=w.Sites.Find(s=>s.Pos==tile);
            Check(bed.Growth==.5f&&w.Fertilizer==3&&w.Seeds[2]==1,"fertilized sowing");
            Act(w,p,Verb.Remove,target:bed.Id);
            Check(w.Seeds[2]==2,"seed return");
        }

        static void CheckContracts()
        {
            var w=Farm.Create(983);
            var p=Farm.Join(w,22,"А");
            var depot=w.Sites.Find(s=>s.Kind==SiteKind.Depot);
            for(int day=0;day<2;day++)
            {
                if(day==1)
                {
                    p.Pos=Farm.Well;
                    Act(w,p,Verb.Use,target:w.Sites.Find(s=>s.Kind==SiteKind.Well).Id);
                    p.Pos=Vector3.zero;
                    Act(w,p,Verb.Use,Tool.Rye,pos:new Vector3(-1.5f,0,0));
                    Act(w,p,Verb.Use,Tool.Beet,pos:new Vector3(1.5f,0,0));
                    Act(w,p,Verb.Use,Tool.Beet,pos:new Vector3(3,0,0));
                    Act(w,p,Verb.Use,Tool.Moon,pos:new Vector3(0,0,0));
                }
                p.Pos=new Vector3(0,0,-1.5f);
                foreach(var s in w.Sites)
                    if(s.Kind==SiteKind.Plot&&!s.Watered) Act(w,p,Verb.Use,target:s.Id);
                Farm.Tick(w,79);
                foreach(var s in w.Sites.ToArray())
                    if(s.Kind==SiteKind.Plot) Act(w,p,Verb.Use,target:s.Id);
                Check(Farm.Ready(w),"contract ready");
                p.Pos=Farm.Depot;
                Act(w,p,Verb.Use,target:depot.Id);
                Check(w.Orders==day+1 && w.Dispatch>0 && !Farm.Ready(w),"delivery");
                Farm.Tick(w,39.9f);
                Check(w.Beasts.Count==0 && !Farm.Incoming(w) && Farm.Alert(w)=="","no early incursion");
                Farm.Tick(w,.2f);
                Check(Farm.Incoming(w) && Farm.Alert(w).Contains("заражён") && w.Beasts.Count==0,"warning window");
                Farm.Tick(w,8);
                var boss=w.Beasts.Find(b=>Farm.Boss(b.Kind));
                Check(boss!=null&&boss.Kind==(day==0?BeastKind.Bell:BeastKind.Reaper),"boss sequence");
                Check(w.BossOrder==w.Orders && w.Dispatch==0 && w.Beasts.Count==2 && w.Incursion>84,"escort on arrival");
                // A 6 m/s worker closes to melee, then runs clear of the actual warning shape.
                for(int n=0;n<1000 && boss.Hp>0 && p.Hp>0;n++)
                {
                    const float dt=.05f, step=6*dt;
                    var delta=boss.Pos-p.Pos;
                    if(boss.Intent==Intent.Windup)
                    {
                        if(boss.Kind==BeastKind.Bell)
                        {
                            if(delta.magnitude<boss.Radius+.2f) p.Pos-=delta.normalized*step;
                        }
                        else
                        {
                            var axis=(boss.Aim-boss.Pos).normalized;
                            var side=new Vector3(axis.z,0,-axis.x);
                            float offset=Vector3.Dot(side,p.Pos-boss.Pos);
                            if(Mathf.Abs(offset)<boss.Radius+.2f) p.Pos+=side*(offset<0?-step:step);
                        }
                    }
                    else if(delta.magnitude>2.4f) p.Pos=Vector3.MoveTowards(p.Pos,boss.Pos,step);
                    p.Pos=Vector3.ClampMagnitude(p.Pos,28f);
                    if(p.AttackCd<=0 && (p.Pos-boss.Pos).magnitude<Farm.AttackReach-.1f)
                    {
                        Act(w,p,Verb.Attack,target:boss.Id);
                        int hp=boss.Hp;
                        Farm.Apply(w,p.Id,new FarmCommand {Action=Verb.Attack, Target=boss.Id});
                        Check(boss.Hp==hp,"attack cooldown");
                    }
                    Farm.Tick(w,dt);
                }
                Check(w.Bosses==day+1 && boss.Hp==0 && p.Hp>0,"survive boss fight");
                if(day==0)
                {
                    Act(w,p,Verb.Craft,Tool.Sickle);
                    Check(Farm.Power(w)==27,"shared upgrade");
                }
                Farm.Tick(w,3.2f);
                Check(w.Beasts.Count==0 && w.Incursion==0,"escorts withdraw after leader defeat");
            }
            Check(Farm.Order(w).Length>0 && w.Money>0&&w.Orders==w.Bosses,"continued play");
            p.Hp=15;
            w.Harvest[0]=2;
            Act(w,p,Verb.Craft,Tool.Bread);
            Check(p.Hp==60 && w.Harvest[0]==0,"bread");
        }

        static void CheckNight()
        {
            var w=Farm.Create(0);
            var p=Farm.Join(w,1,"А");
            Farm.Tick(w,Farm.SunsetAt+.1f);
            Check(w.Phase==Phase.Sunset && Farm.Alert(w)=="","first sunset");
            Farm.Tick(w,Farm.NightAt-Farm.SunsetAt);
            Check(w.Phase==Phase.Night && w.Beasts.Count==0 && Farm.InSky(w,1),"first quiet night");
            var moon=w.Sites.Find(s=>s.Kind==SiteKind.Plot && s.Crop==Tool.Moon);
            moon.Watered=true;
            Farm.Tick(w,51.5f);
            Check(moon.Growth<1,"night crop not yet ready");
            Farm.Tick(w,1);
            Check(moon.Growth==1 && Farm.GrowTime(Tool.Moon)==78 && Farm.GrowTime(Tool.Beet)==55,"moon crop night bonus");
            int initialId=w.NextId;
            for(int day=2;day<=7;day++)
            {
                Farm.Tick(w,Farm.DayLength);
                Check(w.Day==day && w.Phase==Phase.Night && w.Beasts.Count==0 && w.NextId==initialId,"no scheduled night raids");
            }
            w.Orders=1;
            w.Dispatch=.1f;
            p.Pos=Farm.Depot;
            p.Hp=1;
            for(int i=0;i<300&&p.Hp>0;i++) Farm.Tick(w,.05f);
            Check(p.Hp==0 && p.Respawn>0,"down");
            Farm.Tick(w,5.2f);
            Check(p.Hp==100 && p.HurtCd>0,"respawn");
        }

        static void CheckBossAttacks()
        {
            foreach(var k in new[]{ BeastKind.Bell,BeastKind.Reaper,BeastKind.Leviathan })
            {
                var w=Farm.Create(571);
                var p=Farm.Join(w,1,"А");
                var b=new Beast { Id=++w.NextId, Kind=k, Pos=new Vector3(0,0,-2), Hp=100, MaxHp=100 };
                w.Beasts.Add(b);
                Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup&&b.Timer>0,"windup");
                var safe=Farm.Join(w,2,"Б");
                safe.Pos=Vector3.right*8;
                Farm.Tick(w,b.Timer+.1f);
                Check(p.Hp<100&&safe.Hp==100&&b.Intent==Intent.Recover,"dodge window");
                Check((b.Pos==b.Aim),"attack landing");
            }
        }

        static void CheckPack()
        {
            var w=Farm.Create(81);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            Check(Farm.PackCapacity(w)==32 && Farm.PackUsed(w)==4,"empty crew pack");
            var expand=new FarmCommand { Action=Verb.Craft,Tool=Tool.Pack };
            Check(!Farm.Preview(w,p.Id,expand),"insufficient upgrade cost");
            w.Wood=4;
            w.Iron=3;
            w.Harvest=new[]{5,3,1};
            w.SmallFish=2;
            w.BigFish=1;
            Check(Farm.PackSale(w)==16 && w.Money==0 && Farm.PackUsed(w)==19,"sale quote");
            Act(w,q,Verb.Sell);
            Check(Farm.Ready(w) && Farm.PackUsed(w)==13 && w.Money==16 && Farm.PackSale(w)==0,"protected reserves");
            Check(Farm.Preview(w,p.Id,expand) && w.PackLevel==0,"upgrade quote");
            Act(w,p,Verb.Craft,Tool.Pack);
            Check(w.Wood==1 && w.Iron==1 && w.Money==8 && Farm.PackCapacity(w)==48,"first upgrade");
            w.Wood=6;
            w.Iron=4;
            w.Money=18;
            Check(Farm.PackSale(w)==0,"keep second upgrade materials");
            Act(w,q,Verb.Craft,Tool.Pack);
            Check(w.Wood==0 && w.Iron==0 && w.Money==0 && Farm.PackCapacity(w)==72,"second upgrade");
            w.Wood=w.Iron=12;
            w.Money=50;
            Farm.Apply(w,p.Id,expand);
            Check(w.PackLevel==Farm.MaxPack && w.Money==50 && w.Wood==12 && w.Iron==12,"upgrade cap");
        }

        static void CheckOverflow()
        {
            var w=Farm.Create(2);
            w.Wood=40;
            w.Iron=11;
            w.Harvest=new[]{5,3,1};
            w.BigFish=1;
            var p=Farm.Join(w,1,"А");
            Farm.NormalizePack(w);
            Check(w.Money==29 && w.Wood==11 && Farm.PackUsed(w)==32 && Farm.Ready(w),"one-time legacy overflow payout");
            Farm.AddCatch(w,false);
            Farm.AddCatch(w,true);
            Check(w.Money==38 && w.SmallFish==0 && w.BigFish==1,"auto-sell catch");
            var log=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            p.Pos=log.Pos;
            Act(w,p,Verb.Use,target:log.Id);
            Check(w.Money==41 && w.Wood==11 && Farm.PackUsed(w)==32,"sell excess wood");
            // A full bag of fish must never block a harvest needed for the train.
            w.Wood=4; w.Iron=3;
            w.BigFish=25;
            w.Harvest=new int[3];
            p.Pos=Vector3.zero;
            foreach(var s in w.Sites.ToArray())
            {
                if(s.Kind!=SiteKind.Plot || s.Crop==Tool.Moon) continue;
                s.Growth=1;
                Act(w,p,Verb.Use,target:s.Id);
            }
            Check(w.BigFish==19 && w.Money==77 && Farm.PackUsed(w)==32 && Farm.Ready(w),"prioritise contract");
            // Stress each tier and the rolling contract quantities with old over-cap balances.
            for(int i=0;i<100;i++)
            {
                w.PackLevel=i%3;
                w.Orders=i;
                w.Wood=w.Iron=w.SmallFish=w.BigFish=100;
                w.Harvest=new[]{100,100,100};
                Farm.NormalizePack(w);
                Check(Farm.Ready(w) && Farm.PackUsed(w)==Farm.PackCapacity(w),"contract always fits");
            }
        }

        static void CheckFlight()
        {
            var w=Farm.Create(3);
            var p=Farm.Join(w,1,"А");
            p.Pos=Farm.AirPad;
            var b=new Beast { Id=++w.NextId, Pos=p.Pos, Kind=BeastKind.Bell, Hp=100, MaxHp=100 };
            w.Beasts.Add(b);
            Farm.Tick(w,.1f);
            Act(w,p,Verb.Flight);
            foreach(var action in new[]{Verb.Use,Verb.Attack,Verb.Remove,Verb.Craft,Verb.Sell})
                Check(!Farm.Preview(w,p.Id,new FarmCommand { Action=action }),"flight lock");
            Farm.Tick(w,4f);
            Check(p.Hp==100 && b.Intent!=Intent.Windup,"airborne immunity");
            var q=Farm.Join(w,2,"Б");
            q.Pos=new Vector3(-13,0,2);
            Farm.Tick(w,2.1f);
            Check((b.Pos-q.Pos).magnitude<8f,"route to grounded player");
            Act(w,p,Verb.Flight);
            Check(!p.Flying && p.Pos.y==0,"landing");
        }

        static void CheckFishing()
        {
            var w=Farm.Create(86);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            p.Pos=q.Pos=Farm.AirPad;
            Act(w,p,Verb.Flight);
            Act(w,q,Verb.Flight);
            p.Pos=q.Pos=Vector3.up*15f;
            var cast=new FarmCommand {Action=Verb.Cast,Target=4};
            Check(!Farm.Preview(w,p.Id,cast),"no daytime fishing");
            Farm.Tick(w,Farm.NightAt+.3f);
            p.Pos=q.Pos=Farm.FishAt(w,4);
            Act(w,p,Verb.Cast,target:4);
            Check(!Farm.Preview(w,q.Id,cast),"one line per fish");
            Farm.Tick(w,2.1f);
            Act(w,p,Verb.Reel,target:1);
            Farm.Tick(w,1.76f);
            Check(!Farm.InSky(w,4)&&w.SmallFish==1&&p.Landed==1&&p.Hook==0,"small catch");
            p.Pos=Farm.FishAt(w,1);
            Act(w,p,Verb.Cast,target:1);
            Farm.Tick(w,1.5f);
            for(int i=0;i<6&&p.Hook!=0;i++)
            {
                Act(w,p,Verb.Reel,target:1);
                Farm.Tick(w,1);
                if(p.Hook==0) break;
                Act(w,p,Verb.Reel,target:0);
                Farm.Tick(w,.65f);
            }
            Check(w.BigFish==1 && p.Landed==2 && p.Hook==0,"large catch");
            Farm.Tick(w,Farm.DayLength-w.Time+.3f);
            Check(w.Caught==0 && !Farm.InSky(w,1),"school reset at dawn");
        }

        static void CheckTaming()
        {
            var w=Farm.Create(80);
            var keeper=Farm.Join(w,1,"А");
            var rider=Farm.Join(w,2,"Б");
            Farm.Tick(w,Farm.NightAt+.5f);
            foreach(int target in new[]{1,2})
            {
                var kind=target==1?MountKind.Spark:MountKind.Whale;
                var tame=new FarmCommand { Action=Verb.Tame, Target=target };
                var mount=new FarmCommand { Action=Verb.Mount, Target=target };
                Check(!Farm.Preview(w,keeper.Id,tame) && !Farm.Preview(w,rider.Id,mount),"need catch before taming");
                Farm.AddCatch(w,target==2);
                Farm.AddCatch(w,target==2);
                int used=Farm.PackUsed(w);
                Check(Farm.Preview(w,keeper.Id,tame) && !Farm.Tamed(w,kind) && Farm.PackUsed(w)==used,"tame preview only");
                Act(w,keeper,Verb.Tame,target:target);
                Check(Farm.Tamed(w,kind) && Farm.Favourite(w,keeper)==kind && !keeper.Flying,"new companion");
                Check(Farm.PackUsed(w)==used-1 && (target==1?w.SmallFish:w.BigFish)==1,"exactly one catch consumed");
                Check(!Farm.Preview(w,rider.Id,tame),"already tamed for crew");
                Farm.Apply(w,rider.Id,tame);
                Check(Farm.PackUsed(w)==used-1,"repeat tame does not waste fish");
                Act(w,rider,Verb.Mount,target:target);
                Check(Farm.Riding(rider) && rider.Ride==kind && Farm.Rising(rider) && !keeper.Flying,"shared mount");
                // In reach of an available fish after the ascent, so the mount itself
                // is the only reason the cast must be refused.
                rider.Pos=Farm.FishAt(w,1);
                var cast=new FarmCommand { Action=Verb.Cast, Target=1 };
                Check(Farm.InSky(w,1) && !Farm.Rising(rider) && !Farm.Preview(w,rider.Id,cast),"no rod on mount");
                Farm.Apply(w,rider.Id,cast);
                Check(rider.Hook==0 && !Farm.Preview(w,rider.Id,mount),"no fishing or remount in flight");
                Act(w,rider,Verb.Flight);
                Check(!rider.Flying && !Farm.Riding(rider) && rider.Pos.y==0 && Farm.Tamed(w,kind),"land via flight");
            }
            Check(Farm.Tamed(w,MountKind.Spark) && Farm.Tamed(w,MountKind.Whale),"both species retained");
            Check(!Farm.Preview(w,rider.Id,new FarmCommand {Action=Verb.Mount,Target=3}),"invalid composite companion");
            rider.Pos=Farm.AirPad;
            Act(w,rider,Verb.Flight);
            rider.Pos=Farm.FishAt(w,1);
            Act(w,rider,Verb.Cast,target:1);
            Check(rider.Ride==MountKind.Car && rider.Hook==1,"rod available in car");
            Act(w,rider,Verb.Flight);
            Check(!rider.Flying && rider.Hook==0,"landing releases line");
        }

        static void CheckTimetable()
        {
            bool shortWait=false,longWait=false;
            for(int seed=-50;seed<50;seed++)
            {
                var w=Farm.Create(seed);
                Check(Farm.NextLeviathan(w)==3 && Farm.Infected(w,1) && Farm.Infected(w,2) && Farm.Infected(w,3),"first three trains");
                w.Orders=3;
                shortWait|=Farm.NextLeviathan(w)==6;
                longWait|=Farm.NextLeviathan(w)==7;
                for(int n=0;n<128;n++)
                {
                    int next=Farm.NextLeviathan(w);
                    Check(next>=w.Orders+3 && next<=w.Orders+5 && Farm.Infected(w,next),"seeded gap");
                    w.Orders=next;
                    w.Dispatch=Farm.TrainDuration;
                    Check(Farm.NextLeviathan(w)==next,"in-flight order counted");
                    w.Dispatch=0;
                }
                w.BossOrder=w.Orders=424242;
                int legacy=Farm.NextLeviathan(w);
                Check(legacy>424242 && legacy<=424247,"late save");
            }
            Check(shortWait && longWait,"varying schedules");
        }

        static void CheckIncursion()
        {
            var w=Farm.Create(7);
            var p=Farm.Join(w,1,"А");
            p.Pos=Farm.Depot;
            w.Orders=3;w.BossOrder=2;
            w.Dispatch=8.1f;
            w.Time=Farm.DayLength-10;
            Farm.Tick(w,.2f);
            Check(Farm.Incoming(w) && Farm.Alert(w).Contains("Левиафан"),"infected train");
            Farm.Tick(w,7.8f);
            Check(w.Beasts.Count==0 && w.Incursion==0,"arrival not early");
            Farm.Tick(w,.2f);
            Check(w.BossOrder==3 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.z>15),"landing near platform");
            int last=w.NextId;
            for(int i=0;i<3;i++) w.Harvest[i]=Farm.Required(w,(Tool)i);
            Check(!Farm.CanDispatch(w) && !Farm.Preview(w,p.Id,new FarmCommand { Target=2 }),"depot closed");
            p.Flying=true;
            Farm.Tick(w,4.5f);
            Check(w.Day==2 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.y==0),"dawn preserves incursion");
            Farm.Tick(w,33.5f);
            Check(Farm.Alert(w).Contains("уходят"),"escort withdrawal signal");
            Farm.Tick(w,2.5f);
            Check(w.Beasts.Count==1 && w.Beasts[0].Kind==BeastKind.Leviathan,"short escort timeout");
            Farm.Tick(w,43f);
            Check(Farm.Alert(w).Contains("отступает"),"withdrawal signal");
            Farm.Tick(w,2f);
            Check(w.Incursion==0 && w.Beasts.Count==0 && w.Bosses==0 && w.Kills==0 && w.Money==0,"timeout without reward");
            p.Flying=false;
            Check(Farm.CanDispatch(w),"open after escape");
            Act(w,p,Verb.Use,target:2);
            Farm.Tick(w,40.2f);
            Check(!Farm.Incoming(w) && Farm.Alert(w).Contains("Чистый"),"peaceful approach");
            Farm.Tick(w,8);
            Check(w.BossOrder==4 && w.Incursion==0 && w.NextId==last && Farm.Alert(w)=="","clean arrival");
        }

        static void CheckLeviathan()
        {
            var w=Farm.Create(36);
            var p=Farm.Join(w,1,"А");
            w.Orders=3;
            w.BossOrder=2;
            w.Dispatch=.1f;
            p.Pos=new Vector3(-8,0,4);
            Farm.Tick(w,1.7f);
            var b=w.Beasts.Find(x=>Farm.Boss(x.Kind));
            Check(b.Kind==BeastKind.Leviathan && b.MaxHp==470 && b.Intent==Intent.Windup && b.Radius==2.2f,"leviathan rush");
            var endpoint=b.Aim;
            p.Pos=endpoint+Vector3.left*4;
            Farm.Tick(w,b.Timer+.15f);
            Check(p.Hp==100 && b.Pos==endpoint && b.Intent==Intent.Recover,"dodge rush");
            p.Pos=b.Pos+Vector3.left*5;
            var hit=new FarmCommand {Action=Verb.Attack,Target=b.Id};
            Check(Farm.Preview(w,p.Id,hit) && !Farm.Preview(w,p.Id,new FarmCommand { Action=Verb.Attack }),"explicit leg target only");
            p.Pos=b.Pos+Vector3.left*8;
            hit.Point=b.Pos+Vector3.left*6+Vector3.up;
            Check(Farm.Preview(w,p.Id,hit),"reach foot outside hull");
            hit.Point=b.Pos+Vector3.left*3+Vector3.up;
            Check(!Farm.Preview(w,p.Id,hit),"distant body still outside reach");
            p.Pos=b.Pos+Vector3.left*5;
            b.Hp=17;
            int money=w.Money,iron=w.Iron;
            Act(w,p,Verb.Attack,target:b.Id);
            Check(w.Bosses==1 && w.Money==money+30 && w.Iron==iron+6 && w.Fertilizer==8,"leviathan reward");
            Farm.Tick(w,3.2f);
            Check(w.Beasts.Count==0 && w.Incursion==0 && w.Kills==1,"recall escorts");
        }

        static void CheckRoutes()
        {
            foreach(var kind in new[]{BeastKind.Mite,BeastKind.Wisp,BeastKind.Bell,BeastKind.Reaper,BeastKind.Leviathan})
            foreach(var goal in new[]{new Vector3(12,0,-18),new Vector3(5.2f,0,-.8f),new Vector3(8.5f,0,7.4f)})
            {
                var w=Farm.Create(3);
                var p=Farm.Join(w,1,"А");
                p.Pos=goal;
                var b=new Beast { Id=++w.NextId, Kind=kind, Hp=100, MaxHp=100,
                    Pos=Farm.Boss(kind)?new Vector3(-7,0,11):new Vector3(14,0,-2) };
                w.Beasts.Add(b);
                for(int i=0;i<300 && b.Intent!=Intent.Windup;i++) Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup,"attack path past farmhouse");
            }
        }
    }
}
