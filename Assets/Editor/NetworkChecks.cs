using System;
using System.IO;
using System.Threading;
using System.Linq;
using Vysota.Net;
using VContainer;
using UnityEditor;
using UnityEngine;

namespace Vysota
{
    public static class NetworkChecks
    {
        static void Check(bool b,string text){if(!b)throw new Exception("Vysota: "+text);}
        public static void Local()
        {
            InterfaceChecks.Run();
            RulesChecks.Run();
            FarmChecks.Run();
            TractorChecks.Run();
            PackChecks.Run();
            IslandChecks.Run();
            ShiftChecks.Run();
            WinterChecks.Run();
            StormChecks.Run();
            GroveChecks.Run();
            WorkshopChecks.Run();
            TankChecks.Run();
            FieldModelChecks.Run();
            TuningChecks.Run();
            HatcheryChecks.Run();
        }
        [MenuItem("Vysota/Check network, serialization and saves")]
        public static void Run()
        {
            Local();
            var rng=new System.Random(5);
            byte[] last=Array.Empty<byte>();
            for(int i=0;i<100;i++){
                var data=new byte[rng.Next(70000,170000)];rng.NextBytes(data);
                if(i%3==0)Array.Copy(last,data,Math.Min(last.Length,data.Length)/2);
                Check(data.SequenceEqual(Delta.Merge(last,Delta.Diff(last,data))),"patch "+i);
                last=data;
            }
            var state=Farm.Create(941);
            const ulong uid=76561198765432101;
            var keeper=Farm.Join(state,uid,"Квант");
            state.Day=22;state.Money=1600;state.Wood=8;state.Iron=4;
            state.Tamed=1;state.SmallFish=1;
            keeper.Pos=new Vector3(0,0,5);
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.BuildPen,Target=1,Point=new Vector3(0,0,9)});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Stock,Target=1});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.BuyIsland,Target=1});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Recall,Count=1,Target=1});
            FarmCommands.Apply(state,uid,CarParts.Command(1,CarParts.Neon,2));
            FishBreeding.HatcheryTick(state,WorldQuery.DayLength*2);
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.FeedRoe});
            state.Workshop.Sprinklers=1;
            keeper.Pos=new Vector3(0,0,-4);
            FarmCommands.Apply(state,uid,new FarmCommand{Point=new Vector3(0,0,-1.5f),Tool=Tool.Sprinkler});
            var pump=state.Sites.First(x=>x.Kind==SiteKind.Sprinkler);
            FarmCommands.Apply(state,uid,new FarmCommand{Target=pump.Id});
            keeper.Water=WorldQuery.WaterCapacity;
            keeper.Pos=CrewActions.Bench(1);
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Sit,Target=1});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Slide,Target=1});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Skin,Target=1});
            FarmCommands.Apply(state,uid,new FarmCommand{Action=Verb.Voice,Target=1});
            Check(keeper.Speaking&&keeper.SlideLeft>0,"temporary pose");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try{
                FarmSave.Save(state,path);FarmSave.Save(state,path);
                var read=FarmSave.Load(path);
                Check(read.Workers[0].Id==uid&&Wire.Encode(read).SequenceEqual(Wire.Encode(state)),"save");
                Check(WorldQuery.FindSite(read,pump.Id).Tank==WorldQuery.WaterCapacity&&read.Workshop.Home.All(id=>WorldQuery.FindSite(read,id).Kind==SiteKind.Workbench),"farm machinery save");
                CrewActions.ResetCrew(read);
                Check(!read.Workers[0].Speaking&&read.Workers[0].Seat==0&&read.Workers[0].SlideLeft==0,"clear pose on load");
                Check(read.Cars[0].BaseIsland==1&&read.Cars[0].Style.Current(CarParts.Neon)==2&&
                    WorldSeasons.SeasonIndex(read)==3&&read.Nursery.Pens.Count==1&&read.Nursery.Rank==1&&
                    FishBreeding.CountPets(read,MountKind.Spark)==2&&read.Nursery.Roe==3,"winter farm persistence");
                File.WriteAllBytes(path,new byte[37]);
                try{FarmSave.Load(path);throw new Exception("corrupt save accepted");}catch(InvalidDataException){}
            }finally{File.Delete(path);File.Delete(path+".bak");}
            CheckSkyRecovery();
            CheckRailMotion();
            CheckFootboards();
            string address="127.0.0.1:"+rng.Next(31001,42111);
            using var server=Session.Build(Mode.Socket);
            var host=server.Resolve<Session>();
            host.Start(true,address,state);
            // Return from the photo bench to the plot before testing the host's watering command.
            host.Me.Pos=host.World.Sites[2].Pos;
            host.Do(new FarmCommand{Target=3});
            host.Tick(.02f);
            void Spin(Session client,Session second=null,int n=80){
                for(int i=0;i<n;i++){
                    host.Tick(.03f);client.Tick(.03f);second?.Tick(.03f);
                    Thread.Sleep(1);
                }
            }
            void Reject(BuildIdentity identity,string message)
            {
                int count=host.World.Workers.Count;
                using var scope=Session.Build(Mode.Socket,identity);
                var guest=scope.Resolve<Session>();guest.Start(false,address);
                Spin(guest);
                Check(guest.Failure?.Contains(message)==true && guest.Me==null && host.World.Workers.Count==count,"join rejection "+message);
            }
            Reject(new BuildIdentity(Application.version+"-other",GameRules.Current.Hash),"Версии игры");
            Reject(new BuildIdentity(Application.version,new string('0',64)),"правила");
            using var c1=Session.Build(Mode.Socket);
            var a=c1.Resolve<Session>();a.Start(false,address);Spin(a);
            Check(a.Me!=null&&a.World.Workers.Count==2&&a.World.Sites[2].Watered,"late join");
            Check(a.World.Cars[0].Style.Current(CarParts.Neon)==2&&a.World.Nursery.Roe==3&&
                a.World.Cars[0].BaseIsland==1&&a.World.Nursery.Rank==1,"late join winter state");
            a.Me.Pos=new Vector3(2.2f,0,-1.35f);
            a.Do(new FarmCommand{Target=5});
            Spin(a);
            Check(host.World.Sites[4].Watered&&a.World.Sites[4].Watered,"client command");
            Check(Vector3.Distance(WorldQuery.Player(host.World,a.LocalId).Pos,a.Me.Pos)<.02f,"pose");
            // Drive new verbs over the real TCP transport. Verify the next peer
            // can reconstruct a half-cut tree, planted sapling and an in-flight pattern.
            void Visit(Vector3 at,FarmCommand action){
                a.Me.Pos=at;Spin(a,null,9);
                a.Do(action);Spin(a,null,15);
            }
            var table=WorldQuery.FindSite(host.World,host.World.Workshop.Home[0]);
            Visit(table.Pos+Vector3.back,new FarmCommand{Action=Verb.Produce,Target=table.Id,Count=1});
            var birch=host.World.Sites.First(x=>x.Kind==SiteKind.Tree&&x.Pos==Forestry.MeadowBirch);
            Visit(birch.Pos+Vector3.back*2,new FarmCommand{Action=Verb.ChopTree,Target=birch.Id});
            Vector3 plant=new(-7.13f,0,7.38f);
            Visit(plant+Vector3.back*2,new FarmCommand{Action=Verb.PlantTree,Point=plant});
            Check(birch.Cuts==1&&a.World.Workshop.Boards==2&&a.World.Sites.Any(t=>t.Pos==plant),"guest craft and forestry");
            var volley=new Beast{Id=++host.World.NextId,Kind=BeastKind.Leviathan,Intent=Intent.Recover,
                Pos=new Vector3(0,0,12),Hp=122,MaxHp=470,
                Storm=new LeviathanStorm{Phase=3,Active=true,Clock=.95f,Serial=5}};
            host.World.Beasts.Add(volley);
            host.World.Incursion=50;
            using(var c2=Session.Build(Mode.Socket)){
                var b=c2.Resolve<Session>();b.Start(false,address);
                Spin(a,b,120);
                Check(b.Me!=null&&a.World.Workers.Count==3&&b.World.Sites[4].Watered&&a.LocalId!=b.LocalId,"third player");
                var storm=WorldQuery.FindBeast(b.World,volley.Id).Storm;
                Check(storm.Active&&storm.Phase==3&&storm.Serial==5&&Mathf.Abs(storm.Clock-volley.Storm.Clock)<.25f,
                    "storm late join");
                Check(b.World.Workshop.Boards==2&&WorldQuery.FindSite(b.World,birch.Id).Cuts==1&&
                    b.World.Sites.Any(t=>t.Pos==plant&&t.Growth>0)&&WorldQuery.FindSite(b.World,pump.Id).Tank==4,
                    "late client production state");
            }
            Spin(a,null,180);
            Check(host.World.Workers.Count==2&&a.World.Workers.Count==2,"disconnect");
            Check(a.DeltaCount>50&&a.FullCount>=2,"keyframes");
            Debug.Log($"Vysota tests OK | save + corruption | 100 delta cases | 3 peers TCP | {a.FullCount} full, {a.DeltaCount} deltas | {host.Sent} B incl. headers");
        }
        static void CheckFootboards()
        {
            var w=Farm.Create(184);
            var a=Farm.Join(w,1,"A");
            var b=Farm.Join(w,2,"B");
            var c=Farm.Join(w,3,"C");
            var grab=new FarmCommand{Action=Verb.Rail};
            Check(!FarmCommands.Preview(w,a.Id,grab),"can't hitch from base");
            foreach(var p in w.Workers){
                p.Pos=TrainRiders.Footboard(RailTrajectory.Platform,(int)p.Id)+new Vector3(0,-.74f,-2.61f);
                FarmCommands.Apply(w,p.Id,grab);
                Check(p.RailSeat==(int)p.Id,"occupy footboard");
            }
            FarmCommands.Apply(w,b.Id,grab);
            Check(b.RailSeat==0 && b.Pos.z<15,"platform exit");
            b.Pos=TrainRiders.Footboard(RailTrajectory.Platform,4)+new Vector3(0,-.74f,-2.61f);
            FarmCommands.Apply(w,b.Id,grab);
            Check(b.RailSeat==4,"fourth handhold");
            FarmCommands.Apply(w,b.Id,grab);
            b.Pos=TrainRiders.Footboard(RailTrajectory.Platform,2)+new Vector3(0,-.74f,-2.61f);
            FarmCommands.Apply(w,b.Id,grab);
            var send=new FarmCommand{Action=Verb.Use};
            Check(!FarmCommands.Preview(w,b.Id,send),"missing crops");
            w.Harvest[0]=4;w.Harvest[1]=2;
            FarmCommands.Apply(w,a.Id,send);
            Check(w.Orders==1&&w.Dispatch>0,"dispatch from train");
            Farm.Tick(w,2.2f);
            Check((a.Pos-TrainRiders.Footboard(RailTrajectory.At(2.2f).x,1)).sqrMagnitude<.0001f,"attached to moving car");
            FarmCommands.Apply(w,b.Id,grab);
            Check(b.RailSeat==0,"jump off departing train");
            Farm.Tick(w,3);
            Check(!FarmCommands.Preview(w,a.Id,grab)&&!FarmCommands.Preview(w,b.Id,grab),"past platform");
            Farm.Tick(w,1);
            Check(a.FallTime>0&&c.FallTime==0&&a.Pos.x>32,"staggered release");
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
            var p=Farm.Join(world,1,"Хозяин");p.Pos=SkyFishing.AirPad;
            var q=Farm.Join(world,2,"Гость");q.Pos=SkyFishing.AirPad;
            Farm.Tick(world,WorldQuery.NightAt+.01f);
            FarmCommands.Apply(world,1,new FarmCommand{Action=Verb.Flight});
            FarmCommands.Apply(world,2,new FarmCommand{Action=Verb.Passenger});
            Check(q.Passenger && p.Flying,"two seats");
            p.Pos=q.Pos=Vector3.up*17;
            FarmCommands.Apply(world,2,new FarmCommand{Action=Verb.Cast,Target=1});
            FarmCommands.Apply(world,2,new FarmCommand{Action=Verb.Reel,Target=1});
            Farm.Tick(world,3.75f);
            Check(q.Hook==0&&q.Landed==0&&SkyFishing.InSky(world,1),"giant snaps line without consuming fish");
            FarmCommands.Apply(world,2,new FarmCommand{Action=Verb.Cast,Target=1});
            Farm.Leave(world,2);
            Check(SkyFishing.Angler(world,1)==null,"disconnected line");
            FarmCommands.Apply(world,1,new FarmCommand{Action=Verb.Cast,Target=1});
            Check(p.Hook==1,"rebind line");
            world.PackLevel=2;world.SmallFish=4;world.Tamed=3;
            var copy=Wire.Decode<WorldState>(Wire.Encode(world));
            using var session=Session.Build(Mode.Solo);
            var game=session.Resolve<Session>();game.Start(true,"",copy);
            Check(!game.Me.Flying&&game.Me.Pos.y==0&&game.Me.Hook==0&&game.World.PackLevel==2&&game.World.SmallFish==4&&game.World.Tamed==3,"dock and contents");
            Farm.Tick(world,WorldQuery.DayLength-world.Time+.01f);
            Check(!SkyFishing.InSky(world,1)&&p.Hook==0&&world.Caught==0&&p.Flying,"dawn clears lines without ejecting");
            Debug.Log("Vysota sky recovery OK | break | disconnect | dock | dawn");
        }
    }
}
