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
#if UNITY_EDITOR
            Debug.Log("Vysota farm simulation passed (11 groups)");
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
            Farm.Tick(w,21);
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
                Farm.Tick(w,47);
                foreach(var s in w.Sites.ToArray())
                    if(s.Kind==SiteKind.Plot) Act(w,p,Verb.Use,target:s.Id);
                Check(Farm.Ready(w),"contract ready");
                p.Pos=Farm.Depot;
                Act(w,p,Verb.Use,target:depot.Id);
                Check(w.Orders==day+1 && w.Dispatch>0 && !Farm.Ready(w),"delivery");
                Farm.Tick(w,6.2f);
                var boss=w.Beasts.Find(b=>Farm.Boss(b.Kind));
                Check(boss!=null&&boss.Kind==(day==0?BeastKind.Bell:BeastKind.Reaper),"boss sequence");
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
                Farm.Tick(w,w.Dispatch+1f);
            }
            Check(Farm.Order(w).Length>0 && w.Money>0&&w.Orders==w.Bosses,"continued play");
            p.Hp=15;
            w.Harvest[0]=2;
            Act(w,p,Verb.Craft,Tool.Bread);
            Check(p.Hp==60 && w.Harvest[0]==0,"bread");
            for(int trip=3;trip<=8;trip++)
            {
                p.Pos=Farm.Depot;
                for(int i=0;i<3;i++) w.Harvest[i]=Farm.Required(w,(Tool)i);
                Act(w,p,Verb.Use,target:depot.Id);
                Check(!Farm.Goal(w).Contains("гостя"),"unexpected guest");
                Farm.Tick(w,Farm.TrainDuration+.3f);
                Check(w.Orders==trip && w.BossOrder==2 && w.Bosses==2 &&
                    !w.Beasts.Exists(b=>Farm.Boss(b.Kind)),"non-repeating bosses");
            }
            w.BossOrder=8;
            w.Bosses=7;
            w.Beasts.Add(new Beast { Id=++w.NextId, Kind=BeastKind.Reaper, Hp=350, MaxHp=350 });
            int cash=w.Money;
            Farm.Tick(w,.1f);
            Check(w.Beasts.Count==0 && w.Bosses==7 && w.Money==cash,"retire legacy repeat without new loot");
        }

        static void CheckNight()
        {
            var w=Farm.Create(0);
            var p=Farm.Join(w,1,"А");
            Farm.Tick(w,Farm.SunsetAt+.1f);
            Check(w.Phase==Phase.Sunset && !Farm.RaidNight(w),"first sunset");
            Farm.Tick(w,Farm.NightAt-Farm.SunsetAt);
            Check(w.Phase==Phase.Night && w.Beasts.Count==0 && Farm.InSky(w,1),"first quiet night");
            Farm.Tick(w,Farm.DayLength);
            Check(w.Day==2 && w.Beasts.Count==0 && !Farm.RaidNight(w),"second quiet night");
            Farm.Tick(w,Farm.DayLength-Farm.NightAt+Farm.SunsetAt);
            Check(w.Day==3 && Farm.RaidNight(w) && w.Notice.Contains("налёт") && w.Beasts.Count==0,"raid warning");
            Farm.Tick(w,Farm.NightAt-Farm.SunsetAt);
            Check(w.Phase==Phase.Night && w.Beasts.Count==2,"one raid on night three");
            p.Hp=1;
            for(int i=0;i<300&&p.Hp>0;i++) Farm.Tick(w,.05f);
            Check(p.Hp==0 && p.Respawn>0,"down");
            Farm.Tick(w,5.2f);
            Check(p.Hp==100 && p.HurtCd>0,"respawn");
            int highest=w.NextId;
            w.Beasts.Clear();
            Farm.Tick(w,39f);
            Check(w.Beasts.Count==0 && w.NextId==highest,"no second wave");
            Farm.Tick(w,Farm.DayLength-w.Time+.2f);
            Check(w.Day==4 && w.Phase==Phase.Day && w.Beasts.Count==0,"dawn");
            Farm.Tick(w,2*Farm.DayLength+Farm.NightAt);
            Check(w.Day==6 && w.Beasts.Count==2,"three-night interval");
        }

        static void CheckBossAttacks()
        {
            foreach(var k in new[]{ BeastKind.Bell,BeastKind.Reaper })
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

        static void CheckRoutes()
        {
            foreach(var kind in new[]{BeastKind.Mite,BeastKind.Wisp,BeastKind.Bell,BeastKind.Reaper})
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
