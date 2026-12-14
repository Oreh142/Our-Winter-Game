using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Vysota.Net;
using Object=UnityEngine.Object;

namespace Vysota
{
    internal static class SceneryChecks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Scenery: "+detail);
        }

        // Instantiate the authored prefabs in an empty preview scene.
        public static void Run()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool dirty=active.isDirty;
            var ambient=Shader.GetGlobalVector("_VysotaAmbient");
            var sun=Shader.GetGlobalVector("_VysotaSun");
            try
            {
                var estate=EditorUtility.CreateGameObjectWithHideFlags("Homestead",HideFlags.DontSave);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(estate,scene);
                var scenery=estate.AddComponent<FarmScenery>();
                T Add<T>(string name,Vector3 position,float yaw) where T:Component
                {
                    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Vysota/Art/Island/"+name+".prefab");
                    var copy=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    copy.transform.SetParent(scenery.transform,false);
                    copy.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
                    return copy.GetComponent<T>();
                }
                var first=Add<WellRigView>("Homestead/WellRig",WorldQuery.Well,0);
                var north=Add<StationView>("Station/RailwayStation",WorldQuery.Depot,0);
                Add<BenchView>("Homestead/LookoutBench",CrewActions.Bench(1),0);
                Add<FishYardView>("Yards/Whale",new Vector3(22,0,-2),0);
                Add<FishYardView>("Yards/Spark",new Vector3(-18,0,10),0);
                var second=Add<WellRigView>("Homestead/WellRig",new Vector3(-6,0,7),90);
                var south=Add<StationView>("Station/RailwayStation",new Vector3(0,0,-17),180);
                Add<ParkingBayView>("Yards/Bay1",SkyFishing.AirPad,0);
                var spare=Add<ParkingBayView>("Yards/Bay2",new Vector3(-10,0,-6),90);
                spare.gameObject.SetActive(false);
                var yard=Add<FishYardView>("Yards/Spark",new Vector3(-20,0,-2),0);
                var extra=Object.Instantiate(yard.Places[0],yard.transform);
                extra.localPosition+=Vector3.right*2;
                yard.Places=new[]{yard.Places[0],extra};
                var balloon=Add<BalloonMotion>("Sky/Balloon01",new Vector3(8,15,-9),0);
                var mill=Add<WindmillView>("Homestead/WorkingMill",new Vector3(-10,0,10),0);
                var east=Add<WindmillView>("Homestead/WorkingMill",new Vector3(0,0,9),90);
                var rest=mill.Sails.localRotation;
                var start=balloon.transform.position;
                Physics.SyncTransforms();
                scenery.Prepare();
                var layout=scenery.Layout;
                Check(layout.Wells.Count==2&&layout.Stations.Count==2&&layout.Benches.Count==3,"automatic discovery");
                Check(layout.Bays.Count==2&&!spare.gameObject.activeSelf,"hidden parking slot");
                var w=Farm.Create(1978,Array.Empty<Vector3>(),layout);
                var a=Farm.Join(w,1,"A");
                var b=Farm.Join(w,2,"B");
                var c=Farm.Join(w,3,"C");
                var root=EditorUtility.CreateGameObjectWithHideFlags("Scenery checks",HideFlags.DontSave);
                root.transform.SetParent(scenery.transform,false);
                using(var level=new FarmLevel(scenery,root.transform,w))
                {
                    level.Tick(w,0,true,true);
                    Check((balloon.transform.position-start).sqrMagnitude<.00001f,"authored balloon offset");
                    CheckMills(w,level,mill,east,a,b);
                    a.HoldItem(ItemId.WateringCan);
                    b.HoldItem(ItemId.WateringCan);
                    c.HoldItem(ItemId.WateringCan);
                    a.Pos=c.Pos=first.transform.position;
                    b.Pos=second.transform.position;
                    Act(w,a,Requests.Interact(first.ObjectId,1,Well.Use,0));
                    Act(w,c,Requests.Interact(first.ObjectId,1,Well.Use,0),false);
                    Act(w,b,Requests.Interact(second.ObjectId,1,Well.Use,0));
                    Act(w,b,FarmObject.Input(b,Well.Turn,90));
                    level.Tick(w,.02f,true);
                    Check(a.WellId!=b.WellId&&first.Pail.localPosition.y>second.Pail.localPosition.y,"two winches");
                    Check((balloon.transform.position-start).sqrMagnitude>.01f,"new motion ticking");
                    Snapshot(w,b.Id,()=>Act(w,b,FarmObject.Input(b)));
                    Act(w,a,FarmObject.Input(a));
                    Check(!Farm.CanPlace(w,second.transform.position),"protect extra well");

                    var third=layout.Benches[2];
                    a.Pos=b.Pos=third.Center;
                    Act(w,a,InteractionChecks.Seat(w,a,5));
                    Act(w,b,InteractionChecks.Seat(w,b,5),false);
                    Act(w,a,FarmObject.Input(a,Bench.Slide,1));
                    Farm.Tick(w,1);
                    Check(a.Seat==6&&a.Pos==third.Right,"third bench");
                    Act(w,a,InteractionChecks.Seat(w,a,0));
                    Check(a.Pos==third.Exit(6),"exit on correct side");

                    w.Money=CrewActions.CarPrice*3;
                    Act(w,a,Requests.BuyCar());
                    Act(w,b,Requests.BuyCar(),false);
                    level.Tick(w,.02f,true);
                    Check(w.Cars[1].Pos==spare.transform.position&&spare.gameObject.activeSelf,"two-bay limit");
                    c.Pos=spare.transform.position;
                    Act(w,c,Requests.Flight(2,default));
                    c.Pos=new Vector3(3,18,-8);
                    Act(w,c,Requests.Jump());
                    Farm.Tick(w,12);
                    Check(w.Cars[1].Pos==spare.transform.position&&!w.Cars[1].Auto&&Mathf.Approximately(w.Cars[1].Yaw,90),"autopilot bay rotation");
                    Check(FishBreeding.PetCapacity(w,MountKind.Spark)==3&&FishBreeding.PetCapacity(w,MountKind.Whale)==1,"yard slots");

                    a.Pack.SetStock(ItemId.Spark,4);
                    for(int i=0;i<3;i++)Act(w,a,Requests.Stock((int)MountKind.Spark));
                    Act(w,a,Requests.Stock((int)MountKind.Spark),false);
                    Check(a.Pack[ItemId.Spark]==1&&FishBreeding.AtHome(w,MountKind.Spark)==3,"stock all available places");

                    var bar=TrainRiders.Footboard(RailTrajectory.Platform,1)+new Vector3(0,-.74f,-2.61f);
                    a.Pos=RailTrajectory.Place(south.Frame,bar);
                    b.Pos=RailTrajectory.Place(north.Frame,bar);
                    Act(w,a,Requests.Interact(south.ObjectId,2,RailwayStation.Grab,1));
                    Act(w,b,Requests.Interact(north.ObjectId,2,RailwayStation.Grab,1));
                    Check(a.RailSeat==b.RailSeat&&a.RailDepot!=b.RailDepot,"same bar on different trains");
                    a.Pack.SetStock(ItemId.Rye,4);
                    a.Pack.SetStock(ItemId.Beet,2);
                    Snapshot(w,b.Id,()=>Act(w,a,FarmObject.Input(a,RailwayStation.Send)));
                    Act(w,b,FarmObject.Input(b,RailwayStation.Send),false);
                    c.Pos=north.Frame.Pos;
                    Act(w,c,Requests.Interact(north.ObjectId,1,RailwayStation.Send,0),false);
                    var idle=b.Pos;
                    Farm.Tick(w,2);
                    level.Tick(w,.1f,true);
                    Check(w.DispatchDepot==south.ObjectId&&south.Motion.Speed>0&&north.Motion.Speed==0&&b.Pos==idle,"single dispatch");
                    Check((a.Pos-RailTrajectory.Place(south.Frame,TrainRiders.Footboard(south.Motion.Position.x,1))).sqrMagnitude<.0001f,"rotated train");
                    var replica=Snapshot(w,a.Id);
                    Reload(w);
                    Check(replica.DispatchDepot==a.RailDepot,"late join in transit");
                    Farm.Tick(w,WorldQuery.TrainDuration-1.95f);
                    Check(w.Incursion>0&&w.Beasts.Count>0&&w.Beasts.TrueForAll(beast=>beast.Pos.z<0),"arrival at selected station");
                }
                Check(mill.ObjectId==0&&mill.Sails.localRotation==rest,"reset mill");
                Check(south.Motion==null&&north.Motion==null,"release rail state");
                using(var level=new FarmLevel(scenery,root.transform,Farm.Create(1,null,layout)))
                    Check(!spare.gameObject.activeSelf,"second session uses the original slots");
                var identity=LayoutIdentity.For(layout);
                Check(identity.Compare(LayoutIdentity.For(FarmLayout.Standard()).Packet)!=null,"reject another layout");
                Object.DestroyImmediate(root);
            }
            finally
            {
                Shader.SetGlobalVector("_VysotaAmbient",ambient);
                Shader.SetGlobalVector("_VysotaSun",sun);
                EditorSceneManager.ClosePreviewScene(scene);
                Check(active.isDirty==dirty,"original scene untouched");
            }
        }

        static void CheckMills(WorldState world,FarmLevel level,WindmillView first,WindmillView second,Worker a,Worker b)
        {
            var bad=Wire.Decode<FarmLayout>(Wire.Encode(world.Layout));
            bad.Objects[1].Frame.Pos=bad.Objects[0].Frame.Pos+Vector3.right*.5f;
            try { bad.Validate();throw new Exception("Overlapping objects accepted"); }
            catch(InvalidOperationException) {}
            bad.Objects[1].Frame.Pos=Vector3.forward*100;
            try { bad.Validate();throw new Exception("Object outside farm accepted"); }
            catch(InvalidOperationException) {}
            Check(LayoutIdentity.For(world.Layout).Compare(LayoutIdentity.For(bad).Packet)!=null,"layout includes mechanics");
            var obj=world.Objects.Single(o=>o.Id==first.ObjectId);
            var state=(Windmill)obj.State;
            var idle=(Windmill)world.Objects.Single(o=>o.Id==second.ObjectId).State;
            Check(world.Objects.Count(o=>o.State is Windmill)==2&&obj.Id>0&&first.ObjectId!=second.ObjectId&&!ReferenceEquals(state,idle),"mill IDs");
            Check(!Farm.CanPlace(world,first.transform.position),"protect machine footprint");
            var start=first.Zones.Single().Request(Windmill.Start);
            Act(world,a,start,false);
            a.Pos=b.Pos=first.transform.position+Vector3.back*3;
            Act(world,a,Requests.Interact(world.NextId+1,1,Windmill.Start,0),false);
            Act(world,a,Requests.Interact(obj.Id,1,999,0),false);
            Check(FarmCommands.Hint(world,a.Id,start)==Loc.Get("Mill.Start"),"start hint");
            var rotation=first.Sails.localRotation;
            var idleRotation=second.Sails.localRotation;
            var guest=Snapshot(world,b.Id,()=>
            {
                Act(world,a,start);
                Act(world,b,start,false);
                Farm.Tick(world,2);
            });
            Check(state.Turning&&state.Angle>0&&Mathf.Abs(state.Angle-2*360*24/WorldQuery.DayLength)<.001f&&
                !idle.Turning&&idle.Angle==0,"independent substeps");
            level.Tick(guest,.1f,false);
            Check(first.Sails.localRotation!=rotation&&second.Sails.localRotation==idleRotation,"guest animation");
            Reload(world);
            var stop=first.Zones.Single().Request(Windmill.Stop);
            Check(FarmCommands.Hint(guest,b.Id,stop)==Loc.Get("Mill.Stop"),"guest hint");
            Act(world,b,stop);
            float angle=state.Angle;
            Farm.Tick(world,.4f);
            Check(!state.Turning&&state.Angle==angle,"stop without losing angle");
            level.Tick(world,.1f,true);
            Check(Quaternion.Angle(first.Sails.localRotation,rotation*Quaternion.AngleAxis(-angle,Vector3.forward))<.1f,"stop pose");
            Reload(world);
            // The test mill offers two buttons, a hold and a stateful mode entirely in Gameplay/Windmill.
            var manual=first.Zones.Single().Request(Windmill.Manual);
            Act(world,a,manual);
            var old=FarmObject.Input(a,Windmill.Step,1);
            Act(world,b,start,false);
            Act(world,b,manual,false);
            var controlling=Snapshot(world,b.Id,()=>Act(world,a,old));
            Check(WorldQuery.Player(controlling,a.Id).OwnerId==first.ObjectId&&state.Angle!=angle,"manual control snapshot");
            Act(world,a,FarmObject.Input(a));
            Act(world,a,manual);
            Act(world,a,old,false);
            Act(world,a,FarmObject.Input(a));
            Act(world,b,manual);
            Act(world,b,FarmObject.Input(b));

            var bytes=Wire.Encode<FarmMechanic>(state);
            foreach(int offset in new[]{1,5})
            {
                var invalid=(byte[])bytes.Clone();
                invalid[offset]^=1;
                try { Wire.Decode<FarmMechanic>(invalid);throw new Exception("Invalid mechanic tag accepted"); }
                catch(InvalidDataException) {}
            }
        }

        static void Act(WorldState w,Worker p,IServerCall request,bool allowed=true)
        {
            var bytes=Wire.Encode(w);
            var result=FarmCommands.Evaluate(w,p.Id,request);
            Check(result.Allowed==allowed&&bytes.SequenceEqual(Wire.Encode(w)),request+" preview "+result.Hint);
            FarmCommands.Apply(w,p.Id,request);
            if(!allowed)Check(bytes.SequenceEqual(Wire.Encode(w)),request+" rejection");
        }

        static WorldState Snapshot(WorldState world,ulong guest,Action change=null)
        {
            byte[] data=null;
            bool delta=false;
            var server=new WorldReplication((id,patch,bytes)=>{delta=patch;data=bytes;});
            server.Join(guest,world);
            server.Broadcast(world,0);
            var client=new WorldReplication(null);
            var copy=client.Install(data,guest,null,false);
            Check(Wire.Encode(world).SequenceEqual(Wire.Encode(copy)),"full snapshot");
            if(change!=null)
            {
                change();
                server.Broadcast(world,.05f);
                copy=client.Install(data,guest,WorldQuery.Player(copy,guest),delta);
                Check(delta&&Wire.Encode(world).SequenceEqual(Wire.Encode(copy)),"guest delta");
            }
            return copy;
        }

        static void Reload(WorldState world)
        {
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            try
            {
                FarmSave.Save(world,path);
                var saved=FarmSave.Load(path);
                Check(Wire.Encode(world).SequenceEqual(Wire.Encode(saved)),"reload");
                CrewActions.ResetCrew(saved);
                Check(saved.DispatchDepot==world.DispatchDepot&&saved.Workers.All(p=>p.RailDepot==0),"release seats on load");
            }
            finally { File.Delete(path);File.Delete(path+".new");File.Delete(path+".bak"); }
        }
    }
}
