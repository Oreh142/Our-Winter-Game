#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;
using VContainer;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewBus()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-reviewBus");
            if(i<0||i+3>=args.Length)return;
            var game=FindAnyObjectByType<FarmGame>();
            game.StartCoroutine(game.RunReview("BUS",game.client.CheckBus(args[i+1],args[i+2],args[i+3])));
        }
    }

    public sealed partial class FarmClient
    {
        internal IEnumerator CheckBus(string role,string address,string path)
        {
            void Check(bool ok,string what)
            {
                if(!ok)throw new InvalidOperationException("Route 17: "+what);
            }
            void Shot(string name)=>visual.SavePhoto(Path.Combine(path,name+".png"));
            Directory.CreateDirectory(path);
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var pad=InputSystem.AddDevice<Gamepad>();
            Inputs.UseReviewDevices(InputSystem.AddDevice<Keyboard>(),pad,InputSystem.AddDevice<Mouse>());
            if(role=="solo")
            {
                saveDirectory=Directory.CreateDirectory(Path.Combine(path,Guid.NewGuid().ToString("N"))).FullName;
                OpenSlot(Mode.Solo,1);
                Check(session.Me.OnBus&&Interactions.Mode is BusRide&&!body.enabled,"solo starts in cabin");
                var trip=BusTrip.Active(loaded);
                var mount=scenery.Find("Field Work/Wind motors");
                var rotors=mount.GetComponentsInChildren<Transform>().Where(t=>t.name=="Rotor").ToArray();
                Check(rotors.Length==4,"four rotors");
                var blade=rotors[0].localRotation;
                bool spinning=false;
                while(trip.Elapsed<.51f)
                {
                    yield return null;
                    spinning|=Quaternion.Angle(blade,rotors[0].localRotation)>1;
                }
                Check(spinning,"spin");
                Shot("solo");
                ui.Back();
                float at=trip.Elapsed;
                yield return new WaitForSecondsRealtime(.25f);
                Check(ui.Blocked&&trip.Elapsed==at,"solo pause");
                Resume();
                Save();
                while(trip.Elapsed<1.65f)yield return null;
                var yaw=session.Me.Yaw;
                var pitch=session.Me.Pitch;
                while(trip.Elapsed<3.62f)
                {
                    float t=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(1.65f,3.62f,trip.Elapsed));
                    session.Me.Yaw=yaw+54*t;
                    session.Me.Pitch=pitch-35*t;
                    if(trip.Elapsed>=2.61f&&trip.Elapsed-Time.deltaTime<2.61f)Shot("through-glass");
                    yield return null;
                }
                session.Me.Yaw=yaw;
                session.Me.Pitch=pitch;
                Shot("approach");
                while(trip.Elapsed<trip.Landing+.1f)yield return null;
                Check(Quaternion.Angle(rotors[0].parent.localRotation,Quaternion.identity)<.1f,"upright for landing");
                while(session.Me.OnBus)yield return null;
                Check(Interactions.Mode==null&&body.enabled,"solo foot control");
                Shot("solo-landed");
                while(trip.Elapsed<trip.Takeoff+1.28f)yield return null;
                Check(Quaternion.Angle(rotors[0].parent.localRotation,Quaternion.identity)>5,"tilt for departure");
                while(loaded.BusRuns.Count!=0)yield return null;
                Check(!scenery.Find("Field Work/Route 17").gameObject.activeInHierarchy,"solo cleanup");
                Check(mount.gameObject.activeInHierarchy==level.One<BusMotion>().gameObject.activeInHierarchy,"distant bus");
                End(false);
                OpenSlot(Mode.Solo,1);
                Check(session.Me.Pos==Farm.Spawn&&!session.Me.OnBus&&loaded.BusRuns.Count==0&&body.enabled,"resume on ground");
                yield return null;
                Shot("reload");
                End(false);
                yield break;
            }
            Mode=Mode.Socket;
            if(role=="host")
            {
                Begin(Mode,true,false,address,Path.Combine(path,"review.vys"));
                autoSave=float.PositiveInfinity;
                session.World.Time=34;
                art.HideHands=true;
                Check(session.Me.OnBus&&Interactions.Mode is BusRide&&!body.enabled,"host starts in cabin");
                Debug.Log("BUS REVIEW LISTENING");
                while(session.World.Workers.Count==1)yield return null;
                var guest=session.World.Workers[1];
                Check(guest.OnBus&&guest.OwnerId==session.Me.OwnerId&&session.Me.ActivitySlot!=guest.ActivitySlot,"shared flight");
                Shot("host");
                var arrival=BusTrip.Active(session.World);
                void Observe(BusTrip run,float distance=1)
                {
                    var eye=run.Stop+run.Heading*new Vector3(3.28f*distance,2.38f*distance,3.85f*distance);
                    var focus=run.Stop+run.Heading*new Vector3(-2.3f,1.24f,0);
                    cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                }
                var incoming=arrival.Vehicle(arrival.Elapsed);
                var angle=incoming.rotation*new Vector3(7.1f,5.8f,7.6f);
                cam.transform.SetPositionAndRotation(incoming.position+angle,Quaternion.LookRotation(Vector3.up*1.7f-angle));
                Shot("motors");
                while(arrival.Elapsed<arrival.Landing+.62f)yield return null;
                Observe(arrival);Shot("doors");
                while(arrival.Elapsed<arrival.Landing+BusTrip.ExitTime(guest.ActivityAction)-.88f)yield return null;
                Observe(arrival);Shot("exit");
                while(guest.OnBus)yield return null;
                Check(!session.Me.OnBus&&body.enabled&&Vector3.Distance(guest.Pos,session.Me.Pos)>.7f,"host on foot and spawn clear");
                session.Me.Pos=new Vector3(4,0,-1);
                Teleport(session.Me);
                while(session.World.Workers.Count>1)yield return null;
                Check(session.World.Absent.Count==1,"host retains bag");
                var field=scenery.Find("Field Work");
                if(BusTrip.Active(session.World)==arrival)
                    Check(field.Find("Waiting guest").gameObject.activeInHierarchy,"guest waits at stop");
                while(BusTrip.Active(session.World)?.Pickup!=true)yield return null;
                var pickup=BusTrip.Active(session.World);
                var tractor=Quaternion.Inverse(pickup.Heading)*(loaded.Tractor.Pos-pickup.Park);
                Check(Mathf.Abs(tractor.z)>6.28f||Mathf.Abs(tractor.x)>3.28f&&Mathf.Abs(tractor.z)>2.51f,
                    "tractor clear of pickup and escort");
                while(pickup.Elapsed<pickup.Landing+1.51f)yield return null;
                Check(field.Find("Escort").GetComponentsInChildren<Transform>().Count(t=>t.name=="Guard")==2,
                    "two guards on pickup");
                Observe(pickup);Shot("guards");
                while(pickup.Elapsed<pickup.Landing+3.53f)yield return null;
                var close=pickup.Heading*new Vector3(2.78f,1.71f,1.19f);
                cam.transform.SetPositionAndRotation(pickup.Stop+close,Quaternion.LookRotation(Vector3.up*1.09f-close));
                Check(field.Find("Escort/Wrist binding").gameObject.activeInHierarchy,"binding attached");
                Shot("binding");
                while(pickup.Elapsed<pickup.Landing+4.71f)yield return null;
                Observe(pickup,.73f);Shot("escort");
                while(pickup.Elapsed<pickup.Landing+5.42f)yield return null;
                Observe(pickup,.84f);Shot("steps");
                while(pickup.Elapsed<pickup.Takeoff+.44f)yield return null;
                Observe(pickup,1.32f);Shot("outbound");
                while(session.World.BusRuns.Count>0)yield return null;
                Check(!field.Find("Escort").gameObject.activeInHierarchy&&
                    !field.Find("Route 17").gameObject.activeInHierarchy,"cleanup");
            }
            else
            {
                root=Session.Build(Mode,Identity);
                session=root.Resolve<Session>();
                session.Start(false,address,profile:Guid.NewGuid().ToString("N"));
                ui.Wait();
                while(loaded==null)yield return null;
                Check(Interactions.Mode is BusRide&&!body.enabled,"ride mode");
                float At()=>BusTrip.Active(session.World).Elapsed;
                yield return new WaitForSecondsRealtime(.26f);
                float yaw=session.Me.Yaw;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=Vector2.left,leftStick=Vector2.up});
                yield return new WaitForSecondsRealtime(.53f);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw,session.Me.Yaw))>16,"free look");
                Shot("cabin");
                var start=session.Me.Yaw;
                while(At()<3.51f)
                {
                    float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.77f,3.4f,At()));
                    session.Me.Yaw=Mathf.LerpAngle(start,BusPier.Heading+59,k);
                    session.Me.Pitch=Mathf.Lerp(13,18,k);
                    yield return null;
                }
                Shot("island");
                while(At()<5.24f)
                {
                    float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.42f,5.08f,At()));
                    session.Me.Yaw=Mathf.Lerp(BusPier.Heading+59,BusPier.Heading+90,k);
                    session.Me.Pitch=Mathf.Lerp(18,7,k);
                    yield return null;
                }
                Shot("window");
                while(At()<BusTrip.Active(session.World).Landing+BusTrip.ExitTime(session.Me.ActivityAction)-1.56f)yield return null;
                Shot("disembark");
                while(session.Me.OnBus)yield return null;
                Check(Interactions.Mode==null&&body.enabled&&Vector3.Distance(session.Me.Pos,BusPier.Stop) is >.7f and <1.2f,"foot control");
                var landed=session.Me.Pos;
                InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=Vector2.right});
                yield return new WaitForSecondsRealtime(.43f);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return new WaitForSecondsRealtime(.35f);
                Check((session.Me.Pos-landed).magnitude>.3f,"walk after landing");
                Shot("ground");
            }
            End(false);
        }
    }
}
#endif
