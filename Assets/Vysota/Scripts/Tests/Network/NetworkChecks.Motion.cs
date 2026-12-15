using Vysota.Net;
using VContainer;
using UnityEngine;

namespace Vysota
{
    public static partial class NetworkChecks
    {
        static void CheckFootboards()
        {
            var w=Farm.Create(184);
            var a=Farm.Join(w,1,"A");
            var b=Farm.Join(w,2,"B");
            var c=Farm.Join(w,3,"C");
            var grab=InteractionChecks.Grab(w,1);
            Check(!FarmCommands.Preview(w,a.Id,grab),"can't hitch from base");
            foreach(var p in w.Workers){
                p.Pos=TrainRiders.Footboard(RailTrajectory.Platform,(int)p.Id)+new Vector3(0,-.74f,-2.61f);
                FarmCommands.Apply(w,p.Id,InteractionChecks.Grab(w,(int)p.Id));
                Check(p.RailSeat==(int)p.Id,"occupy footboard");
            }
            FarmCommands.Apply(w,b.Id,FarmObject.Input(b));
            Check(b.RailSeat==0 && b.Pos.z<15,"platform exit");
            b.Pos=TrainRiders.Footboard(RailTrajectory.Platform,4)+new Vector3(0,-.74f,-2.61f);
            FarmCommands.Apply(w,b.Id,InteractionChecks.Grab(w,4));
            Check(b.RailSeat==4,"fourth handhold");
            FarmCommands.Apply(w,b.Id,FarmObject.Input(b));
            b.Pos=TrainRiders.Footboard(RailTrajectory.Platform,2)+new Vector3(0,-.74f,-2.61f);
            FarmCommands.Apply(w,b.Id,InteractionChecks.Grab(w,2));
            var send=FarmObject.Input(b,RailwayStation.Send);
            Check(!FarmCommands.Preview(w,b.Id,send),"missing crops");
            a.Pack.SetStock(ItemId.Rye,4);a.Pack.SetStock(ItemId.Beet,2);
            FarmCommands.Apply(w,a.Id,FarmObject.Input(a,RailwayStation.Send));
            Check(w.Orders==1&&w.Dispatch>0,"dispatch from train");
            Farm.Tick(w,2.2f);
            Check((a.Pos-TrainRiders.Footboard(RailTrajectory.At(2.2f).x,1)).sqrMagnitude<.0001f,"attached to moving car");
            FarmCommands.Apply(w,b.Id,FarmObject.Input(b));
            Check(b.RailSeat==0,"jump off departing train");
            Farm.Tick(w,3);
            Check(!FarmCommands.Preview(w,a.Id,FarmObject.Input(a))&&!FarmCommands.Preview(w,b.Id,grab),"past platform");
            Farm.Tick(w,(TrainRiders.ReleaseAt(1)+TrainRiders.ReleaseAt(3))*.5f-5.2f);
            Check(a.FallTime>0&&c.FallTime==0&&a.Pos.x>TrainRiders.RimX,"staggered release at expanded rim");
            Farm.Tick(w,5);
            var save=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(save.Workers[0].FallTime>5,"fall replicated");
            CrewActions.ResetCrew(save);
            Check(save.Workers[0].Pos==new Vector3(0,0,-4)&&save.Workers[0].RailSeat==0,"resume at base");
            Farm.Tick(w,9);
            Check(a.RailSeat==0&&c.RailSeat==0&&a.Pos==new Vector3(0,0,-4)&&a.Hp==100&&a.HurtCd>0&&
                  c.Pos==a.Pos&&w.Dispatch>0,"recover riders only");
            Debug.Log("Vysota train OK | 4 handles | jump off | staggered release | reload | recovery");
        }

