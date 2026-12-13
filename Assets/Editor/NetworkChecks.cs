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
            Farm.Join(state,uid,"Квант");
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try{
                FarmSave.Save(state,path);FarmSave.Save(state,path);
                var read=FarmSave.Load(path);
                Check(read.Workers[0].Id==uid&&Wire.Encode(read).SequenceEqual(Wire.Encode(state)),"save");
                File.WriteAllBytes(path,new byte[37]);
                try{FarmSave.Load(path);throw new Exception("corrupt save accepted");}catch(InvalidDataException){}
            }finally{File.Delete(path);File.Delete(path+".bak");}
            CheckSkyRecovery();
            string address="127.0.0.1:"+rng.Next(31001,42111);
            using var server=Session.Build(Mode.Socket);
            var host=server.Resolve<Session>();
            host.Start(true,address,state);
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
            a.Me.Pos=new Vector3(2.2f,0,-1.35f);
            a.Do(new FarmCommand{Target=5});
            Spin(a);
            Check(host.World.Sites[4].Watered&&a.World.Sites[4].Watered,"client command");
            Check(Vector3.Distance(Farm.Player(host.World,a.LocalId).Pos,a.Me.Pos)<.02f,"pose");
            using(var c2=Session.Build(Mode.Socket)){
                var b=c2.Resolve<Session>();b.Start(false,address);
                Spin(a,b,120);
                Check(b.Me!=null&&a.World.Workers.Count==3&&b.World.Sites[4].Watered&&a.LocalId!=b.LocalId,"third player");
            }
            Spin(a,null,180);
            Check(host.World.Workers.Count==2&&a.World.Workers.Count==2,"disconnect");
            Check(a.DeltaCount>50&&a.FullCount>=2,"keyframes");
            Debug.Log($"Vysota tests OK | save + corruption | 100 delta cases | 3 peers TCP | {a.FullCount} full, {a.DeltaCount} deltas | {host.Sent} B incl. headers");
        }
        static void CheckSkyRecovery()
        {
            var world=Farm.Create(431);
            var p=Farm.Join(world,1,"Хозяин");p.Pos=Farm.AirPad;
            var q=Farm.Join(world,2,"Гость");q.Pos=Farm.AirPad;
            Farm.Tick(world,Farm.NightAt+.01f);
            Farm.Apply(world,1,new FarmCommand{Action=Verb.Flight});
            Farm.Apply(world,2,new FarmCommand{Action=Verb.Flight});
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
            world.PackLevel=2;world.SmallFish=4;
            var copy=Wire.Decode<WorldState>(Wire.Encode(world));
            using var session=Session.Build(Mode.Solo);
            var game=session.Resolve<Session>();game.Start(true,"",copy);
            Check(!game.Me.Flying&&game.Me.Pos.y==0&&game.Me.Hook==0&&game.World.PackLevel==2&&game.World.SmallFish==4,"dock and contents");
            Farm.Tick(world,Farm.DayLength-world.Time+.01f);
            Check(!Farm.InSky(world,1)&&p.Hook==0&&world.Caught==0&&p.Flying,"dawn clears lines without ejecting");
            Debug.Log("Vysota sky recovery OK | break | disconnect | dock | dawn");
        }
    }
}
