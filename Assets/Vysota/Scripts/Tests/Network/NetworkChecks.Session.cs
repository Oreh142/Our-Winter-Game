using System;
using System.IO;
using System.Threading;
using System.Linq;
using Vysota.Net;
using VContainer;
using UnityEngine;

namespace Vysota
{
    public static partial class NetworkChecks
    {
        // ConnectAsync runs on wall time. Pump the handshake without advancing the farm,
        // then run every simulated frame without sleeping between loopback packets.
        static void Advance(Session server, Session client, Session second = null, int ticks = 80, float dt = .03f)
        {
            void Pump(float step)
            {
                server.Tick(step);
                client.Tick(step);
                second?.Tick(step);
            }
            var peer = second ?? client;
            if (peer.Me == null && !SpinWait.SpinUntil(() =>
            {
                Pump(0);
                return peer.Me != null || peer.Failure != null;
            }, 5000))
                throw new TimeoutException("TCP handshake timed out");

            for (int i = 0; i < ticks; i++) Pump(dt);
        }

        static void Network()
        {
            var rng=new System.Random(5);
            var layout=FarmLayout.Standard();
            layout.Objects.Add(Well.Place(FarmAnchor.At(new Vector3(-10,0,4),90)));
            layout.Objects.Add(RailwayStation.Place(FarmAnchor.At(new Vector3(0,0,-17),180)));
            layout.Objects.RemoveAll(p=>p.Settings is ParkingBay&&p.Frame.Pos!=CrewActions.Parking(1));
            var mill=MechanicPlacement.For<Windmill>(FarmAnchor.At(new Vector3(-10,0,10)),1.865f);
            layout.Objects.Add(mill);
            var state=Farm.Create(941,layout:layout);
            var build=LayoutIdentity.For(layout);
            const ulong uid=76561198765432101;
            var keeper=Farm.Join(state,uid,"Quantum");
            state.Day=22;state.Money=1600;keeper.Pack.SetStock(ItemId.Wood,8);keeper.Pack.SetStock(ItemId.Iron,4);
            state.Tamed=1;keeper.Pack.SetStock(ItemId.Spark,1);
            keeper.Pack.TryAdd(ItemId.SparkPen);keeper.HoldItem(ItemId.SparkPen);
            keeper.Pos=new Vector3(0,0,3);
            var penRequest=Requests.BuildPen(1,new Vector3(0,0,9));
            Check(FarmCommands.Preview(state,uid,penRequest),"winter pen: "+FarmCommands.Hint(state,uid,penRequest));
            FarmCommands.Apply(state,uid,penRequest);
            FarmCommands.Apply(state,uid,Requests.Stock(1));
            FarmCommands.Apply(state,uid,Requests.Recall(1, 0));
            FarmCommands.Apply(state,uid,CarParts.Command(1,CarParts.Neon,2));
            FishBreeding.HatcheryTick(state,WorldQuery.DayLength*2);
            FarmCommands.Apply(state,uid,Requests.FeedRoe());
            keeper.Pack.SetStock(ItemId.Sprinkler,1);
            keeper.HoldItem(ItemId.Sprinkler);
            keeper.Pos=new Vector3(0,0,-4);
            FarmCommands.Apply(state,uid,Requests.Use(0, Tool.Sprinkler, new Vector3(0,0,-1.5f)));
            keeper.HoldItem(ItemId.WateringCan);
            var pump=state.Sites.First(x=>x.Kind==SiteKind.Sprinkler);
            FarmCommands.Apply(state,uid,Requests.Use(pump.Id, default, default));
            keeper.Water=WorldQuery.WaterCapacity;
            keeper.Pos=CrewActions.Bench(1);
            FarmCommands.Apply(state,uid,InteractionChecks.Seat(state,keeper,1));
            FarmCommands.Apply(state,uid,FarmObject.Input(keeper,Bench.Slide,1));
            FarmCommands.Apply(state,uid,Requests.Skin(1));
            FarmCommands.Apply(state,uid,Requests.Voice(true));
            Check(keeper.Speaking&&keeper.SlideLeft>0,"temporary pose");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try{
                FarmSave.Save(state,path);FarmSave.Save(state,path);
                var read=FarmSave.Load(path);
                Check(read.Workers[0].Id==uid&&Wire.Encode(read).SequenceEqual(Wire.Encode(state)),"save");
                Check(WorldQuery.FindSite(read,pump.Id).Tank==WorldQuery.WaterCapacity&&read.Workshop.Home.All(id=>WorldQuery.FindSite(read,id).Kind==SiteKind.Workbench),"farm machinery save");
                CrewActions.ResetCrew(read);
                Check(!read.Workers[0].Speaking&&read.Workers[0].Seat==0&&read.Workers[0].SlideLeft==0,"clear pose on load");
                Check(read.Cars[0].BaseIsland==0&&read.Cars[0].Style.Current(CarParts.Neon)==2&&
                    WorldSeasons.SeasonIndex(read)==3&&read.Nursery.Pens.Count==1&&read.Nursery.Rank==1&&
                    FishBreeding.CountPets(read,MountKind.Spark)==2&&read.Nursery.Roe==3,"winter farm persistence");
            }finally{File.Delete(path);File.Delete(path+".bak");}
            CheckSkyRecovery();
            CheckRailMotion();
            CheckFootboards();
            string address="127.0.0.1:"+rng.Next(31001,42111);
            using var server=Session.Build(Mode.Socket,build);
            var host=server.Resolve<Session>();
            host.Start(true,address,state);
            // Keep the tank empty until both players have watered by hand.
            pump.Tank=0;
            // Return from the photo bench to the plot before testing the host's watering command.
            var rye=FarmChecks.Plant(host.World,host.Me,Tool.Rye,Vector3.zero);
            var beet=FarmChecks.Plant(host.World,host.Me,Tool.Beet,Vector3.right*1.5f);
            var extra1=FarmChecks.Plant(host.World,host.Me,Tool.Rye,Vector3.left*1.5f);
            var extra2=FarmChecks.Plant(host.World,host.Me,Tool.Moon,Vector3.right*3);
            host.Me.HoldItem(ItemId.WateringCan);
            host.Me.Pos=rye.Pos;
            host.Do(Requests.Use(rye.Id, default, default));
            host.Tick(.02f);
            void Spin(Session client,Session second=null,int n=80) => Advance(host,client,second,n);
            void Reject(BuildIdentity identity,string message)
            {
                int count=host.World.Workers.Count;
                using var scope=Session.Build(Mode.Socket,identity);
                var guest=scope.Resolve<Session>();guest.Start(false,address,profile:Guid.NewGuid().ToString("N"));
                Spin(guest);
                Check(guest.Failure?.Contains(message)==true && guest.Me==null && host.World.Workers.Count==count,"join rejection "+message);
            }
            Reject(new BuildIdentity(Application.version+"-other",GameRules.Current.Hash),Loc.Format("Net.VersionMismatch", Application.version, Application.version+"-other"));
            Reject(new BuildIdentity(Application.version,new string('0',64)),Loc.Get("Net.RulesMismatch"));
            Reject(LayoutIdentity.For(FarmLayout.Standard()),Loc.Get("Net.LayoutMismatch"));
            string profileA=Guid.NewGuid().ToString("N"),profileB=Guid.NewGuid().ToString("N");
            using var c1=Session.Build(Mode.Socket,build);
            var a=c1.Resolve<Session>();a.Start(false,address,profile:profileA);Spin(a);
            Check(a.Me!=null&&a.World.Workers.Count==2&&WorldQuery.FindSite(a.World,rye.Id).Watered,"late join");
            Check(a.World.Layout.Wells.Count==2&&a.World.Layout.Stations.Count==2&&a.World.Layout.Bays.Count==1,"late join layout");
            Check(a.World.Cars[0].Style.Current(CarParts.Neon)==2&&a.World.Nursery.Roe==3&&
                a.World.Cars[0].BaseIsland==0&&a.World.Nursery.Rank==1,"late join winter state");
            Check(a.Me.OnBus,"arriving guest seated");
            Spin(a,null,300);
            Check(!a.Me.OnBus,"arriving guest landed");
            int balance=host.World.Money;
            a.Do(Requests.BuyIsland(1));
            Spin(a);
            Check(host.World.Islands==0&&a.World.Islands==0&&host.World.Money==balance&&a.World.Money==balance,
                "retired purchase rejected for guest");
            Check(!beet.Watered&&pump.Tank==0,"dry bed reserved for guest");
            a.Me.Pos=new Vector3(2.2f,0,-1.35f);
            a.Do(PackInventory.Select(a.Me.Pack.Find(ItemId.WateringCan)));
            a.Do(Requests.Use(beet.Id, default, default));
            Spin(a);
            Check(WorldQuery.FindSite(host.World,beet.Id).Watered&&WorldQuery.FindSite(a.World,beet.Id).Watered,"client command");
            Check(Vector3.Distance(WorldQuery.Player(host.World,a.LocalId).Pos,a.Me.Pos)<.02f,"pose");
            host.Me.Water=WorldQuery.WaterCapacity;
            host.Do(Requests.Use(pump.Id, default, default));
            Spin(a);
            // Drive new verbs over the real TCP transport. Verify the next peer
            // can reconstruct a half-cut tree, planted sapling and an in-flight pattern.
            void Visit(Vector3 at,IServerCall action){
                a.Me.Pos=at;Spin(a,null,9);
                a.Do(action);Spin(a,null,15);
            }
            var well=FarmObject.Nearest<Well>(a.World,layout.Wells[1].Pos);
            Visit(layout.Wells[1].Pos+Vector3.back*2,Requests.Interact(well.Id,1,Well.Use,0));
            Check(a.Me.WellId==well.Id&&WorldQuery.Player(host.World,a.LocalId).WellId==well.Id,"guest uses second well");
            a.Do(FarmObject.Input(a.Me));Spin(a,null,15);
            Check(a.Me.WellId==0,"guest releases second well");
            Visit(mill.Frame.Pos+Vector3.back*3,Requests.Interact(a.World.Objects.Single(o=>o.State is Windmill).Id,1,Windmill.Start,0));
            Check(host.World.Objects.Single(o=>o.State is Windmill).State is Windmill {Turning:true,Angle:>0}&&
                a.World.Objects.Single(o=>o.State is Windmill).State is Windmill {Turning:true,Angle:>0},"guest starts mill");
            var table=WorldQuery.FindSite(host.World,host.World.Workshop.Home[0]);
            Visit(table.Pos+Vector3.back,Requests.Produce(table.Id, 1));
            var birch=host.World.Sites.First(x=>x.Kind==SiteKind.Tree&&x.Pos==Forestry.MeadowBirch);
            a.Do(PackInventory.Select(a.Me.Pack.Find(ItemId.Axe)));
            Visit(birch.Pos+Vector3.back*2,Requests.ChopTree(birch.Id));
            Vector3 plant=new(-7.13f,0,7.38f);
            a.Do(PackInventory.Select(a.Me.Pack.Find(ItemId.Sapling)));
            Visit(plant+Vector3.back*2,Requests.PlantTree(plant));
            Check(birch.Cuts==1&&a.Me.Pack[ItemId.Boards]==2&&host.Me.Pack[ItemId.Boards]==0&&a.World.Sites.Any(t=>t.Pos==plant),"guest craft and forestry");
            var split=PackInventory.StackMove(a.Me.Pack,a.Me.Pack.Find(ItemId.Sapling),23,true);
            Check(split.GetType().GetFields().All(f=>f.FieldType!=typeof(ulong)),"no caller override in pack request");
            a.Do(split);Spin(a);
            Check(a.Me.Pack[23]==new ItemStack(ItemId.Sapling,2)&&host.Me.Pack[23].Empty,"personal move");
            Check(a.Me.Profile==null&&a.World.Absent.Count==0,"profile leaked in snapshot");
            using(var duplicate=Session.Build(Mode.Socket,build))
            {
                var same=duplicate.Resolve<Session>();same.Start(false,address,profile:profileA);
                Spin(a,same);
                Check(same.Me==null&&same.Failure?.Contains(Loc.Get("Net.ProfileOnline"))==true,"profile already online");
            }
            var volley=new Beast{Id=++host.World.NextId,Kind=BeastKind.Leviathan,Intent=Intent.Recover,
                Pos=new Vector3(0,0,12),Hp=122,MaxHp=470,
                Storm=new LeviathanStorm{Phase=3,Active=true,Clock=.95f,Serial=5}};
            host.World.Beasts.Add(volley);
            host.World.Incursion=50;
            using(var c2=Session.Build(Mode.Socket,build)){
                var b=c2.Resolve<Session>();b.Start(false,address,profile:profileB);
                Spin(a,b,120);
                Check(b.Me!=null&&a.World.Workers.Count==3&&WorldQuery.FindSite(b.World,beet.Id).Watered&&a.LocalId!=b.LocalId,"third player");
                Check(b.World.Objects.Single(o=>o.State is Windmill).State is Windmill {Turning:true,Angle:>0},"late guest sees mill");
                int hostMessages=0, firstMessages=0, secondMessages=0;
                host.Feedback=text=>{if(text=="broadcast")hostMessages++;};
                a.Feedback=text=>{if(text=="broadcast"||text=="private")firstMessages++;};
                b.Feedback=text=>{if(text=="broadcast"||text=="private")secondMessages++;};
                host.Clients.For(a.LocalId).ShowMessage("private");
                host.Clients.All.ShowMessage("broadcast");
                a.Clients.All.ShowMessage("not authoritative");
                Spin(a,b,8);
                Check(hostMessages==1 && firstMessages==2 && secondMessages==1,"direct and broadcast ClientRpc");
                var storm=WorldQuery.FindBeast(b.World,volley.Id).Storm;
                Check(storm.Active&&storm.Phase==3&&storm.Serial==5&&Mathf.Abs(storm.Clock-volley.Storm.Clock)<.25f,
                    "storm late join");
                Check(WorldQuery.Player(b.World,a.LocalId).Pack.Held.Id==ItemId.Sapling&&b.Me.Pack[ItemId.Boards]==0&&WorldQuery.Player(b.World,a.LocalId).Pack[ItemId.Boards]==2&&WorldQuery.FindSite(b.World,birch.Id).Cuts==1&&
                    b.World.Sites.Any(t=>t.Pos==plant&&t.Growth>0)&&WorldQuery.FindSite(b.World,pump.Id).Tank==WorldQuery.WaterCapacity-2&&
                    WorldQuery.FindSite(b.World,extra1.Id).Watered&&WorldQuery.FindSite(b.World,extra2.Id).Watered,
                    "late client production state "+WorldQuery.Player(b.World,a.LocalId).Pack.Held.Id+
                    " tank="+WorldQuery.FindSite(b.World,pump.Id).Tank+" dry="+b.World.Sites.Count(s=>s.Kind==SiteKind.Plot&&!s.Watered)+
                    " tree="+WorldQuery.FindSite(b.World,birch.Id).Cuts+" planted="+b.World.Sites.Any(t=>t.Pos==plant&&t.Growth>0));
                Spin(a,b,280);
                b.Do(PackInventory.StackMove(b.Me.Pack,b.Me.Pack.Find(ItemId.Axe),22));
                Spin(a,b,24);
                Check(b.Me.Pack[22].Id==ItemId.Axe&&a.Me.Pack[22].Empty,"separate guest cells");
            }
            Spin(a,null,180);
            Check(host.World.Workers.Count==2&&a.World.Workers.Count==2,"disconnect");
            Check(a.DeltaCount>50&&a.FullCount>=2,"keyframes");
            Check(host.World.Absent.Exists(entry=>entry.Pack[22].Id==ItemId.Axe),"departed guest retained");
            string farmFile=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try
            {
                FarmSave.Save(host.World,farmFile); // A is connected, B is offline
                using var restoredScope=Session.Build(Mode.Socket,build);
                var restored=restoredScope.Resolve<Session>();
                var next="127.0.0.1:"+rng.Next(42112,48000);
                restored.Start(true,next,FarmSave.Load(farmFile));
                using var first=Session.Build(Mode.Socket,build);
                using var second=Session.Build(Mode.Socket,build);
                var returnB=first.Resolve<Session>();
                var returnA=second.Resolve<Session>();
                returnB.Start(false,next,profile:profileB);
                Advance(restored,returnB,dt:.02f);
                returnA.Start(false,next,profile:profileA);
                Advance(restored,returnB,returnA,dt:.02f);
                Check(restored.World.Objects.Single(o=>o.State is Windmill).Id==host.World.Objects.Single(o=>o.State is Windmill).Id&&
                    returnA.World.Objects.Single(o=>o.State is Windmill).State is Windmill {Turning:true}&&
                    returnB.World.Objects.Single(o=>o.State is Windmill).State is Windmill {Turning:true},"mill preserved on restart");
                Check(returnA.Me!=null&&returnB.Me!=null&&returnA.LocalId!=a.LocalId&&
                    returnA.Me.Pack.Held.Id==ItemId.Sapling&&returnA.Me.Pack[23]==new ItemStack(ItemId.Sapling,2)&&returnA.Me.Pack[ItemId.Boards]==2&&
                    returnB.Me.Pack[22].Id==ItemId.Axe&&returnB.Me.Pack[23].Empty&&restored.World.Absent.Count==0,
                    "TCP profile recovery after restart");
            }
            finally{File.Delete(farmFile);}
            Debug.Log($"Vysota tests OK | save + reload | entity replication | 3 peers TCP | {a.FullCount} full, {a.DeltaCount} deltas | {host.Sent} B incl. headers");
        }
    }
}
