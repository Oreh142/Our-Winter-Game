using System;
using System.Linq;
using System.Threading;
using UnityEngine;
using VContainer;
using Vysota.Net;

namespace Vysota
{
    public static partial class NetworkChecks
    {
        // Use the real request transport and replication. No direct command dispatch on behalf of guests.
        static void HarvestNetwork()
        {
            var layout=FarmLayout.Standard();
            var identity=LayoutIdentity.For(layout);
            var w=Farm.Create(146,layout:layout);
            w.Money=1000;
            w.Trade.Stock[(int)ItemId.Wood]=23;
            w.Trade.Stock[(int)ItemId.Iron]=12;
            var port=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);
            port.Start();
            int free=((System.Net.IPEndPoint)port.LocalEndpoint).Port;
            port.Stop();
            string address="127.0.0.1:"+free;
            string profile=Guid.NewGuid().ToString("N");
            using var server=Session.Build(Mode.Socket,identity);
            var host=server.Resolve<Session>();
            host.Start(true,address,w);
            using var g1=Session.Build(Mode.Socket,identity);
            using var g2=Session.Build(Mode.Socket,identity);
            var a=g1.Resolve<Session>();
            var b=g2.Resolve<Session>();
            Session c=null;
            void Tick(float dt)
            {
                host.Tick(dt);
                a.Tick(dt);
                b.Tick(dt);
                c?.Tick(dt);
                Check(host.Failure==null&&a.Failure==null&&b.Failure==null&&c?.Failure==null,"farm sockets");
            }
            void Pump(int count=16)
            {
                for(int i=0;i<count;i++)Tick(.04f);
            }
            void Join(Session guest,string name)
            {
                guest.Start(false,address,profile:name);
                Check(SpinWait.SpinUntil(()=>{Tick(0);return guest.Me!=null;},5000),"join farm");
            }
            Join(a,Guid.NewGuid().ToString("N"));
            Join(b,Guid.NewGuid().ToString("N"));
            Pump(320);
            Check(!a.Me.OnBus&&!b.Me.OnBus,"crew arrived");
            a.Do(Requests.PerformEmote((int)EmoteId.Call));Pump();
            a.Me.Pos+=Vector3.right*.8f;Pump();
            Check(WorldQuery.Player(w,a.LocalId).Emote==4&&WorldQuery.Player(b.World,a.LocalId).Emote==4,"guest gesture on move");
            a.Do(Requests.PerformEmote((int)EmoteId.Gallop));Pump();
            Check(WorldQuery.Player(b.World,a.LocalId).Emote==6,"guest dance");
            a.Me.Pos-=Vector3.right*.8f;Pump();
            Check(WorldQuery.Player(b.World,a.LocalId).Emote==0&&a.Me.Emote==0,"host stops dance on guest displacement");
            var scrap=w.Sites.First(s=>s.Kind==SiteKind.Scrap);
            a.Me.Pos=scrap.Pos+Vector3.left;b.Me.Pos=scrap.Pos+Vector3.right;Pump();
            int stock=a.Me.Pack[ItemId.Iron]+b.Me.Pack[ItemId.Iron];
            int gain=Progression.Yield(w,false);
            var collect=Requests.Use(scrap.Id,Tool.Empty,scrap.Pos);
            a.Do(collect);b.Do(collect);Pump();
            Check(a.Me.Pack[ItemId.Iron]+b.Me.Pack[ItemId.Iron]==stock+gain&&
                new[]{w,a.World,b.World}.All(state=>WorldQuery.FindSite(state,scrap.Id)==null&&
                    state.SupplyReturns.Single().Id==scrap.Id),"one scrap award, removed on both clients");
            // Same pose, different steering. The passenger must see the driver's input even at rest.
            var car=w.Cars[0];
            a.Me.Pos=car.Pos+Vector3.left*2.3f;
            b.Me.Pos=car.Pos+Vector3.right*2.3f;
            Pump();
            a.Do(Requests.Flight(1,default));Pump();
            b.Do(Requests.Passenger(1));Pump();
            Check(a.Me.AtWheel&&b.Me.Passenger,"driver and passenger aboard");
            a.Do(Requests.Honk());b.Do(Requests.Honk());Pump();
            Check(w.Horns.Count==1&&b.World.Horns.Single().Id==w.Horns[0].Id,"one audible driver horn");
            foreach(float angle in new[]{32f,-28f,0f,14f})
            {
                a.Me.SteeringAngle=angle;
                b.Me.SteeringAngle=-12;
                Pump();
                Check(WorldQuery.Player(w,a.LocalId).SteeringAngle==angle&&
                    WorldQuery.Player(b.World,a.LocalId).SteeringAngle==angle&&b.Me.Steering==0,"shared steering "+angle);
            }
            b.Do(Requests.Flight(0,default));Pump();
            a.Do(Requests.Flight(0,default));Pump();
            Check(!b.Me.Flying&&!a.Me.Flying&&WorldQuery.Player(b.World,a.LocalId).Steering==0,"clear steering on exit");
            a.Me.Pos=w.Layout.Seat(1).Exit(1);b.Me.Pos=w.Layout.Seat(2).Exit(2);Pump();
            a.Do(InteractionChecks.Seat(a.World,a.Me,1));b.Do(InteractionChecks.Seat(b.World,b.Me,2));Pump();
            Check(a.Me.Seat==1&&b.Me.Seat==2,"guest bench pair");
            for(int attempt=0;attempt<32&&b.Me.Seat==2;attempt++)
            {
                a.Do(FarmObject.Input(a.Me,Bench.Slide,1));
                Pump(43);
            }
            Check(a.Me.Seat==1&&b.Me.Seat==0&&WorldQuery.Player(a.World,b.LocalId).Seat==0&&
                Vector3.Distance(b.Me.Pos,w.Layout.Seat(2).Exit(2))<.025f,"synchronized seat release");
            a.Do(FarmObject.Input(a.Me));Pump();
            for(int trip=0;trip<3;trip++)
                for(int step=0;step<=8;step++)
                {
                    a.Me.Pos=new Vector3((4-step)*(trip==1?1:-1),0,-46);
                    Pump(3);
                }
            Pump();
            var track=new Vector3(0,0,-46);
            Check(Trails.Worn(w,track)&&Trails.Worn(b.World,track),"guest path on host and peer");
            a.Me.Pos=Freight.Warehouse(w);
            b.Me.Pos=Freight.Warehouse(w)+Vector3.left;
            host.Me.Pos=Freight.Warehouse(w)+Vector3.right;
            Pump();
            var site=new Vector3(0,0,-39);
            foreach(var guest in new[]{a,b})
            {
                var worker=WorldQuery.Player(w,guest.LocalId);
                worker.Pack.SetStock(ItemId.ShedKit,1);
                worker.HoldItem(ItemId.ShedKit);
                guest.Me.Pos=site+Vector3.right*5;
            }
            Pump();
            var build=Construction.Plan(a.World,BuildingKind.Shed,site,1);
            a.Do(build);
            b.Do(build);
            Pump();
            Check(w.Works.Buildings.Count==1&&a.World.Works.Buildings.Count==1&&b.World.Works.Buildings.Count==1,"one shared garage");
            var first=w.Works.Buildings.Single();
            Check(first.Turn==1&&a.World.Works.Find(first.Id).Turn==1&&a.Me.Pack[ItemId.ShedKit]+b.Me.Pack[ItemId.ShedKit]==1,
                "one held kit, guest rotation");
            b.Do(Requests.Rebuild(first.Id,site+Vector3.right*3,0,first.Revision,false));
            Pump();
            Check(first.Pos==site&&first.Turn==1,"remote move rejected");
            a.Me.Pos=Freight.Warehouse(w);
            b.Me.Pos=Freight.Warehouse(w)+Vector3.left;
            Pump();
            int price=Market.Quote(w.Trade,ItemId.Feed,2,true);
            var order=Market.Request(a.World,CounterAction.BuyToStore,ItemId.Feed,2);
            a.Do(order);
            b.Do(order);
            Pump();
            Check(w.Money==1000-price&&w.Trade.Stored(ItemId.Feed)==2&&a.World.Money==b.World.Money,"one buy per quote");
            a.Do(Requests.UpgradePlatform(0));
            b.Do(Requests.UpgradePlatform(0));
            Pump();
            Check(w.Trade.Level==1&&w.Trade.Engine==0&&a.World.Trade.Level==1&&b.World.Trade.Level==1,"single upgrade");
            host.Do(Market.Request(w,CounterAction.BuyToStore,ItemId.Rye,4));
            Pump();
            Check(w.Trade.Stored(ItemId.Rye)==4&&w.Orders==0,"preloaded");
            w.CapyClock=GameRules.Current.World.CapyFirst;
            host.Do(Requests.PerformEmote((int)EmoteId.Cinema));Pump();
            Check(CapyVisits.Visiting(w)&&a.World.CapySpot==w.CapySpot&&b.World.CapySpot==w.CapySpot,"shared landing");
            ulong previous;
            int[] furrows=null;
            using(var g3=Session.Build(Mode.Socket,identity))
            {
                c=g3.Resolve<Session>();
                Join(c,profile);
                previous=c.LocalId;
                Check(WorldQuery.FindSite(c.World,scrap.Id)==null&&c.World.SupplyReturns.Single().Id==scrap.Id,
                    "no depleted model on late join");
                w.SupplyReturns.Single().Cooldown=.16f;
                Pump();
                var fresh=w.Sites.Last(s=>s.Kind==SiteKind.Scrap);
                Check(fresh.Id>scrap.Id&&fresh.Pos!=scrap.Pos&&new[]{a.World,b.World,c.World}.All(state=>
                    state.SupplyReturns.Count==0&&WorldQuery.FindSite(state,fresh.Id)?.Pos==fresh.Pos),"same new pile on all guests");
                Check(c.World.CapySpot==w.CapySpot&&WorldQuery.Player(c.World,host.LocalId).Emote==1,"visitors and gesture on join");
                Check(Trails.Worn(c.World,track),"shared path on late join");
                Check(c.World.Works.Find(first.Id).Turn==1&&c.World.Trade.Stored(ItemId.Rye)==4&&
                    c.World.Trade.Stored(ItemId.Feed)==2&&c.World.Trade.Level==1&&c.World.Money==w.Money,"fourth player snapshot");
                Pump(320);
                c.Me.Pos=Freight.Warehouse(w)+Vector3.back;
                Pump();
                c.Do(Market.Request(c.World,CounterAction.Withdraw,ItemId.Feed,2));
                Pump();
                Check(c.Me.Pack[ItemId.Feed]==2&&a.World.Trade.Stored(ItemId.Feed)==0,"fourth player collection");
                b.Do(Market.Request(b.World,CounterAction.BuyToStore,ItemId.Beet,2));
                Pump();
                foreach(var player in new[]{host,a,b,c})
                {
                    var replica=player.World;
                    Check(replica.Orders==1&&replica.Trade.Departures==1&&replica.Trade.Engine==1&&replica.Trade.LastPay>0&&
                        replica.Dispatch>0&&replica.Trade.Stored(ItemId.Beet)==0&&replica.Trade.Stored(ItemId.Rye)==0&&
                        replica.Money==w.Money,"automatic shipment shared");
                }
                // Two peers order the same implement off one revision. The guest
                // drives, while the host alone creates stable beds from the sweep.
                var garage=TractorActions.TractorHome;
                a.Me.Pos=garage+Vector3.left*3;b.Me.Pos=garage+Vector3.right*3;
                Pump();
                a.Do(Machinery.Request(a.World,MachineAction.Buy,0));
                Pump();
                Check(w.Works.HasTractor&&a.World.Works.HasTractor,"tractor for crew");
                int wallet=w.Money;
                var repaint=CarParts.Command(CarParts.Tractor,CarParts.Paint,3);
                a.Do(repaint);b.Do(repaint);Pump();
                Check(w.Works.Livery.Current(0)==3&&w.Money==wallet-CarParts.Menu[0][3].Price&&
                    b.World.Works.Livery.Current(0)==3&&c.World.Works.Livery.Owns(3),"one tractor paint purchase");
                int funds=w.Money,plough=(int)Implement.Plough;
                a.Do(Machinery.Request(a.World,MachineAction.Buy,plough));
                b.Do(Machinery.Request(b.World,MachineAction.Buy,plough));
                Pump();
                Check(w.Money==funds-Machinery.Cost(plough)&&w.Works.Owns(Implement.Plough)&&
                    w.Works.Tool==Implement.None&&b.World.Money==w.Money,"one shared plough purchase");
                a.Do(Machinery.Request(a.World,MachineAction.Select,plough));Pump();
                a.Do(Requests.Tractor(default));Pump();
                Check(a.Me.Tractor&&w.Works.Tool==Implement.Plough,"guest driver and fitting");
                a.Me.SteeringAngle=-25.5f;Pump();
                Check(WorldQuery.Player(w,a.LocalId).Steering==-255&&WorldQuery.Player(b.World,a.LocalId).Steering==-255,
                    "guest tractor steering");
                var lane=(from z in Enumerable.Range(16,13)
                          let centre=new Vector3(0,0,z*WorldQuery.Grid)
                          where Enumerable.Range(-1,3).All(n=>Farm.CanPlace(w,centre+Vector3.right*(n*WorldQuery.Grid)))
                          select centre).First();
                a.Me.Pos=lane+Vector3.right*.04f;a.Me.Yaw=90;Pump();
                a.Do(Machinery.Request(a.World,MachineAction.Lower,1));Pump();
                for(int j=1;j<=20;j++)
                {
                    a.Me.Pos=lane+Vector3.right*(.04f+j*.2f);
                    Pump(3);
                }
                a.Do(Machinery.Request(a.World,MachineAction.Lower,0));Pump();
                furrows=w.Sites.Where(s=>s.Kind==SiteKind.Tilled).Select(s=>s.Id).ToArray();
                Check(furrows.Length==3,"guest-created beds "+furrows.Length);
                foreach(var player in new[]{a,b,c})
                    Check(player.World.Works.Tool==Implement.Plough&&furrows.All(id=>
                        WorldQuery.FindSite(player.World,id)?.Pos==WorldQuery.FindSite(w,id).Pos),"shared plough and beds");
                c=null;
            }
            Pump(48);
            Check(w.Workers.Count==3,"farm exit");
            host.Me.Pos=new Vector3(0,0,-47);
            b.Me.Pos=new Vector3(-3,0,-47);
            Pump();
            var plot=new Site{Id=++w.NextId,Kind=SiteKind.Plot,Pos=new Vector3(-7.5f,0,6),Crop=Tool.Beet};
            w.Sites.Add(plot);
            w.Trade.Stock[(int)ItemId.Wood]=9;
            w.Dispatch=.1f;
            for(int i=0;i<270&&!w.Beasts.Any(x=>x.Loot!=0);i++)Tick(.04f);
            var loaded=w.Beasts.FirstOrDefault(x=>x.Loot!=0);
            Check(loaded!=null,"raid running during reconnect");
            using var rejoin=Session.Build(Mode.Socket,identity);
            c=rejoin.Resolve<Session>();
            Join(c,profile);
            Check(WorldQuery.FindBeast(c.World,loaded.Id)?.Loot==loaded.Loot&&c.World.Trade.Stored(ItemId.Wood)==w.Trade.Stored(ItemId.Wood),
                "late join during a theft");
            Check(WorldQuery.Player(c.World,a.LocalId).Steering==-255,"tractor steering in join snapshot");
            Pump();
            Check(c.LocalId!=previous&&c.Me.Pack[ItemId.Feed]==2&&w.Workers.Sum(p=>p.Pack[ItemId.Feed])==2&&
                c.World.Trade.Stored(ItemId.Feed)==0&&c.World.Trade.Engine==1&&c.World.Orders==1&&host.World.Workers.Count==4,
                "reconnected farm stock and owner");
            Check(c.World.Works.Livery.Current(0)==3,"returning guest tractor paint");
            Check(c.World.Works.Owns(Implement.Plough)&&c.World.Works.Tool==Implement.Plough&&
                furrows.All(id=>WorldQuery.FindSite(c.World,id)?.Kind==SiteKind.Tilled),"rejoined plough and furrows");
            Pump(420);
            foreach(var player in new[]{host,a,b,c})
                Check(player.World.Trade.Raiders==w.Trade.Raiders&&player.World.Trade.RaidTrip&&player.World.Dispatch>0&&
                    WorldQuery.FindSite(player.World,plot.Id)?.Kind==SiteKind.Tilled&&player.World.Beasts.Count==0&&
                    player.World.Trade.Stored(ItemId.Wood)==6,$"shared stolen goods and departing survivors {player.LocalId} "+
                    $"stock {player.World.Trade.Stored(ItemId.Wood)}, seats {player.World.Trade.Raiders}/{w.Trade.Raiders}, "+
                    $"dispatch {player.World.Dispatch}, plot {WorldQuery.FindSite(player.World,plot.Id)?.Kind}, "+
                    string.Join(", ",player.World.Beasts.Select(x=>$"{x.Intent} {x.Pos}")));
            // Connect another observer during a moving pattern, without the windup.
            host.Me.Pos=new Vector3(-8,0,7);
            w.Trade.Raiders=0;
            w.Trade.EmptyTrip=false;
            w.Dispatch=0;
            w.Orders=3;
            w.Orders=TrainIncursions.NextInfected(w);
            w.BossOrder=w.Orders-1;
            w.Dispatch=.05f;
            Pump(42);
            var vacuum=w.Beasts.Single(x=>x.Kind==BeastKind.Vacuum);
            Check(a.World.Beasts.Any(x=>x.Kind==BeastKind.Vacuum&&x.Intent==Intent.Windup),"client sees suction");
            vacuum.Hp=vacuum.MaxHp/3;
            vacuum.Intent=Intent.Hunt;
            vacuum.Timer=0;
            Pump(56);
            using var visitor=Session.Build(Mode.Socket,identity);
            var late=visitor.Resolve<Session>();
            late.Start(false,address,profile:Guid.NewGuid().ToString("N"));
            Check(SpinWait.SpinUntil(()=>{Tick(0);late.Tick(0);return late.Me!=null;},5000),"late arrival during cyclone");
            var resumed=WorldQuery.FindBeast(late.World,vacuum.Id);
            Check(resumed!=null&&resumed.Intent==Intent.Windup&&VacuumCombat.Phase(resumed)==3&&
                VacuumCombat.Warning(resumed)==0&&VacuumCombat.JetYaw(resumed)==VacuumCombat.JetYaw(vacuum),
                "late guest resumes cyclone");
            for(int i=0;i<83;i++){Tick(.04f);late.Tick(.04f);}
            foreach(var peer in new[]{host,a,b,c,late})
                Check(VacuumCombat.Overheated(WorldQuery.FindBeast(peer.World,vacuum.Id)),"shared filter cooldown");
            Debug.Log("Vysota Harvest TCP passed | five players, contention, late join, freight, car passenger, steering, guest plough, refit, mid-raid rejoin, departure and late cyclone guest");
        }
    }
}
