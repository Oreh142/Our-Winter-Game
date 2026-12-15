#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        // Only the review process receives a second, interactive mill. It shares the shipping art.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void PlaceReviewMill()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reviewScenery")<0)return;
            var estate=FindAnyObjectByType<FarmScenery>(FindObjectsInactive.Include);
            var template=estate.GetComponentInChildren<MillMotion>(true);
            var copy=Instantiate(template,estate.transform);
            copy.transform.SetPositionAndRotation(new Vector3(-10,0,10),Quaternion.identity);
            var sails=copy.Sails;
            var root=copy.gameObject;
            DestroyImmediate(copy);
            // A clone created before scene activation needs its own activation after load.
            root.SetActive(false);
            var mill=root.AddComponent<WindmillView>();
            mill.Sails=sails;
            var hit=root.GetComponentInChildren<BoxCollider>(true);
            var zone=hit.gameObject.AddComponent<InteractionZone>();
            zone.Hits=new Collider[]{hit};
            zone.Actions=new[]{new ZoneAction(Windmill.Start),new ZoneAction(Windmill.Stop),
                new ZoneAction(Windmill.Manual,InteractionButton.Secondary,InteractionGesture.Hold)};
            root.AddComponent<WindmillMode>();
            mill.Radius=Mathf.Max(hit.size.x,hit.size.z)*.5f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewScenery()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-reviewScenery")<0)return;
            var game=FindAnyObjectByType<FarmGame>();
            var mill=Array.Find(game.Scenery.All<WindmillView>(),m=>m.transform.position==new Vector3(-10,0,10));
            if(mill)mill.gameObject.SetActive(true);
            game.StartCoroutine(game.RunReview("SCENERY",game.client.CheckScenery(mill)));
        }
    }

    public sealed partial class FarmClient
    {
        internal IEnumerator CheckScenery(WindmillView mill)
        {
            void Check(bool valid,string detail)
            {
                if(!valid)throw new InvalidOperationException("Scenery review: "+detail);
            }
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            saveDirectory=System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Application.temporaryCachePath,Guid.NewGuid().ToString("N"))).FullName;
            var estate=owner.Scenery;
            var well=estate.All<WellRigView>()[0];
            var balloon=estate.All<BalloonMotion>()[0];
            var sails=estate.All<MillMotion>()[0].Sails;
            var yard=estate.All<FishYardView>()[0];
            var station=estate.All<StationView>()[0];
            yield return null;
            for(int i=0;i<2;i++)
            {
                var old=scenery;
                var start=balloon.transform.position;
                var rotation=sails.localRotation;
                Begin(Net.Mode.Solo,true,false);
                Check(Play?.Me!=null,"start");
                autoSave=float.PositiveInfinity;
                var world=Play.World;
                var p=Play.Me;
                while(p.OnBus)yield return null;
                var sessionRoot=scenery;
                var bench=estate.All<BenchView>()[0];
                foreach(var view in new MechanicView[]{well,station,bench,yard})
                    Check(level.Target(view.Zones[0].Hits[0]).Zone.Owner==view,"collider addressing "+view.name);
                Select(Tool.WateringCan);
                p.Pos=well.transform.position-Vector3.forward*2;
                Teleport(p);
                var use=well.Zones[0].Request(Well.Use);
                var hint=FarmCommands.Evaluate(world,p.Id,use);
                Check(hint.Allowed&&hint.Hint.Contains(Loc.Get("Well.Turn")),"winch hint "+hint.Hint);
                Play.Do(use);
                yield return null;
                Check(!old && Interactions.Mode is WellMode&&p.OwnerId==well.ObjectId,"bind and cleanup");
                var top=well.Pail.localPosition;
                Play.Do(FarmObject.Input(p,Well.Turn,90));
                yield return null;
                Check(well.Pail.localPosition.y<top.y,"bucket did not move");
                Play.Do(FarmObject.Input(p));
                yield return null;
                Check(Interactions.Mode==null&&p.WellId==0,"cancel");
                Check(mill&&level.Target(mill.Zones[0].Hits[0]).Zone.Owner==mill,"automatic mill binding");
                var rest=mill.Sails.localRotation;
                p.Pos=mill.transform.position+Vector3.back*3.4f;
                Teleport(p);
                cam.transform.SetPositionAndRotation(p.Pos+Vector3.up*1.5f,Quaternion.identity);
                Physics.SyncTransforms();
                var prompt=Interactions.Aim(world,p);
                if(!prompt.Contains(Loc.Get("Mill.Start")))
                {
                    var eye=cam.transform;
                    var hit=Physics.Raycast(eye.position,eye.forward,out var target,5.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
                    throw new InvalidOperationException($"Mill aim {prompt} at {eye.position} hit {(hit?target.collider.name:"none")} target {mill.Zones[0].Hits[0].bounds} active {mill.gameObject.activeInHierarchy}");
                }
                var keyboard=InputSystem.AddDevice<Keyboard>();
                var pad=InputSystem.AddDevice<Gamepad>();
                Inputs.UseReviewDevices(keyboard,pad);
                p.Yaw=p.Pitch=0;
                while(Time.unscaledTime<=suppressInput)yield return null;
                // Let the new input context and first-person view settle after leaving the well.
                yield return null;
                yield return null;
                Check(Interactions.Aim(world,p).Contains(Loc.Get("Mill.Start")),"mill in view "+p.Pos+" "+p.Yaw+" "+p.Pitch);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                for(int frame=0;frame<60&&Quaternion.Angle(rest,mill.Sails.localRotation)<.1f;frame++)yield return null;
                Check(Quaternion.Angle(rest,mill.Sails.localRotation)>=.1f,"mill movement "+p.Pos+" "+Interactions.Aim(world,p)+" page "+ui.page+" mode "+Interactions.Mode);
                cam.transform.SetPositionAndRotation(p.Pos+Vector3.up*1.5f,Quaternion.identity);
                Check(Interactions.Aim(world,p).Contains(Loc.Get("Mill.Stop")),"mill stop hint");
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                var stopped=mill.Sails.localRotation;
                yield return null;
                Check(mill.Sails.localRotation==stopped,"mill stopped");
                Check(Inputs.UsingGamepad&&Binding(Control.Secondary)=="LT","controller labels");
                var block=new GameObject("Obstacle");
                block.transform.SetParent(sessionRoot,false);
                block.transform.position=p.Pos+Vector3.up*1.35f+Vector3.forward*.85f;
                block.AddComponent<BoxCollider>().size=new Vector3(3,3,.1f);
                Physics.SyncTransforms();
                Check(!FarmCommands.Preview(world,p.Id,mill.Zones[0].Request(Windmill.Start)),"blocked server action");
                Check(!Interactions.Aim(world,p).Contains(Loc.Get("Mill.Start")),"blocked aim");
                block.SetActive(false);
                Physics.SyncTransforms();
                InputSystem.QueueStateEvent(pad,new GamepadState{leftTrigger=1});
                yield return null;
                yield return null;
                Check(Interactions.Progress>0&&p.Activity==0,"hold progress");
                p.Yaw=180;
                yield return null;
                Check(Interactions.Progress==0,"cancel on focus change");
                p.Yaw=0;
                float deadline=Time.unscaledTime+GameConfig.Active.Camera.InteractionHold+.1f;
                while(Time.unscaledTime<deadline)yield return null;
                Check(p.Activity==0,"held button cannot retarget");
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState{leftTrigger=1});
                deadline=Time.unscaledTime+2;
                while(p.Activity==0&&Time.unscaledTime<deadline)yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                Check(Interactions.Mode is WindmillMode&&p.OwnerId==mill.ObjectId,"automatic mode entry");
                InputSystem.QueueStateEvent(pad,new GamepadState{rightTrigger=1});
                yield return null;
                Check(mill.Sails.localRotation!=stopped,"manual rotation");
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West));
                yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState());
                yield return null;
                Check(Interactions.Mode==null&&p.Activity==0&&body.enabled,"exit does not re-enter");
                // Aim away from the train and car. Only explicitly nearby actions may take focus.
                var rail=RailTrajectory.Place(station.Frame,TrainRiders.Footboard(RailTrajectory.Platform,1));
                p.Pos=rail-station.Frame.Rotation*new Vector3(0,.74f,2.4f);
                p.Yaw=station.Frame.Yaw+180;p.Pitch=-15;
                Teleport(p);
                yield return null;
                Physics.SyncTransforms();
                var grab=Interactions.Aim(world,p);
                Check(grab.Contains(Loc.Get("Train.Grab")),"nearby train "+grab);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(p.RailDepot==station.ObjectId&&p.RailSeat==1&&Interactions.Mode is TrainMode,"specific train bar");
                Play.Do(FarmObject.Input(p));
                yield return null;
                Check(p.Activity==0,"leave train");
                var car=world.Cars[0];
                p.Pos=car.Pos+Vector3.right*3;
                p.Yaw=90;p.Pitch=-15;Teleport(p);
                yield return null;
                var board=Interactions.Aim(world,p);
                Check(board.Contains(Loc.Get("Car.Driver"))&&board.Contains(Loc.Get("Car.Passenger")),"nearby car "+board);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(p.Car==1&&Interactions.Mode is FlightController,"driver");
                Play.Do(Requests.Flight(0,default));
                yield return null;
                Check(!p.Flying&&Interactions.Mode==null,"leave car");
                p.Pos=TractorActions.TractorHome+Vector3.left*2.85f;
                world.Money+=Machinery.Cost(0);
                Play.Do(Machinery.Request(world,MachineAction.Buy,0));
                Check(world.Works.HasTractor,"tractor at garage");
                p.Yaw=90;p.Pitch=7;Teleport(p);
                yield return null;
                // The rig and its collider are created only after buying the tractor.
                Physics.SyncTransforms();
                yield return null;
                string tractor=Interactions.Aim(world,p);
                Check(tractor.Contains(Loc.Get("Tractor.Drive")),"tractor aim "+tractor);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(p.Tractor&&Interactions.Mode is TractorController,"tractor mode");
                Play.Do(Requests.Tractor(default));
                yield return null;
                Check(!p.Tractor&&Interactions.Mode==null,"leave tractor");
                var seat=bench.Zones[0];
                var center=seat.Hits[0].bounds.center;
                var seatFrame=FarmObject.Placement(world,bench.ObjectId).Frame;
                p.Pos=center+seatFrame.Rotation*Vector3.forward*2.5f;
                p.Pos=new Vector3(p.Pos.x,0,p.Pos.z);
                p.Yaw=seatFrame.Yaw+180;p.Pitch=24;Teleport(p);
                yield return null;
                var sit=Interactions.Aim(world,p);
                Check(sit.Contains(Loc.Get("Bench.Sit")),"bench aim "+sit);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Interactions.Mode is BenchMode&&p.OwnerId==bench.ObjectId&&p.Seat%2==1,"bench slot");
                Play.Do(FarmObject.Input(p));
                yield return null;
                Check(p.Seat==0&&Interactions.Mode==null,"leave bench");
                Debug.Log("Train, car, tractor and bench interaction modes passed");
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(keyboard);
                Debug.Log("Interaction input, obstruction, hold, refocus and manual mode passed");
                Trees.ShowSprout(Vector3.zero,false);
                Trees.HideSprout();
                Pens.PreviewPen(Vector3.zero,true);
                Pens.HidePenPlan();
                Check(!sessionRoot.Find("Tree Preview").gameObject.activeSelf&&
                    !sessionRoot.Find("Fence Preview").gameObject.activeSelf,"hide previews");
                // Home fish use a small perch. The old fenced yard and its lamps
                // stay hidden. The interaction zone exists only while a fish is home.
                Check(!yard.Zones[0].enabled,"empty perch");
                world.Tamed=(byte)yard.Kind;
                yield return null;
                var perch=Array.Find(sessionRoot.GetComponentsInChildren<Transform>(true),
                    t=>t.name=="Fish perch" && Vector3.Distance(t.position,yard.transform.position)<.1f);
                Check(perch&&perch.gameObject.activeInHierarchy&&yard.Zones[0].enabled&&!yard.Lamps.gameObject.activeSelf,"home fish");
                Check(start!=balloon.transform.position&&rotation!=sails.localRotation,"moving parts");
                End(false);
                yield return null;
                Check(mill.Sails.localRotation==rest,"reset mill on title");
                Check(!sessionRoot&&owner.Scenery==estate&&well&&station&&
                    !yard.Lamps.gameObject.activeSelf&&well.Pail.localPosition==top,"reset on title");
            }
        }
    }
}
#endif
