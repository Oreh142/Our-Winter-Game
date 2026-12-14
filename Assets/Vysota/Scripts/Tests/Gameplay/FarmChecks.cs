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
            CheckBenches();
            CheckCars();
            CheckHandover();
            CheckParking();
#if UNITY_EDITOR
            Debug.Log("Vysota farm simulation passed (19 groups)");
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
                Check(!Farm.CanPlace(a,WorldQuery.Well)&&!Farm.CanPlace(a,new Vector3(8,0,3)),"overlap");
                Check(!Farm.CanPlace(a,new Vector3(-13,0,2)),"field edge");
                Check(!Farm.CanPlace(a,SkyFishing.AirPad),"parking spot occupied");
                Check(!Farm.CanPlace(a,TractorActions.TractorHome),"tractor reserve");
                Check(Farm.CanPlace(a,new Vector3(4.49f,0,-8)),"free site");
            }
        }

        static string Act(WorldState w,Worker p,Verb action,Tool t=Tool.Rye,int target=0,Vector3 pos=default)
        {
            if(action==Verb.Attack)p.HoldItem(ItemId.Sickle);
            if(action==Verb.Use)
            {
                var site=WorldQuery.FindSite(w,target);
                if(site==null)p.HoldItem(t<=Tool.Moon?PackInventory.Seed((int)t):Production.Machine(t));
                else if(site.Kind==SiteKind.Stump)p.HoldItem(ItemId.Axe);
                else if(site.Kind==SiteKind.Plot&&site.Growth>=1)p.HoldItem(ItemId.Sickle);
                else if(site.Kind is SiteKind.Plot or SiteKind.Sprinkler or SiteKind.Well)p.HoldItem(ItemId.WateringCan);
            }
            var cmd=new FarmCommand {Action=action,Tool=t,Target=target,Point=pos};
            Check(FarmCommands.Preview(w,p.Id,cmd),action+" "+t+" "+FarmCommands.Hint(w,p.Id,cmd));
            return FarmCommands.Apply(w,p.Id,cmd);
        }

        static void FillCan(WorldState w,Worker p){
            Act(w,p,Verb.Use,target:w.Sites.Find(s=>s.Kind==SiteKind.Well).Id);
            Check(p.WellId>0,"engaged winch");
            for(int i=0;i<8;i++)Act(w,p,Verb.Winch,target:90);
            Check(p.FullBucket,"submerged");
            for(int i=0;i<8;i++)Act(w,p,Verb.Winch,target:-90);
            Check(p.WellId==0&&p.Water==6,"can refilled");
        }

        static void CheckHarvest()
        {
            var w=Farm.Create(7);
            var a=Farm.Join(w,1,"А");
            var b=Farm.Join(w,2,"Б");
            Check(a==Farm.Join(w,1,"А"),"duplicate connection");
            var bed=w.Sites.Find(s=>s.Kind==SiteKind.Plot);
            a.HoldItem(ItemId.WateringCan);b.HoldItem(ItemId.WateringCan);
            var cmd=new FarmCommand {Target=bed.Id};
            Check(FarmCommands.Hint(w,a.Id,cmd).Contains("Полить"),"first hint");
            Check(FarmCommands.Preview(w,a.Id,cmd)&&a.Water==6&&!bed.Watered,"preview mutation");
            FarmCommands.Apply(w,a.Id,cmd);
            FarmCommands.Apply(w,b.Id,cmd);
            Check(bed.Watered&&a.Water==5&&b.Water==6,"water race");
            Farm.Tick(w,37.5f);
            Check(bed.Growth<1,"rye growing");
            Farm.Tick(w,1);
            Check(bed.Growth==1,"ripening");
            a.HoldItem(ItemId.Sickle);b.HoldItem(ItemId.Sickle);
            FarmCommands.Apply(w,b.Id,cmd);
            FarmCommands.Apply(w,a.Id,cmd);
            Check(b.Pack[ItemId.Rye]==2&&b.Pack[ItemId.RyeSeed]==10&&a.Pack[ItemId.Rye]==0&&WorldQuery.FindSite(w,bed.Id)==null,"double harvest");
            a.Pos=WorldQuery.Well;
            FillCan(w,a);
            Check(a.Water==6,"fill");
            Farm.Leave(w,b.Id);
            Check(w.Workers.Count==1&&WorldQuery.Player(w,b.Id)==null,"disconnect");
        }

        static void CheckMachines()
        {
            var w=Farm.Create(39);
            var p=Farm.Join(w,7,"А");
            void Fabricate(params byte[] steps){
                Vector3 old=p.Pos;
                foreach(byte step in steps){
                    int id=w.Workshop.Home[Production.RecipeTable(step)-1];
                    p.Pos=WorldQuery.FindSite(w,id).Pos+Vector3.back;
                    var cmd=new FarmCommand{Action=Verb.Produce,Target=id,Count=step};
                    Check(FarmCommands.Preview(w,p.Id,cmd),"manufacture "+step);
                    FarmCommands.Apply(w,p.Id,cmd);
                }
                p.Pos=old;
            }
            Fabricate(1,1,1,2,3,4,5);
            Act(w,p,Verb.Use,Tool.Sprinkler,pos:new Vector3(0,0,-1.5f));
            var spr=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Check(spr!=null && p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0,"sprinkler cost");
            Farm.Tick(w,2.1f);
            Check(!w.Sites[2].Watered&&spr.Tank==0,"tank starts empty");
            Act(w,p,Verb.Use,target:spr.Id);
            Farm.Tick(w,2.1f);
            Check(w.Sites.TrueForAll(s=>s.Kind!=SiteKind.Plot || s.Watered),"irrigation");
            Act(w,p,Verb.Remove,target:spr.Id);
            Check(p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0&&p.Pack[ItemId.Sprinkler]==1,"return built item");
            var wood=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            var iron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap);
            p.Pos=wood.Pos;
            Act(w,p,Verb.Use,target:wood.Id);
            FarmCommands.Apply(w,p.Id,new FarmCommand {Target=wood.Id});
            Check(p.Pack[ItemId.Wood]==3 && wood.Cooldown>0,"renewal cooldown");
            p.Pos=iron.Pos;
            Act(w,p,Verb.Use,target:iron.Id);
            var moreWood=w.Sites.Find(s=>s.Kind==SiteKind.Stump&&s!=wood);
            var moreIron=w.Sites.Find(s=>s.Kind==SiteKind.Scrap&&s!=iron);
            p.Pos=moreWood.Pos;Act(w,p,Verb.Use,target:moreWood.Id);
            p.Pos=moreIron.Pos;Act(w,p,Verb.Use,target:moreIron.Id);
            Fabricate(1,1,1,1,2,3,3,3,4,4,6);
            int ironBefore=p.Pack[ItemId.Iron];
            p.Pos=Vector3.zero;
            Act(w,p,Verb.Use,Tool.Beacon,pos:new Vector3(0,0,-1.5f));
            w.Beasts.Add(new Beast { Id=++w.NextId, Hp=10, MaxHp=10, Pos=p.Pos });
            Farm.Tick(w,.2f);
            Check(w.Kills==1 && p.Pack[ItemId.Iron]==ironBefore+1,"beacon and loot");
            Farm.Tick(w,60f);
            Check(wood.Cooldown>0&&iron.Cooldown>0,"longer resource rotation");
            Farm.Tick(w,116f);
            Check(wood.Cooldown==0 && iron.Cooldown==0,"resource renewal");
            w.Money=2;
            p.Pack.SetStock(ItemId.Beet,1);
            Act(w,p,Verb.Craft,Tool.Fertilizer);
            var tile=new Vector3(0,0,1.5f);
            Act(w,p,Verb.Use,Tool.Moon,pos:tile);
            var bed=w.Sites.Find(s=>s.Pos==tile);
            Check(bed.Growth==0&&p.Pack[ItemId.Fertilizer]==4,"fertilizer remains in storage");
            p.HoldItem(ItemId.Fertilizer);
            FarmCommands.Apply(w,p.Id,new FarmCommand{Target=bed.Id});
            FarmCommands.Apply(w,p.Id,new FarmCommand{Target=bed.Id});
            Check(bed.Growth==.5f&&p.Pack[ItemId.Fertilizer]==3&&p.Pack[ItemId.MoonSeed]==1,"fertilized sowing");
            Act(w,p,Verb.Remove,target:bed.Id);
            Check(p.Pack[ItemId.MoonSeed]==2,"seed return");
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
                    p.Pos=WorldQuery.Well;
                    FillCan(w,p);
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
                Check(FarmCommands.Ready(w,p.Pack),"contract ready");
                p.Pos=WorldQuery.Depot;
                Act(w,p,Verb.Use,target:depot.Id);
                Check(w.Orders==day+1 && w.Dispatch>0 && !FarmCommands.Ready(w,p.Pack),"delivery");
                Farm.Tick(w,39.9f);
                Check(w.Beasts.Count==0 && !TrainIncursions.Incoming(w) && TrainIncursions.Alert(w)=="","no early incursion");
                Farm.Tick(w,.2f);
                Check(TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains("заражён") && w.Beasts.Count==0,"warning window");
                Farm.Tick(w,8);
                var boss=w.Beasts.Find(b=>WorldQuery.Boss(b.Kind));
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
                    if(p.AttackCd<=0 && (p.Pos-boss.Pos).magnitude<WorldQuery.AttackReach-.1f)
                    {
                        Act(w,p,Verb.Attack,target:boss.Id);
                        int hp=boss.Hp;
                        FarmCommands.Apply(w,p.Id,new FarmCommand {Action=Verb.Attack, Target=boss.Id});
                        Check(boss.Hp==hp,"attack cooldown");
                    }
                    Farm.Tick(w,dt);
                }
                Check(w.Bosses==day+1 && boss.Hp==0 && p.Hp>0,"survive boss fight");
                if(day==0)
                {
                    Act(w,p,Verb.Craft,Tool.Sickle);
                    Check(Combat.Power(p.Pack)==27,"personal upgrade");
                }
                Farm.Tick(w,3.2f);
                Check(w.Beasts.Count==0 && w.Incursion==0,"escorts withdraw after leader defeat");
            }
            Check(FarmCommands.Order(w,p.Pack).Length>0 && w.Money>0&&w.Orders==w.Bosses,"continued play");
            p.Hp=15;
            p.Pack.SetStock(ItemId.Rye,2);
            Act(w,p,Verb.Craft,Tool.Bread);
            Check(p.Hp==60 && p.Pack[ItemId.Rye]==0,"bread");
        }

        static void CheckNight()
        {
            var w=Farm.Create(0);
            var p=Farm.Join(w,1,"А");
            Farm.Tick(w,WorldQuery.SunsetAt+.1f);
            Check(w.Phase==Phase.Sunset && TrainIncursions.Alert(w)=="","first sunset");
            Farm.Tick(w,WorldQuery.NightAt-WorldQuery.SunsetAt);
            Check(w.Phase==Phase.Night && w.Beasts.Count==0 && SkyFishing.InSky(w,1),"first quiet night");
            var moon=w.Sites.Find(s=>s.Kind==SiteKind.Plot && s.Crop==Tool.Moon);
            moon.Watered=true;
            Farm.Tick(w,51.5f);
            Check(moon.Growth<1,"night crop not yet ready");
            Farm.Tick(w,1);
            Check(moon.Growth==1 && Farm.GrowTime(Tool.Moon)==78 && Farm.GrowTime(Tool.Beet)==55,"moon crop night bonus");
            int initialId=w.NextId;
            for(int day=2;day<=7;day++)
            {
                Farm.Tick(w,WorldQuery.DayLength);
                Check(w.Day==day && w.Phase==Phase.Night && w.Beasts.Count==0 && w.NextId==initialId,"no scheduled night raids");
            }
            w.Orders=1;
            w.Dispatch=.1f;
            p.Pos=WorldQuery.Depot;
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
            Check(PackEconomy.PackCapacity(p.Pack)==32 && p.Pack.Load==4,"starter pack");
            var expand=new FarmCommand { Action=Verb.Craft,Tool=Tool.Pack };
            Check(!FarmCommands.Preview(w,p.Id,expand),"insufficient upgrade cost");
            p.Pack.SetStock(ItemId.Wood,4);
            p.Pack.SetStock(ItemId.Iron,3);
            p.Pack.SetCrops(5,3,1);
            p.Pack.SetStock(ItemId.Spark,2);
            p.Pack.SetStock(ItemId.Whale,1);
            Check(PackEconomy.PackSale(w,p.Pack)==16 && w.Money==0 && p.Pack.Load==19,"sale quote");
            Check(!FarmCommands.Preview(w,q.Id,new FarmCommand {Action=Verb.Sell}),"guest cannot sell host stock");
            Act(w,p,Verb.Sell);
            Check(FarmCommands.Ready(w,p.Pack) && p.Pack.Load==13 && w.Money==16 && PackEconomy.PackSale(w,p.Pack)==0,"protected reserves");
            Check(!FarmCommands.Preview(w,p.Id,expand),"first sale cannot pay for upgrade");
            w.Money=PackEconomy.FirstPackCost+8;
            Check(FarmCommands.Preview(w,p.Id,expand) && p.Pack.Tier==0,"upgrade quote");
            Act(w,p,Verb.Craft,Tool.Pack);
            Check(p.Pack[ItemId.Wood]==1 && p.Pack[ItemId.Iron]==1 && w.Money==8 && PackEconomy.PackCapacity(p.Pack)==48,"first upgrade");
            p.Pack.SetStock(ItemId.Wood,6);
            p.Pack.SetStock(ItemId.Iron,4);
            w.Money=PackEconomy.SecondPackCost;
            Check(PackEconomy.PackSale(w,p.Pack)==0,"keep second upgrade materials");
            Check(!FarmCommands.Preview(w,q.Id,expand),"guest cannot spend host materials");
            Act(w,p,Verb.Craft,Tool.Pack);
            Check(p.Pack[ItemId.Wood]==0 && p.Pack[ItemId.Iron]==0 && w.Money==0 && PackEconomy.PackCapacity(p.Pack)==72,"second upgrade");
            p.Pack.SetStock(ItemId.Wood,12);p.Pack.SetStock(ItemId.Iron,12);
            w.Money=50;
            FarmCommands.Apply(w,p.Id,expand);
            Check(p.Pack.Tier==PackEconomy.MaxPack && w.Money==50 && p.Pack[ItemId.Wood]==12 && p.Pack[ItemId.Iron]==12,"upgrade cap");
        }

        static void CheckOverflow()
        {
            var w=Farm.Create(2);
            var p=Farm.Join(w,1,"А");
            p.Pack.SetStock(ItemId.Wood,40);
            p.Pack.SetStock(ItemId.Iron,11);
            p.Pack.SetCrops(5,3,1);
            p.Pack.SetStock(ItemId.Whale,1);
            PackEconomy.NormalizePack(w,p.Pack);
            Check(w.Money==29 && p.Pack[ItemId.Wood]==11 && p.Pack.Load==32 && FarmCommands.Ready(w,p.Pack),"one-time legacy overflow payout");
            PackEconomy.AddCatch(w,p.Pack,false);
            PackEconomy.AddCatch(w,p.Pack,true);
            Check(w.Money==38 && p.Pack[ItemId.Spark]==0 && p.Pack[ItemId.Whale]==1,"auto-sell catch");
            var log=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            p.Pos=log.Pos;
            Act(w,p,Verb.Use,target:log.Id);
            Check(w.Money==41 && p.Pack[ItemId.Wood]==11 && p.Pack.Load==32,"sell excess wood");
            // A full bag of fish must never block a harvest needed for the train.
            p.Pack.SetStock(ItemId.Wood,4); p.Pack.SetStock(ItemId.Iron,3);
            p.Pack.SetStock(ItemId.Whale,25);
            p.Pack.SetCrops(0,0,0);
            p.Pos=Vector3.zero;
            foreach(var s in w.Sites.ToArray())
            {
                if(s.Kind!=SiteKind.Plot || s.Crop==Tool.Moon) continue;
                s.Growth=1;
                Act(w,p,Verb.Use,target:s.Id);
            }
            Check(p.Pack[ItemId.Whale]==19 && w.Money==77 && p.Pack.Load==32 && FarmCommands.Ready(w,p.Pack),"prioritise contract");
            // Stress each tier and the rolling contract quantities with old over-cap balances.
            for(int i=0;i<100;i++)
            {
                p.Pack.Tier=i%3;
                w.Orders=i;
                ItemStack[] delivery = {
                    new(ItemId.Wood,100),new(ItemId.Iron,100),new(ItemId.Spark,100),new(ItemId.Whale,100),
                    new(ItemId.Rye,100),new(ItemId.Beet,100),new(ItemId.Moon,100)
                };
                Check(PackEconomy.Receive(w,p.Pack,delivery,true,out _),"large delivery");
                Check(FarmCommands.Ready(w,p.Pack) && p.Pack.Load==PackEconomy.PackCapacity(p.Pack),"contract always fits");
            }
        }

        static void CheckFlight()
        {
            var w=Farm.Create(3);
            var p=Farm.Join(w,1,"А");
            p.Pos=SkyFishing.AirPad;
            var b=new Beast { Id=++w.NextId, Pos=p.Pos, Kind=BeastKind.Bell, Hp=100, MaxHp=100 };
            w.Beasts.Add(b);
            Farm.Tick(w,.1f);
            Act(w,p,Verb.Flight);
            foreach(var action in new[]{Verb.Use,Verb.Attack,Verb.Remove,Verb.Craft,Verb.Sell})
                Check(!FarmCommands.Preview(w,p.Id,new FarmCommand { Action=action }),"flight lock");
            Farm.Tick(w,4f);
            Check(p.Hp==100 && b.Intent!=Intent.Windup,"airborne immunity");
            var q=Farm.Join(w,2,"Б");
            q.Pos=new Vector3(-13,0,2);
            Farm.Tick(w,2.1f);
            Check((b.Pos-q.Pos).magnitude<8f,"route to grounded player");
            Act(w,p,Verb.Flight);
            Check(!p.Flying && p.Pos.y==0,"landing");
        }

        static void Refuse(WorldState w,Worker p,Verb action,int target=0,Vector3 point=default)
        {
            var cmd=new FarmCommand{ Action=action, Target=target, Point=point };
            Check(!FarmCommands.Preview(w,p.Id,cmd),"unexpected permission "+action);
            Check(!string.IsNullOrEmpty(FarmCommands.Apply(w,p.Id,cmd)),"missing refusal "+action);
        }

        static void CheckBenches()
        {
            var w=Farm.Create(12);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            Refuse(w,p,Verb.Sit,0);
            Refuse(w,p,Verb.Sit,5);
            Refuse(w,p,Verb.Sit,1);
            Act(w,p,Verb.Skin,target:1);
            Refuse(w,p,Verb.Skin,2);
            Check(p.Fan&&!q.Fan,"distinct skin");
            for(int i=1;i<=2;i++)
            {
                p.Pos=q.Pos=CrewActions.Bench(i);
                Act(w,p,Verb.Sit,target:i*2-1);
                Refuse(w,q,Verb.Sit,i*2-1);
                Act(w,q,Verb.Sit,target:i*2);
                Check(p.Pos.x<q.Pos.x && p.Pos.y==0 && p.Yaw==(i==1?0:180),"two bench seats");
                Refuse(w,p,Verb.Attack);
                Refuse(w,p,Verb.Flight);
                Act(w,p,Verb.Sit);
                Check(p.Seat==0 && (p.Pos-CrewActions.Bench(i)).magnitude>1,"stand clear");
                Act(w,q,Verb.Sit);
            }
            Act(w,p,Verb.Skin);
            Check(!p.Fan,"restore skin");
            Act(w,p,Verb.Sit,target:3);
            p.Hp=1;
            var at=p.Pos;
            w.Beasts.Add(new Beast { Id=++w.NextId, Kind=BeastKind.Mite, Hp=24, MaxHp=24,
                Pos=at,Aim=at,Timer=.02f,Radius=.5f,Intent=Intent.Windup });
            Farm.Tick(w,.1f);
            Check(p.Hp==0 && p.Seat==0 && p.Pos!=at,"death releases bench");
            Act(w,q,Verb.Sit,target:3);
            Farm.Tick(w,5.25f);
            Check(p.Hp>0 && p.Seat==0 && p.Pos==new Vector3(0,0,-4),"unseated respawn");
        }

        static void CheckCars()
        {
            var w=Farm.Create(5);
            var p=Farm.Join(w,1,"А");
            Check(w.Cars.Count==1 && w.Cars[0].Pos==SkyFishing.AirPad,"initial car");
            w.Money=CrewActions.CarPrice+48;
            Refuse(w,p,Verb.BuyCar);
            var q=Farm.Join(w,2,"Б");
            w.Money=CrewActions.CarPrice-1;
            Refuse(w,p,Verb.BuyCar);
            w.Money=CrewActions.CarPrice+48;
            Act(w,p,Verb.BuyCar);
            Refuse(w,p,Verb.BuyCar);
            Check(w.Cars.Count==2 && w.Money==48 && w.Cars[1].Pos==CrewActions.Parking(2),"shared purchase");
            var r=Farm.Join(w,3,"В");
            Refuse(w,q,Verb.Passenger,2);
            p.Pos=q.Pos=r.Pos=CrewActions.Parking(2);
            Refuse(w,p,Verb.Flight,3);
            Refuse(w,r,Verb.Recall,0);
            q.Yaw=-63; q.Pitch=53;
            Act(w,q,Verb.Passenger,target:2);
            Refuse(w,r,Verb.Recall,2);
            Refuse(w,r,Verb.Passenger,2);
            Check(CrewActions.Passenger(w,2)==q && CrewActions.Driver(w,2)==null && q.Pos.y==0,"passenger boards first");
            Act(w,p,Verb.Flight,target:2);
            Refuse(w,r,Verb.Flight,2);
            Check(CrewActions.Driver(w,2)==p && p.Pos.y==0,"no auto launch");
            p.Pos=Vector3.up*20; p.Yaw=43;
            Farm.Tick(w,.1f);
            Check(q.Pos==p.Pos && q.Yaw==-63 && q.Pitch==53,"independent passenger view");
            Refuse(w,p,Verb.Flight);
            Refuse(w,q,Verb.Flight);
            foreach(var invalid in new[]{new Vector3(0,.09f,0),new Vector3(0,-.09f,0),
                new Vector3(31,0,0),new Vector3(0,0,21),new Vector3(8,0,4)})
            {
                p.Pos=invalid;
                Check(!CrewActions.Grounded(p),"unsafe landing");
                Refuse(w,p,Verb.Flight);
            }
            p.Pos=new Vector3(-9,.05f,6);
            var ground=new Vector3(-9,0,6);
            Refuse(w,p,Verb.Flight,point:ground+Vector3.right*5);
            Act(w,p,Verb.Flight,pos:ground+Vector3.left*2);
            Farm.Tick(w,.1f);
            Check(!p.Flying && p.Pos==ground+Vector3.left*2 && w.Cars[1].Pos==ground && w.Cars[1].Yaw==43,"park on landing");
            Check(q.Passenger && q.Pos==ground && CrewActions.Driver(w,2)==null,"normal exit leaves passenger seated");
            Act(w,q,Verb.Flight,pos:ground+Vector3.right*2);
            Act(w,p,Verb.Recall,target:2);
            Check(w.Cars[1].Pos==CrewActions.Parking(2) && w.Cars[1].Yaw==0,"recall empty car");
            Farm.Leave(w,r.Id);Farm.Leave(w,q.Id);
            Check(w.Cars.Count==2 && w.Money==48,"retain after disconnect");
        }

        static void CheckHandover()
        {
            var w=Farm.Create(17);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            p.Pos=q.Pos=SkyFishing.AirPad;
            Act(w,p,Verb.Flight);
            Act(w,q,Verb.Passenger);
            p.Pos=new Vector3(-14,0,9);
            Farm.Tick(w,.1f);
            p.Pos=Vector3.up*17;
            p.Yaw=70; p.Pitch=-21;
            Farm.Leave(w,p.Id);
            Check(CrewActions.Driver(w,1)==q && !q.Passenger && q.Pos==p.Pos && q.Yaw==70 && q.Pitch==-21,"pilot transfer");
            Farm.Leave(w,q.Id);
            Check(w.Cars[0].Pos==new Vector3(-14,0,9) && CrewActions.Driver(w,1)==null,"return unattended craft");
            p=Farm.Join(w,3,"В");
            q=Farm.Join(w,4,"Г");
            p.Pos=w.Cars[0].Pos;
            Act(w,p,Verb.Flight);
            p.Pos=Vector3.up*16; p.Hook=5; p.Fan=true;
            q.Pos=CrewActions.Bench(1);
            Act(w,q,Verb.Sit,target:2);
            CrewActions.ResetCrew(w);
            Check(p.Fan && !p.Flying && p.Car==0 && !p.Passenger && p.Hook==0 && CrewActions.Grounded(p),"reload airborne");
            Check(w.Workers.Count==2 && q.Seat==0 && CrewActions.Grounded(q),"reload seated");
            w.Cars=null;
            CrewActions.ResetCrew(w);
            Check(w.Cars.Count==1 && w.Cars[0].Pos==SkyFishing.AirPad,"legacy car");
        }

        static void CheckParking()
        {
            var w=Farm.Create(11);
            var p=Farm.Join(w,1,"А");
            Farm.Join(w,2,"Б");
            w.Money=CrewActions.CarPrice;
            w.Cars[0].Pos=CrewActions.Parking(2);
            Act(w,p,Verb.BuyCar);
            Check(w.Cars[1].Pos==CrewActions.Parking(3),"free adjacent bay");
            Act(w,p,Verb.Recall,target:2);
            Check(w.Cars[1].Pos!=w.Cars[0].Pos,"no recall overlap");
            p.Pos=w.Cars[1].Pos;
            Act(w,p,Verb.Flight,target:2);
            p.Pos=w.Cars[0].Pos;
            Refuse(w,p,Verb.Flight);
            Check(p.Flying && w.Cars[1].Pos!=w.Cars[0].Pos,"no parking over another car");
            w=Farm.Create(55);
            for(ulong id=1; id<=3; id++) Farm.Join(w,id,"Б");
            w.Money=3*CrewActions.CarPrice;
            for(int slot=2;slot<=3;slot++)
            {
                Act(w,w.Workers[0],Verb.BuyCar);
                Check(w.Cars[slot-1].Pos==CrewActions.Parking(slot),"ordered parking");
            }
            Refuse(w,w.Workers[0],Verb.BuyCar);
            Check(w.Money==CrewActions.CarPrice && w.Cars.Count==3,"crew fleet cap");
        }

        [UnityEditor.MenuItem("Vysota/Extended checks/Eight-player parking")]
        static void CheckFullFleet()
        {
            var w=Farm.Create(55);
            for(ulong i=1;i<=8;i++) Farm.Join(w,i,"Б");
            var p=w.Workers[0];
            w.Money=8*CrewActions.CarPrice;
            for(int slot=2;slot<=8;slot++)
            {
                Act(w,p,Verb.BuyCar);
                Check(w.Cars[slot-1].Pos==CrewActions.Parking(slot),"ordered parking");
            }
            Refuse(w,p,Verb.BuyCar);
            Check(w.Cars.Count==8 && w.Money==CrewActions.CarPrice,"eight car limit");
            w.Cars.RemoveRange(5,3);
            for(int i=1;i<=4;i++) w.Cars[i].Pos=new Vector3(-18+i*8,0,-20);
            Refuse(w,p,Verb.BuyCar);
            Check(w.Money==CrewActions.CarPrice && w.Cars.Count==5,"full parking does not charge");
        }

        static void CheckFishing()
        {
            var w=Farm.Create(86);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            p.Pos=q.Pos=SkyFishing.AirPad;
            Act(w,p,Verb.Flight);
            Act(w,q,Verb.Passenger);
            p.Pos=q.Pos=Vector3.up*15f;
            var cast=new FarmCommand {Action=Verb.Cast,Target=4};
            Check(!FarmCommands.Preview(w,p.Id,cast),"no daytime fishing");
            Farm.Tick(w,WorldQuery.NightAt+.3f);
            p.Pos=q.Pos=SkyFishing.FishAt(w,4);
            Act(w,p,Verb.Cast,target:4);
            Check(!FarmCommands.Preview(w,q.Id,cast),"one line per fish");
            Act(w,q,Verb.Cast,target:5);
            Farm.Tick(w,2.1f);
            Act(w,p,Verb.Reel,target:1);
            Act(w,q,Verb.Reel,target:1);
            Farm.Tick(w,1.76f);
            Check(!SkyFishing.InSky(w,4)&&!SkyFishing.InSky(w,5)&&p.Pack[ItemId.Spark]==1&&q.Pack[ItemId.Spark]==1&&p.Landed==1&&q.Landed==1&&p.Hook==0&&q.Hook==0,"two rods, separate catches");
            p.Pos=SkyFishing.FishAt(w,1);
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
            Check(p.Pack[ItemId.Whale]==1 && p.Landed==2 && p.Hook==0,"large catch");
            Farm.Tick(w,WorldQuery.DayLength-w.Time+.3f);
            Check(w.Caught==0 && !SkyFishing.InSky(w,1),"school reset at dawn");
        }

        static void CheckTaming()
        {
            var w=Farm.Create(80);
            var keeper=Farm.Join(w,1,"А");
            var rider=Farm.Join(w,2,"Б");
            Farm.Tick(w,WorldQuery.NightAt+.5f);
            foreach(int target in new[]{1,2})
            {
                var kind=target==1?MountKind.Spark:MountKind.Whale;
                var tame=new FarmCommand { Action=Verb.Tame, Target=target };
                var mount=new FarmCommand { Action=Verb.Mount, Target=target };
                Check(!FarmCommands.Preview(w,keeper.Id,tame) && !FarmCommands.Preview(w,rider.Id,mount),"need catch before taming");
                PackEconomy.AddCatch(w,keeper.Pack,target==2);
                PackEconomy.AddCatch(w,keeper.Pack,target==2);
                int used=keeper.Pack.Load;
                Check(FarmCommands.Preview(w,keeper.Id,tame) && !SkyFishing.Tamed(w,kind) && keeper.Pack.Load==used,"tame preview only");
                Act(w,keeper,Verb.Tame,target:target);
                Check(SkyFishing.Tamed(w,kind) && SkyFishing.Favourite(w,keeper)==kind && !keeper.Flying,"new companion");
                Check(keeper.Pack.Load==used-1 && (target==1?keeper.Pack[ItemId.Spark]:keeper.Pack[ItemId.Whale])==1,"exactly one catch consumed");
                Check(!FarmCommands.Preview(w,rider.Id,tame),"already tamed for crew");
                FarmCommands.Apply(w,rider.Id,tame);
                Check(keeper.Pack.Load==used-1,"repeat tame does not waste fish");
                Act(w,rider,Verb.Mount,target:target);
                Check(SkyFishing.Riding(rider) && rider.Ride==kind && rider.Pos.y==0 && !keeper.Flying,"shared mount");
                rider.Pos=SkyFishing.FishAt(w,1);
                var cast=new FarmCommand { Action=Verb.Cast, Target=1 };
                Check(SkyFishing.InSky(w,1)&&FarmCommands.Preview(w,rider.Id,cast),"rod on mount");
                FarmCommands.Apply(w,rider.Id,cast);
                Check(rider.Hook==1&&!FarmCommands.Preview(w,rider.Id,mount),"fish while mounted, no remount in flight");
                Check(!FarmCommands.Preview(w,rider.Id,new FarmCommand { Action=Verb.Flight }),"cannot leave flying fish");
                var landing=target==1?new Vector3(-20,0,0):new Vector3(22,0,-2);
                rider.Pos=landing;
                Act(w,rider,Verb.Flight);
                Check(!rider.Flying && !SkyFishing.Riding(rider) && rider.Pos==landing && SkyFishing.Tamed(w,kind),"land in pen");
            }
            Check(SkyFishing.Tamed(w,MountKind.Spark) && SkyFishing.Tamed(w,MountKind.Whale),"both species retained");
            Check(!FarmCommands.Preview(w,rider.Id,new FarmCommand {Action=Verb.Mount,Target=3}),"invalid composite companion");
            rider.Pos=SkyFishing.AirPad;
            Act(w,rider,Verb.Flight);
            rider.Pos=SkyFishing.FishAt(w,1);
            Act(w,rider,Verb.Cast,target:1);
            Check(rider.Ride==MountKind.Car && rider.Hook==1,"rod available in car");
            rider.Pos=SkyFishing.AirPad;
            Act(w,rider,Verb.Flight);
            Check(!rider.Flying && rider.Hook==0,"landing releases line");
        }

        static void CheckTimetable()
        {
            bool shortWait=false,longWait=false;
            for(int seed=-50;seed<50;seed++)
            {
                var w=Farm.Create(seed);
                Check(TrainIncursions.NextLeviathan(w)==3 && TrainIncursions.Infected(w,1) && TrainIncursions.Infected(w,2) && TrainIncursions.Infected(w,3),"first three trains");
                w.Orders=3;
                shortWait|=TrainIncursions.NextLeviathan(w)==6;
                longWait|=TrainIncursions.NextLeviathan(w)==7;
                for(int n=0;n<128;n++)
                {
                    int next=TrainIncursions.NextLeviathan(w);
                    Check(next>=w.Orders+3 && next<=w.Orders+5 && TrainIncursions.Infected(w,next),"seeded gap");
                    w.Orders=next;
                    w.Dispatch=WorldQuery.TrainDuration;
                    Check(TrainIncursions.NextLeviathan(w)==next,"in-flight order counted");
                    w.Dispatch=0;
                }
                w.BossOrder=w.Orders=424242;
                int legacy=TrainIncursions.NextLeviathan(w);
                Check(legacy>424242 && legacy<=424247,"late save");
            }
            Check(shortWait && longWait,"varying schedules");
        }

        static void CheckIncursion()
        {
            var w=Farm.Create(7);
            var p=Farm.Join(w,1,"А");
            p.Pos=WorldQuery.Depot;
            w.Orders=3;w.BossOrder=2;
            w.Dispatch=8.1f;
            w.Time=WorldQuery.DayLength-10;
            Farm.Tick(w,.2f);
            Check(TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains("Левиафан"),"infected train");
            Farm.Tick(w,7.8f);
            Check(w.Beasts.Count==0 && w.Incursion==0,"arrival not early");
            Farm.Tick(w,.2f);
            Check(w.BossOrder==3 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.z>15),"landing near platform");
            int last=w.NextId;
            for(int i=0;i<3;i++) p.Pack.SetStock(PackInventory.Crop(i),FarmCommands.Required(w,(Tool)i));
            Check(!TrainIncursions.CanDispatch(w,p.Pack) && !FarmCommands.Preview(w,p.Id,new FarmCommand { Target=2 }),"depot closed");
            p.Flying=true;
            Farm.Tick(w,4.5f);
            Check(w.Day==2 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.y==0),"dawn preserves incursion");
            Farm.Tick(w,33.5f);
            Check(TrainIncursions.Alert(w).Contains("уходят"),"escort withdrawal signal");
            Farm.Tick(w,2.5f);
            Check(w.Beasts.Count==1 && w.Beasts[0].Kind==BeastKind.Leviathan,"short escort timeout");
            Farm.Tick(w,43f);
            Check(TrainIncursions.Alert(w).Contains("отступает"),"withdrawal signal");
            Farm.Tick(w,2f);
            Check(w.Incursion==0 && w.Beasts.Count==0 && w.Bosses==0 && w.Kills==0 && w.Money==0,"timeout without reward");
            p.Flying=false;
            Check(TrainIncursions.CanDispatch(w,p.Pack),"open after escape");
            Act(w,p,Verb.Use,target:2);
            Farm.Tick(w,40.2f);
            Check(!TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains("Чистый"),"peaceful approach");
            Farm.Tick(w,8);
            Check(w.BossOrder==4 && w.Incursion==0 && w.NextId==last && TrainIncursions.Alert(w)=="","clean arrival");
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
            var b=w.Beasts.Find(x=>WorldQuery.Boss(x.Kind));
            Check(b.Kind==BeastKind.Leviathan && b.MaxHp==470 && b.Intent==Intent.Windup && b.Radius==2.2f,"leviathan rush");
            var endpoint=b.Aim;
            p.Pos=endpoint+Vector3.left*4;
            Farm.Tick(w,b.Timer+.15f);
            Check(p.Hp==100 && b.Pos==endpoint && b.Intent==Intent.Recover,"dodge rush");
            p.Pos=b.Pos+Vector3.left*5;
            var hit=new FarmCommand {Action=Verb.Attack,Target=b.Id};
            Check(FarmCommands.Preview(w,p.Id,hit) && !FarmCommands.Preview(w,p.Id,new FarmCommand { Action=Verb.Attack }),"explicit leg target only");
            p.Pos=b.Pos+Vector3.left*8;
            hit.Point=b.Pos+Vector3.left*6+Vector3.up;
            Check(FarmCommands.Preview(w,p.Id,hit),"reach foot outside hull");
            hit.Point=b.Pos+Vector3.left*3+Vector3.up;
            Check(!FarmCommands.Preview(w,p.Id,hit),"distant body still outside reach");
            p.Pos=b.Pos+Vector3.left*5;
            b.Hp=17;
            int money=w.Money,iron=p.Pack[ItemId.Iron];
            Act(w,p,Verb.Attack,target:b.Id);
            Check(w.Bosses==1 && w.Money==money+30 && p.Pack[ItemId.Iron]==iron+6 && p.Pack[ItemId.Fertilizer]==8,"leviathan reward");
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
                    Pos=WorldQuery.Boss(kind)?new Vector3(-7,0,11):new Vector3(14,0,-2) };
                w.Beasts.Add(b);
                for(int i=0;i<300 && b.Intent!=Intent.Windup;i++) Farm.Tick(w,.1f);
                Check(b.Intent==Intent.Windup,"attack path past farmhouse");
            }
        }
    }
}
