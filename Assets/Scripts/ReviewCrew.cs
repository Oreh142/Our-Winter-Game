#if VYSOTA_QA
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        static void Hold(params Key[] keys)=>InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));
        void StandAt(Vector3 pos,float yaw,float pitch=0){
            var worker=session.Me;
            worker.Pos=pos;worker.Yaw=yaw;worker.Pitch=pitch;
            Teleport(worker);
        }
        IEnumerator Tap(Key key)
        {
            Hold(key);yield return null;yield return null;Hold();yield return null;
        }
        IEnumerator Until(Func<bool> ready,string name)
        {
            float end=Time.realtimeSinceStartup+12;
            while(session!=null&&Time.realtimeSinceStartup<end&&!ready())yield return null;
            if(session==null||!ready()){
                Debug.LogError("QA timeout "+name);Application.Quit(14);
                while(true)yield return null;
            }
        }
        IEnumerator CrewTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.65f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37482");
            if(host){
                session.World.Time=19;session.World.Money=Farm.CarPrice+24;
                Skin(false);
            }
            yield return Until(()=>session.Me!=null&&session.World.Workers.Count==2,"connect");
            yield return new WaitForSecondsRealtime(.4f);
            if(!host)Skin(true);
            var bench=Farm.Bench(1);
            StandAt(bench+new Vector3(host?-.56f:.56f,0,2.25f),180,25);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Tap(Key.E);
            yield return Until(()=>session.World.Workers.TrueForAll(p=>p.Seat!=0)&&session.World.Workers[1].Fan,"seating");
            yield return new WaitForSecondsRealtime(.83f);
            yield return Tap(Key.F3);
            yield return new WaitForSecondsRealtime(.24f);
            Debug.Log($"QA two seats {session.World.Workers[0].Seat}, {session.World.Workers[1].Seat} fan={session.World.Workers[1].Fan}");
            if(!host){
                yield return Tap(Key.H);
                yield return Snap("54-garage",.55f);
                foreach(var button in ui.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>()){
                    var text=button.GetComponentInChildren<UnityEngine.UI.Text>();
                    if(text&&text.text.StartsWith("КУПИТЬ")&&button.interactable){button.onClick.Invoke();break;}
                }
                yield return Until(()=>session.World.Cars.Count==2,"purchase");
                yield return Snap("55-purchased",.42f);
                yield return Tap(Key.H);
            }
            yield return Until(()=>session.World.Cars.Count==2,"two cars");
            yield return new WaitForSecondsRealtime(.54f);
            session.Do(new FarmCommand{Action=Verb.BuyCar});
            yield return Tap(Key.E);
            yield return Until(()=>session.Me.Seat==0,"stand");
            if(session.World.Cars.Count!=2||session.World.Money!=24)Debug.LogError("QA purchase failed");
            yield return new WaitForSecondsRealtime(.22f);
            StandAt(Farm.AirPad+Vector3.right*(host?-2.6f:2.6f),host?90:-90,13);
            yield return new WaitForSecondsRealtime(.32f);
            yield return Tap(host?Key.F:Key.Q);
            yield return Until(()=>Farm.Driver(session.World,1)!=null&&Farm.Passenger(session.World,1)!=null,"crew boarded");
            yield return new WaitForSecondsRealtime(.54f);
            if(host){
                Hold(Key.W,Key.D);
                yield return new WaitForSecondsRealtime(.98f);
                Hold(Key.LeftCtrl);
                yield return new WaitForSecondsRealtime(.53f);
                Hold();
                var p=session.Me;
                bool road=Farm.Grounded(p)&&Vector3.Distance(p.Pos,Farm.AirPad)>1&&p.Yaw>5;
                Debug.Log("QA steering="+road+" pos="+p.Pos+" yaw="+p.Yaw);
                if(!road)Debug.LogError("QA road failed");
                yield return Snap("56-road",.33f);
                var nose=fleet.Vehicle(1);
                var q=nose.rotation;
                CameraView(nose.position+q*new Vector3(-1.96f,1.67f,3.71f),nose.position+Vector3.up*.97f);
                RenderForTest();
                var image=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
                RenderTexture.active=copy;
                image.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0);image.Apply();RenderTexture.active=null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(output,"57-cabin.png"),image.EncodeToPNG());Destroy(image);
                Hold(Key.S);yield return new WaitForSecondsRealtime(.52f);Hold(Key.LeftCtrl);
                yield return new WaitForSecondsRealtime(.42f);
                bool reversed=Vector3.Distance(p.Pos,Farm.AirPad)<2.8f;
                Debug.Log("QA reverse "+p.Pos+" velocity="+AirSpeed+" toPad="+reversed);
                Hold(Key.Space);
                yield return Until(()=>session.Me.Pos.y>=9,"pilot lift");
                Hold();yield return new WaitForSecondsRealtime(2.6f);
                Hold(Key.LeftCtrl);
                yield return Until(()=>Farm.Grounded(session.Me),"pilot landing");
                Hold();yield return Until(()=>Farm.Passenger(session.World,1)==null,"guest off");
                yield return Tap(Key.F);
            }else{
                yield return Until(()=>session.Me.Pos.y>=7,"guest lifted");
                session.Do(new FarmCommand{Action=Verb.Flight});
                yield return new WaitForSecondsRealtime(.44f);
                if(!session.Me.Passenger||!session.Me.Flying)Debug.LogError("QA passenger ejected");
                var pilot=Farm.Driver(session.World,1);
                Debug.Log("QA passenger separation="+Vector3.Distance(pilot.Pos,session.Me.Pos)+" height="+session.Me.Pos.y);
                yield return Snap("58-passenger",.37f);
                yield return Until(()=>Farm.Grounded(session.Me),"guest landing");
                yield return new WaitForSecondsRealtime(.29f);
                yield return Tap(Key.F);
            }
            yield return Until(()=>session.World.Workers.TrueForAll(p=>p.Seat==0&&!p.Flying),"crew off");
            Debug.Log("QA crew complete cars="+session.World.Cars.Count+" flight="+session.Me.Flying);
            yield return new WaitForSecondsRealtime(host?.86f:.27f);
            End(false);Application.Quit();
        }
        void CameraView(Vector3 position,Vector3 target)
        {
            ui.SetVisible(false);
            cam.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));
        }

        IEnumerator PenTest(WorldState w,Worker p)
        {
            w.Time=25;w.Wave=0;w.Phase=Phase.Day;
            art.HideHands=false;
            p.Pos=new Vector3(40,1,-1);
            p.Yaw=90;p.Pitch=4;
            Hold(Key.LeftCtrl);
            yield return new WaitForSecondsRealtime(1.46f);
            Hold();
            yield return Snap("59-below",.32f);
            session.Do(new FarmCommand{Action=Verb.Flight});
            if(!p.Flying||p.Pos.y>=0)Debug.LogError("QA below failed");
            Debug.Log("QA below height="+p.Pos.y);
            // Exercise the island's collision cone, including an attempt to climb through it.
            p.Pos=new Vector3(0,-26,0);p.Yaw=0;p.Pitch=-11;
            Hold(Key.Space);yield return new WaitForSecondsRealtime(1.1f);Hold();
            if(p.Pos.y> -18)Debug.LogError("QA cone failed");
            yield return Snap("60-under",.33f);
            p.Pos=new Vector3(0,1.65f,-8);p.Pitch=6;
            Hold(Key.LeftCtrl);
            yield return new WaitForSecondsRealtime(.83f);Hold();
            yield return Tap(Key.G);
            if(p.Flying)Debug.LogError("QA fish did not land");
            yield return new WaitForSecondsRealtime(.35f);
            art.HideHands=true;
            StandAt(new Vector3(-11,0,-3),-70,0);
            yield return Snap("61-spark-yard",.52f);
            StandAt(new Vector3(10,0,-7),66,-4);
            yield return Snap("62-whale-yard",.56f);
            StandAt(new Vector3(15,0,-2),90,16);
            art.HideHands=false;
            yield return Snap("63-pen-action",.49f);
            yield return Tap(Key.E);
            Debug.Log("QA pen boarded="+p.Flying+" kind="+p.Ride);
            if(!p.Flying||p.Ride!=MountKind.Whale){
                Debug.LogError("QA pen failed");session.Do(new FarmCommand{Action=Verb.Mount,Target=2});
            }
            Skin(true);
            p.Pos=new Vector3(0,1.3f,-9);
            p.Yaw=24;p.Pitch=12;
            yield return Snap("64-low",.48f);
            p.Pos=new Vector3(0,0,-9);
            session.Do(new FarmCommand{Action=Verb.Flight});
            yield return new WaitForSecondsRealtime(.48f);
            StandAt(Farm.Bench(2)+new Vector3(.68f,0,-2.3f),0,22);
            yield return new WaitForSecondsRealtime(.27f);
            yield return Tap(Key.E);
            if(p.Seat==0)Debug.LogError("QA station seat failed");
            yield return Snap("65-station",.49f);
            yield return Tap(Key.E);
            Skin(false);
            yield return new WaitForSecondsRealtime(.39f);
            session.Do(new FarmCommand{Action=Verb.Mount,Target=1});
            p.Pos=new Vector3(0,0,-9);
            yield return null;
            Debug.Log("QA yard complete");
        }
    }
}
#endif
