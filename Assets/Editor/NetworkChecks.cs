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
        [MenuItem("Vysota/Check network, serialization and saves")]
        public static void Run()
        {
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
            TuningChecks.Run();
            HatcheryChecks.Run();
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
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.BuildPen,Target=1,Point=new Vector3(0,0,9)});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Stock,Target=1});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.BuyIsland,Target=1});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Recall,Count=1,Target=1});
            Farm.Apply(state,uid,CarParts.Command(1,CarParts.Neon,2));
            Farm.HatcheryTick(state,Farm.DayLength*2);
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.FeedRoe});
            state.Workshop.Sprinklers=1;
            keeper.Pos=new Vector3(0,0,-4);
            Farm.Apply(state,uid,new FarmCommand{Point=new Vector3(0,0,-1.5f),Tool=Tool.Sprinkler});
            var pump=state.Sites.First(x=>x.Kind==SiteKind.Sprinkler);
            Farm.Apply(state,uid,new FarmCommand{Target=pump.Id});
            keeper.Water=Farm.WaterCapacity;
            keeper.Pos=Farm.Bench(1);
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Sit,Target=1});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Slide,Target=1});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Skin,Target=1});
            Farm.Apply(state,uid,new FarmCommand{Action=Verb.Voice,Target=1});
            Check(keeper.Speaking&&keeper.SlideLeft>0,"temporary pose");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try{
                FarmSave.Save(state,path);FarmSave.Save(state,path);
                var read=FarmSave.Load(path);
                Check(read.Workers[0].Id==uid&&Wire.Encode(read).SequenceEqual(Wire.Encode(state)),"save");
                Check(Farm.FindSite(read,pump.Id).Tank==Farm.WaterCapacity&&read.Workshop.Home.All(id=>Farm.FindSite(read,id).Kind==SiteKind.Workbench),"farm machinery save");
                Farm.ResetCrew(read);
                Check(!read.Workers[0].Speaking&&read.Workers[0].Seat==0&&read.Workers[0].SlideLeft==0,"clear pose on load");
                Check(read.Cars[0].BaseIsland==1&&read.Cars[0].Style.Current(CarParts.Neon)==2&&
                    Farm.SeasonIndex(read)==3&&read.Nursery.Pens.Count==1&&read.Nursery.Rank==1&&
                    Farm.CountPets(read,MountKind.Spark)==2&&read.Nursery.Roe==3,"winter farm persistence");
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
            using var c1=Session.Build(Mode.Socket);
            var a=c1.Resolve<Session>();a.Start(false,address);Spin(a);
            Check(a.Me!=null&&a.World.Workers.Count==2&&a.World.Sites[2].Watered,"late join");
            Check(a.World.Cars[0].Style.Current(CarParts.Neon)==2&&a.World.Nursery.Roe==3&&
                a.World.Cars[0].BaseIsland==1&&a.World.Nursery.Rank==1,"late join winter state");
            a.Me.Pos=new Vector3(2.2f,0,-1.35f);
            a.Do(new FarmCommand{Target=5});
            Spin(a);
            Check(host.World.Sites[4].Watered&&a.World.Sites[4].Watered,"client command");
            Check(Vector3.Distance(Farm.Player(host.World,a.LocalId).Pos,a.Me.Pos)<.02f,"pose");
            // Drive new verbs over the real TCP transport. Verify the next peer
            // can reconstruct a half-cut tree, planted sapling and an in-flight pattern.
            void Visit(Vector3 at,FarmCommand action){
                a.Me.Pos=at;Spin(a,null,9);
                a.Do(action);Spin(a,null,15);
            }
            var table=Farm.FindSite(host.World,host.World.Workshop.Home[0]);
            Visit(table.Pos+Vector3.back,new FarmCommand{Action=Verb.Produce,Target=table.Id,Count=1});
            var birch=host.World.Sites.First(x=>x.Kind==SiteKind.Tree&&x.Pos==Farm.MeadowBirch);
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
                var storm=Farm.FindBeast(b.World,volley.Id).Storm;
                Check(storm.Active&&storm.Phase==3&&storm.Serial==5&&Mathf.Abs(storm.Clock-volley.Storm.Clock)<.25f,
                    "storm late join");
                Check(b.World.Workshop.Boards==2&&Farm.FindSite(b.World,birch.Id).Cuts==1&&
                    b.World.Sites.Any(t=>t.Pos==plant&&t.Growth>0)&&Farm.FindSite(b.World,pump.Id).Tank==4,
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
            var d=Farm.Join(w,4,"D");
            var grab=new FarmCommand{Action=Verb.Rail};
            Check(!Farm.Preview(w,a.Id,grab),"can't hitch from base");
            foreach(var p in w.Workers){
                p.Pos=Farm.Footboard(RailMotion.Platform,(int)p.Id)+new Vector3(0,-.74f,-2.61f);
                Farm.Apply(w,p.Id,grab);
                Check(p.RailSeat==(int)p.Id,"occupy footboard");
            }
            var observer=Farm.Join(w,5,"E");
            observer.Pos=new Vector3(-1.9f,0,16.3f);
            Check(!Farm.Preview(w,observer.Id,grab),"duplicate handhold");
            Farm.Apply(w,d.Id,grab);
            Check(d.RailSeat==0&&d.Pos.z<15,"platform exit");
            var send=new FarmCommand{Action=Verb.Use};
            Check(!Farm.Preview(w,b.Id,send),"missing crops");
            w.Harvest[0]=4;w.Harvest[1]=2;
            Farm.Apply(w,a.Id,send);
            Check(w.Orders==1&&w.Dispatch>0,"dispatch from train");
            Farm.Tick(w,2.2f);
            Check((a.Pos-Farm.Footboard(RailMotion.At(2.2f).x,1)).sqrMagnitude<.0001f,"attached to moving car");
            Farm.Apply(w,b.Id,grab);
            Check(b.RailSeat==0,"jump off departing train");
            Farm.Tick(w,3);
            Check(!Farm.Preview(w,a.Id,grab)&&!Farm.Preview(w,b.Id,grab),"past platform");
            Farm.Tick(w,1);
            Check(a.FallTime>0&&c.FallTime==0&&a.Pos.x>32,"staggered release");
            Farm.Tick(w,5);
            var save=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(save.Workers[0].FallTime>5,"fall replicated");
            Farm.ResetCrew(save);
            Check(save.Workers[0].Pos==new Vector3(0,0,-4)&&save.Workers[0].RailSeat==0,"resume at base");
            Farm.Tick(w,9);
            Check(a.RailSeat==0&&c.RailSeat==0&&a.Pos==new Vector3(0,0,-4)&&a.Hp==100&&a.HurtCd>0&&
                  c.Pos==a.Pos&&observer.Pos.z==16.3f&&w.Dispatch>0,"recover riders only");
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
                model.Tick(5,Farm.TrainDuration-join,0,false);
                Check((model.Position-RailMotion.At(join)).sqrMagnitude<.0001f,"late train join");
                Vector3 last=model.Position;
                for(float now=join+dt;now<Farm.TrainDuration+1;now+=dt){
                    // Bursty reception, a lost half second on both visible approaches.
                    bool missing=(now>6&&now<6.5f)||(now>39&&now<39.5f);
                    if(now>=next&&!missing){
                        sample=Mathf.Min(now,Farm.TrainDuration);
                        next=now+1f/12+.043f*Mathf.Sin(now*13);
                    }
                    model.Tick(5,Farm.TrainDuration-sample,dt,false);
                    Vector3 at=model.Position;
                    float v=(at-last).magnitude/dt;
                    Check(v<113,"no wrap jump");
                    if((now<15.95f||now>32.05f)&&now<47.97f){
                        Check(at.x>=last.x-.0001f,"no reversal");
                        if(now>join+.025f&&Mathf.Abs(now-48)>.1f)Check(at.x>last.x,"stuck client train");
                        worst=Mathf.Max(worst,v);
                        err=Mathf.Max(err,(at-RailMotion.At(now)).magnitude);
                        count++;
                    }
                    last=at;
                }
                Check(worst<33&&err<.12f&&Vector3.Distance(model.Position,RailMotion.At(48))<.001f,$"rail drift fps={fps} join={join} peak={worst} error={err}");
                if(join==0)Debug.Log($"Vysota rail {fps} fps | {count} visible samples | peak {worst:F2} m/s | max error {err:F4} m");
            }
        }
        static void CheckSkyRecovery()
        {
            var world=Farm.Create(431);
            var p=Farm.Join(world,1,"Хозяин");p.Pos=Farm.AirPad;
            var q=Farm.Join(world,2,"Гость");q.Pos=Farm.AirPad;
            Farm.Tick(world,Farm.NightAt+.01f);
            Farm.Apply(world,1,new FarmCommand{Action=Verb.Flight});
            Farm.Apply(world,2,new FarmCommand{Action=Verb.Passenger});
            Check(q.Passenger && p.Flying,"two seats");
            p.Pos=q.Pos=Vector3.up*17;
            Farm.Apply(world,2,new FarmCommand{Action=Verb.Cast,Target=1});
            Farm.Apply(world,2,new FarmCommand{Action=Verb.Reel,Target=1});
            Farm.Tick(world,3.75f);
            Check(q.Hook==0&&q.Landed==0&&Farm.InSky(world,1),"giant snaps line without consuming fish");
            Farm.Apply(world,2,new FarmCommand{Action=Verb.Cast,Target=1});
            Farm.Leave(world,2);
            Check(Farm.Angler(world,1)==null,"disconnected line");
            Farm.Apply(world,1,new FarmCommand{Action=Verb.Cast,Target=1});
            Check(p.Hook==1,"rebind line");
            world.PackLevel=2;world.SmallFish=4;world.Tamed=3;
            var copy=Wire.Decode<WorldState>(Wire.Encode(world));
            using var session=Session.Build(Mode.Solo);
            var game=session.Resolve<Session>();game.Start(true,"",copy);
            Check(!game.Me.Flying&&game.Me.Pos.y==0&&game.Me.Hook==0&&game.World.PackLevel==2&&game.World.SmallFish==4&&game.World.Tamed==3,"dock and contents");
            Farm.Tick(world,Farm.DayLength-world.Time+.01f);
            Check(!Farm.InSky(world,1)&&p.Hook==0&&world.Caught==0&&p.Flying,"dawn clears lines without ejecting");
            Debug.Log("Vysota sky recovery OK | break | disconnect | dock | dawn");
        }
    }
}
