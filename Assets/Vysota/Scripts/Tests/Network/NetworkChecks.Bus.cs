using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using VContainer;

namespace Vysota
{
    public static partial class NetworkChecks
    {
        static void Bus()
        {
            var full=Farm.Create(71);
            var foreman=Farm.Join(full,1,"Foreman");
            BusTrip.Arrive(full,foreman);
            for(ulong id=2;id<=8;id++)BusTrip.Arrive(full,Farm.Join(full,id,"Passenger"));
            FarmLayout.CheckWorld(full);
            Check(full.BusRuns.Single().Passengers==8&&full.Workers.All(p=>p.OnBus)&&
                full.Workers.Select(p=>p.ActivitySlot).Distinct().Count()==8,"all seats");
            Farm.Tick(full,24);
            Check(full.BusRuns.Count==0&&full.Workers.All(p=>!p.OnBus&&IslandPlots.IslandAt(p.Pos)==0&&
                full.Workers.All(q=>p==q||Vector3.Distance(p.Pos,q.Pos)>.74f)),"eight disembark together");
            var landed=foreman.Pos;
            Farm.Leave(full,2);
            var replacement=Farm.Join(full,9,"New guest");
            BusTrip.Arrive(full,replacement);
            BusTrip.Depart(full,replacement);
            Farm.Leave(full,replacement.Id);
            Check(full.BusRuns.Count==0&&foreman.Pos==landed,"empty run cancelled");
            var nearTractor=Farm.Join(full,10,"Guest");
            nearTractor.Pos=Farm.Spawn+Vector3.right*2.55f;
            BusTrip.Depart(full,nearTractor);
            var stop=BusTrip.Active(full);
            var tractor=Quaternion.Inverse(stop.Heading)*(full.Tractor.Pos-stop.Park);
            Check(Mathf.Abs(tractor.z)>6.28f||Mathf.Abs(tractor.x)>3.28f&&Mathf.Abs(tractor.z)>2.51f,
                "leave the tractor clear of the door");
            const string profile="234792ba9a0640c898aab02776d5ca97";
            var state=Farm.Create(17);
            var build=LayoutIdentity.For(state.Layout);
            string address="127.0.0.1:"+UnityEngine.Random.Range(40200,48100);
            using var hostScope=Session.Build(Mode.Socket,build);
            using var first=Session.Build(Mode.Socket,build);
            using var second=Session.Build(Mode.Socket,build);
            var host=hostScope.Resolve<Session>();
            var a=first.Resolve<Session>();
            var b=second.Resolve<Session>();
            host.Start(true,address,state);
            Check(host.Me.OnBus&&state.BusRuns.Single().Passengers==1,"host on first run");
            a.Start(false,address,profile:profile);
            Advance(host,a,ticks:36);
            var run=BusTrip.Active(state);
            var worker=WorldQuery.Player(state,a.LocalId);
            Check(run!=null&&worker.OnBus&&a.Me.OnBus&&!run.Pickup&&!RescueLines.Catchable(worker),"board");
            var held=a.Me.Pack.ActiveSlot;
            a.Me.Yaw=42;
            a.Me.Pos=Vector3.one*123;
            a.Do(PackInventory.Select((held+1)%Inventory.Hotbar));
            Advance(host,a,ticks:12);
            Check(Mathf.Abs(worker.Yaw-42)<.02f&&worker.Pack.ActiveSlot==held&&
                (worker.Pos-run.Rider(worker,run.Elapsed).Position).sqrMagnitude<.001f&&
                (a.Me.Pos-Vector3.one*123).magnitude>1,"look, deny passenger movement and actions");
            b.Start(false,address,profile:Guid.NewGuid().ToString("N"));
            Advance(host,a,b,21);
            var shared=WorldQuery.Player(b.World,a.LocalId);
            Check(shared.OnBus&&shared.OwnerId==b.Me.OwnerId&&shared.ActivitySlot!=b.Me.ActivitySlot&&
                state.BusRuns.Count==1&&b.World.BusRuns[0].Id==run.Id&&run.Passengers==3&&
                WorldQuery.Player(b.World,host.LocalId).OnBus,"host and two seats, late join");
            Check(run.Door(run.Landing)==0&&run.Door(run.Landing+1)==1&&run.Door(run.Takeoff)==0,"door sequence");
            var hover=run.Vehicle(Mathf.Lerp(run.Takeoff,run.Duration,BusTrip.VerticalPhase)).position-run.Park;
            var descent=run.Vehicle(run.Landing*(1-BusTrip.VerticalPhase)).position-run.Park;
            Check(hover.y>2.8f&&Vector3.ProjectOnPlane(hover,Vector3.up).magnitude<.001f&&
                Vector3.Distance(hover,descent)<.001f&&run.Vehicle(run.Close).position==run.Park,"vertical clearance");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try
            {
                FarmSave.Save(state,path);
                var copy=FarmSave.Load(path);
                Check(copy.BusRuns.Count==1&&copy.Workers[1].OnBus,"save during approach");
                var solo=new Session(null,build);
                solo.Start(true,"",copy,resume:true);
                Check(!solo.Me.OnBus&&solo.Me.Pos==Farm.Spawn&&copy.BusRuns.Count==0&&copy.Workers.Count==1&&copy.Absent.Count==2,
                    "no stale rides after reload");
            }
            finally{File.Delete(path);}
            Advance(host,a,b,120,.1f);
            Check(!host.Me.OnBus&&!a.Me.OnBus&&!b.Me.OnBus&&!worker.OnBus&&a.Me.Pos.y<.01f&&
                Vector3.Distance(a.Me.Pos,b.Me.Pos)>.7f,"long frames, distinct exits");
            var at=new Vector3(2,0,-6);
            a.Me.Pos=at;
            a.Rpc.Skin(1);
            Advance(host,a,b,18);
            Check(worker.Fan&&(worker.Pos-at).magnitude<.02f,"walk after exit");
            first.Dispose();
            Advance(host,b,ticks:45);
            var pickup=state.BusRuns.Single(t=>t.Pickup);
            Check(state.Workers.Count==2&&state.Absent.Count==1&&pickup.Fan&&
                pickup.Stop==BusPier.Stop&&pickup.Park==run.Park&&pickup.Stop!=at&&b.World.BusRuns.Any(t=>t.Id==pickup.Id&&t.Profile==null),
                "stand-in on pier, no live worker or leaked profile");
            Advance(host,b,ticks:76,dt:.1f);
            Check(BusTrip.Active(state)==pickup&&pickup.Door(pickup.Elapsed)>.99f,"guards out");
            using var third=Session.Build(Mode.Socket,build);
            var c=third.Resolve<Session>();
            c.Start(false,address,profile:Guid.NewGuid().ToString("N"));
            Advance(host,b,c,7);
            Check(BusTrip.Active(c.World).Id==pickup.Id&&c.Me.OnBus&&c.World.BusRuns.Count==2,
                "late observer reconstructs pickup");
            using var back=Session.Build(Mode.Socket,build);
            var rejoined=back.Resolve<Session>();
            rejoined.Start(false,address,profile:profile);
            Advance(host,b,rejoined,16);
            Check(rejoined.LocalId!=a.LocalId&&rejoined.Me.OnBus&&!state.BusRuns.Any(t=>t.Pickup)&&
                state.Absent.Count==0&&state.BusRuns.Count==1,"reconnect cancels double");
            third.Dispose();
            Advance(host,b,rejoined,17);
            Check(!state.BusRuns.Any(t=>t.Pickup)&&state.Absent.Count==1,"lost in transit");
            Advance(host,b,rejoined,170,.1f);
            Check(!rejoined.Me.OnBus&&state.BusRuns.Count==0,"queue drains");
            back.Dispose();
            Advance(host,b,ticks:36);
            Check(BusTrip.Active(b.World)?.Pickup==true,"second pickup");
            Advance(host,b,ticks:180,dt:.1f);
            Check(b.World.BusRuns.Count==0&&state.BusRuns.Count==0&&b.World.Workers.Count==2,"pickup cleanup");
        }
    }
}