        static void CheckRailMotion()
        {
            foreach(int fps in new[]{30,60,144})
            foreach(float join in new[]{0,4.5f,23f,36.25f,44}){
                var model=new RailMotion();
                int count=0;
                float worst=0,err=0,dt=1f/fps;
                float sample=join,next=join;
                model.Tick(5,WorldQuery.TrainDuration-join,0,false);
                Check((model.Position-RailTrajectory.At(join)).sqrMagnitude<.0001f,"late train join");
                Vector3 last=model.Position;
                for(float now=join+dt;now<WorldQuery.TrainDuration+1;now+=dt){
                    // Bursty reception, a lost half second on both visible approaches.
                    bool missing=(now>6&&now<6.5f)||(now>39&&now<39.5f);
                    if(now>=next&&!missing){
                        sample=Mathf.Min(now,WorldQuery.TrainDuration);
                        next=now+1f/12+.043f*Mathf.Sin(now*13);
                    }
                    model.Tick(5,WorldQuery.TrainDuration-sample,dt,false);
                    Vector3 at=model.Position;
                    float v=(at-last).magnitude/dt;
                    Check(v<113,"no wrap jump");
                    if((now<15.95f||now>32.05f)&&now<47.97f){
                        Check(at.x>=last.x-.0001f,"no reversal");
                        if(now>join+.025f&&Mathf.Abs(now-48)>.1f)Check(at.x>last.x,"stuck client train");
                        worst=Mathf.Max(worst,v);
                        err=Mathf.Max(err,(at-RailTrajectory.At(now)).magnitude);
                        count++;
                    }
                    last=at;
                }
                Check(worst<33&&err<.12f&&Vector3.Distance(model.Position,RailTrajectory.At(48))<.001f,$"rail drift fps={fps} join={join} peak={worst} error={err}");
                if(join==0)Debug.Log($"Vysota rail {fps} fps | {count} visible samples | peak {worst:F2} m/s | max error {err:F4} m");
            }
        }
        static void CheckSkyRecovery()
        {
            var world=Farm.Create(431);
            var p=Farm.Join(world,1,"Host");p.Pos=SkyFishing.AirPad;
            var q=Farm.Join(world,2,"Guest");q.Pos=SkyFishing.AirPad;
            Farm.Tick(world,WorldQuery.NightAt+.01f);
            FarmCommands.Apply(world,1,Requests.Flight(0, default));
            FarmCommands.Apply(world,2,Requests.Passenger(0));
            Check(q.Passenger && p.Flying,"two seats");
            p.Pos=q.Pos=Vector3.up*17;
            FarmCommands.Apply(world,2,Requests.Cast(1));
            FarmCommands.Apply(world,2,Requests.Reel(true));
            Farm.Tick(world,3.75f);
            Check(q.Hook==0&&q.Landed==0&&SkyFishing.InSky(world,1),"giant snaps line without consuming fish");
            FarmCommands.Apply(world,2,Requests.Cast(1));
            Farm.Leave(world,2);
            Check(SkyFishing.Angler(world,1)==null,"disconnected line");
            FarmCommands.Apply(world,1,Requests.Cast(1));
            Check(p.Hook==1,"rebind line");
            p.Pack.Tier=2;p.Pack.SetStock(ItemId.Spark,4);world.Tamed=3;
            var copy=Wire.Decode<WorldState>(Wire.Encode(world));
            using var session=Session.Build(Mode.Solo);
            var game=session.Resolve<Session>();game.Start(true,"",copy);
            Check(!game.Me.Flying&&game.Me.Pos.y==0&&game.Me.Hook==0&&game.Me.Pack.Tier==2&&game.Me.Pack[ItemId.Spark]==4&&game.World.Tamed==3,"dock and contents");
            Farm.Tick(world,WorldQuery.DayLength-world.Time+.01f);
            Check(!SkyFishing.InSky(world,1)&&p.Hook==0&&world.Caught==0&&p.Flying,"dawn clears lines without ejecting");
            Debug.Log("Vysota sky recovery OK | break | disconnect | dock | dawn");
        }
    }
}
