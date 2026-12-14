#if VYSOTA_QA
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal string output;
        Mouse reviewMouse;
        Keyboard reviewKeyboard;
        bool reviewFailed;
        RenderTexture copy;
        Camera display;
        void RenderForTest(){
            if(!copy){
                copy=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                copy.Create();
                display=ui.Canvas.GetComponent<Canvas>().worldCamera;
                display.targetTexture=copy;
                var canvas=ui.Canvas.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=display;
                canvas.planeDistance=10;
                display.cullingMask=1<<5;
                cam.cullingMask&=~(1<<5);
            }
            foreach(var item in ui.Canvas.GetComponentsInChildren<RectTransform>(true))item.gameObject.layer=5;
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(cam,new UniversalRenderPipeline.SingleCameraRequest{destination=cam.targetTexture});
            RenderPipeline.SubmitRenderRequest(display,new UniversalRenderPipeline.SingleCameraRequest{destination=copy});
        }
        void BeginTest()
        {
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            // Only scripted input belongs to this hidden QA instance. Native clicks
            // from a simultaneously running game must not trigger an attack or cast.
            InputSystem.onEvent+=(input,device)=>{
                if(device!=null&&device.native&&(device is Keyboard||device is Mouse)&&
                    (input.IsA<StateEvent>()||input.IsA<DeltaStateEvent>()))input.handled=true;
            };
            reviewKeyboard=InputSystem.AddDevice<Keyboard>();
            reviewKeyboard.MakeCurrent();
            reviewMouse=InputSystem.AddDevice<Mouse>();
            reviewMouse.MakeCurrent();
            Inputs.UseReviewDevices(reviewKeyboard,reviewMouse);
            output=Path.Combine(Application.dataPath,"../../Frames07");
            Directory.CreateDirectory(output);
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-fieldHost")>=0)owner.StartCoroutine(FieldArtTest(true));
            else if(Array.IndexOf(args,"-fieldGuest")>=0)owner.StartCoroutine(FieldArtTest(false));
            else if(Array.IndexOf(args,"-handTest")>=0)owner.StartCoroutine(HandTest());
            else if(Array.IndexOf(args,"-handFilm")>=0)owner.StartCoroutine(HandFilm());
            else if(Array.IndexOf(args,"-stormTest")>=0)owner.StartCoroutine(StormTest());
            else if(Array.IndexOf(args,"-stormFilm")>=0)owner.StartCoroutine(StormFilm());
            else if(Array.IndexOf(args,"-groveTest")>=0)owner.StartCoroutine(GroveTest());
            else if(Array.IndexOf(args,"-workshopTest")>=0)owner.StartCoroutine(WorkshopTest());
            else if(Array.IndexOf(args,"-tankTest")>=0)owner.StartCoroutine(TankTest());
            else if(Array.IndexOf(args,"-benchFilm")>=0)owner.StartCoroutine(BenchFilm());
            else if(Array.IndexOf(args,"-tuningTest")>=0)owner.StartCoroutine(TuningTest());
            else if(Array.IndexOf(args,"-hatcheryTest")>=0)owner.StartCoroutine(HatcheryTest());
            else if(Array.IndexOf(args,"-seasonsTest")>=0)owner.StartCoroutine(SeasonsTest());
            else if(Array.IndexOf(args,"-seatHost")>=0)owner.StartCoroutine(SeatTest(true));
            else if(Array.IndexOf(args,"-seatGuest")>=0)owner.StartCoroutine(SeatTest(false));
            else if(Array.IndexOf(args,"-parkingTest")>=0)owner.StartCoroutine(ParkingTest());
            else if(Array.IndexOf(args,"-controlsTest")>=0)owner.StartCoroutine(ControlsTest());
            else if(Array.IndexOf(args,"-hotbarTest")>=0)owner.StartCoroutine(HotbarTest());
            else if(Array.IndexOf(args,"-packTest")>=0)owner.StartCoroutine(PackTest());
            else if(Array.IndexOf(args,"-tractorTest")>=0)owner.StartCoroutine(TractorTest());
            else if(Array.IndexOf(args,"-islandTest")>=0)owner.StartCoroutine(IslandTest());
            else if(Array.IndexOf(args,"-wellTest")>=0)owner.StartCoroutine(WellTest());
            else if(Array.IndexOf(args,"-toolsHost")>=0)owner.StartCoroutine(ToolsTest(true));
            else if(Array.IndexOf(args,"-toolsGuest")>=0)owner.StartCoroutine(ToolsTest(false));
            else if(Array.IndexOf(args,"-lineHost")>=0)owner.StartCoroutine(LineTest(true));
            else if(Array.IndexOf(args,"-lineGuest")>=0)owner.StartCoroutine(LineTest(false));
            else if(Array.IndexOf(args,"-farmFilm")>=0)owner.StartCoroutine(FarmFilm());
            else if(Array.IndexOf(args,"-trainFilm")>=0)owner.StartCoroutine(TrainFilm());
            else if(Array.IndexOf(args,"-dropHost")>=0)owner.StartCoroutine(DropTest(true));
            else if(Array.IndexOf(args,"-dropGuest")>=0)owner.StartCoroutine(DropTest(false));
            else if(Array.IndexOf(args,"-crewHost")>=0)owner.StartCoroutine(CrewTest(true));
            else if(Array.IndexOf(args,"-crewGuest")>=0)owner.StartCoroutine(CrewTest(false));
            else if(Array.IndexOf(args,"-railHost")>=0)owner.StartCoroutine(RailTest(true));
            else if(Array.IndexOf(args,"-railGuest")>=0)owner.StartCoroutine(RailTest(false));
            else if(Array.IndexOf(args,"-tcpTestHost")>=0) owner.StartCoroutine(SocketTest(true));
            else if(Array.IndexOf(args,"-tcpTestGuest")>=0) owner.StartCoroutine(SocketTest(false));
            else if(Array.IndexOf(args,"-steamTestHost")>=0) owner.StartCoroutine(SteamTest());
            else owner.StartCoroutine(Review());
        }
        IEnumerator Snap(string name,float delay=.44f)
        {
            yield return new WaitForSecondsRealtime(delay);
            RenderForTest();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            RenderTexture.active=copy;
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());UnityEngine.Object.Destroy(tex);
            Debug.Log("QA frame "+name+" "+Screen.width+"x"+Screen.height);
            yield return null;
        }
        IEnumerator SteamTest()
        {
            yield return null;
            bool success=false;
            using(var scope=Session.Build(Mode.Steam)){
                try{
                    var transport=(ITransport)scope.Resolve(typeof(ITransport));
                    transport.Start(true,"");
                    transport.Pump();
                    success=transport.HostId>0;
                }catch(Exception ex){Debug.Log("QA Steam unavailable "+ex.GetBaseException().Message);}
            }
            Debug.Log("QA Steam AppID 480 P2P listen = "+success);
            Application.Quit(success?0:1);
        }
        IEnumerator SocketTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.65f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37480");
            if(host&&session!=null){
                session.Me.Pos=new Vector3(0,0,-2.75f);
                Teleport(session.Me);
                Select(Tool.WateringCan);
                session.Do(new FarmCommand{Target=3});
                session.Me.Pack.SetStock(ItemId.Sprinkler,1);
                Select(Tool.Sprinkler);
                session.Do(new FarmCommand{Tool=Tool.Sprinkler,Point=new Vector3(1.5f,0,-1.5f)});
                var pump=session.World.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
                Select(Tool.WateringCan);
                session.Do(new FarmCommand{Target=pump.Id});
                session.Me.Pitch=4;session.Me.Yaw=14;
                session.World.Time=WorldQuery.NightAt+2;
                session.World.Phase=Phase.Night;
                session.World.Wave=1;
                session.Me.Pack.Tier=1;
                session.Me.Pos=SkyFishing.AirPad;
                session.Do(new FarmCommand{Action=Verb.Flight});
                session.Me.Pos=new Vector3(-6,14,1);
                Debug.Log("QA host ready");
            }
            float limit=Time.realtimeSinceStartup+14;
            while(session!=null&&Time.realtimeSinceStartup<limit&&(session.Me==null||session.World.Workers.Count!=2))yield return null;
            if(session?.Me==null||session.World.Workers.Count!=2){Debug.LogError("QA connection timeout");Application.Quit(2);yield break;}
            string guestProfile=session.World.Workers[1].Profile;
            if(!host){
                var w=session.World;
                bool late=w.Workers[0].Flying&&w.Workers[0].Pack.Tier==1&&w.Sites[2].Watered&&w.Sites.Exists(x=>x.Kind==SiteKind.Sprinkler&&x.Tank>0);
                Debug.Log("QA client late join, sprinkler & wet plot = "+late+" seed="+w.Seed);
                session.Me.Pos=new Vector3(2,0,.74f);session.Me.Yaw=210;session.Me.Pitch=4;
                Teleport(session.Me);
                Select(Tool.Beet);
                session.Do(new FarmCommand{Point=new Vector3(3,0,1.5f),Tool=Tool.Beet});
                if(!late){Debug.LogError("late flight");Application.Quit(4);yield break;}
                yield return new WaitForSecondsRealtime(.26f);
                session.Me.Pos=CrewActions.Parking(2)+Vector3.right*1.64f;
                Teleport(session.Me);session.Do(new FarmCommand{Action=Verb.Flight,Target=2});
                float waitUntil=Time.realtimeSinceStartup+6;
                while(!session.Me.Flying&&Time.realtimeSinceStartup<waitUntil)yield return null;
                session.Me.Pos=new Vector3(0,16,-8);session.Me.Pitch=6;session.Me.Yaw=-22;
                session.Do(new FarmCommand{Action=Verb.Cast,Target=4});
                InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
                yield return Snap("16-client",.55f);
            }else{
                session.World.Money=CrewActions.CarPrice;
                session.Do(new FarmCommand{Action=Verb.BuyCar});
                session.Me.Yaw=140;
                yield return Snap("15-host",3.15f);
            }
            float deadline=Time.realtimeSinceStartup+11;
            // The guest leaves after docking. The host checks that same profile once it is offline.
            while(session?.World!=null&&Time.realtimeSinceStartup<deadline&&
                (host ? session.World.Workers.Count>1 : session.Me!=null&&session.Me.Pack[ItemId.Spark]<1))yield return null;
            if(!host&&session?.World!=null){
                InputSystem.QueueStateEvent(reviewMouse,new MouseState());
                session.Me.Pos=CrewActions.Parking(2);
                session.Do(new FarmCommand{Action=Verb.Flight});
            }
            yield return new WaitForSecondsRealtime(host?.77f:.42f);
            var farm=session?.World;
            var guestPack=host ? farm?.Absent.Find(entry=>entry.Profile==guestProfile)?.Pack : session?.Me?.Pack;
            Debug.Log("QA fish="+guestPack?[ItemId.Spark]+" pack="+farm?.Workers[0].Pack.Tier+" dock="+(host||session?.Me?.Flying==false));
            bool success=guestPack!=null&&guestPack[ItemId.Spark]==1&&farm.Workers[0].Pack[ItemId.Spark]==0&&farm.Workers[0].Pack.Tier==1&&
                (host||!session.Me.Flying)&&farm.Sites.Exists(x=>x.Kind==SiteKind.Plot&&x.Pos==new Vector3(3,0,1.5f)&&x.Crop==Tool.Beet)&&
                guestPack[ItemId.BeetSeed]==3&&farm.Workers[0].Pack[ItemId.BeetSeed]==4;
            Debug.Log("QA "+(host?"host":"guest")+" shared plot = "+success+" seed="+farm?.Seed+" sent="+session?.Sent+" delta="+session?.DeltaCount);
            End(false);Application.Quit(success?0:3);
        }
        IEnumerator FlightReview()
        {
            var p=session.Me;
            var w=session.World;
            w.Time=WorldQuery.NightAt+2;w.Phase=Phase.Night;w.Wave=1;
            p.Pos=new Vector3(-1.75f,0,-7.2f);p.Pitch=9;p.Yaw=-59;Teleport(p);
            yield return Snap("21-motor",.57f);
            void KeyPress(params Key[] keys)=>InputSystem.QueueStateEvent(reviewKeyboard,new KeyboardState(keys));
            KeyPress(Key.F);yield return null;yield return null;KeyPress();
            float stop=Time.realtimeSinceStartup+5;
            while(!p.Flying&&Time.realtimeSinceStartup<stop)yield return null;
            KeyPress(Key.Space);
            while(p.Pos.y<11.9f&&Time.realtimeSinceStartup<stop)yield return null;
            Debug.Log("QA flight input "+p.Flying+" height "+p.Pos.y);
            if(!p.Flying){Debug.LogError("No takeoff");yield break;}
            KeyPress(Key.W,Key.Space);
            yield return Snap("22-night",.75f);
            KeyPress();yield return new WaitForSecondsRealtime(.7f);
            p.Pos=new Vector3(0,17,0);p.Pitch=4;
            w.Time=WorldQuery.NightAt+4;
            p.Yaw=35;
            yield return Snap("23-school",.35f);
            art.HideHands=true;
            yield return Snap("31-sky",.18f);
            art.HideHands=false;
            Vector3 delta=SkyFishing.FishAt(w,1,.12f)-p.Pos;
            p.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            p.Pitch=1;
            yield return null;yield return null;
            Debug.Log("QA aim fish "+FlightControls.FocusFish);
            void Wind(bool hold){
                reviewMouse.MakeCurrent();
                InputSystem.QueueStateEvent(reviewMouse,hold?new MouseState().WithButton(MouseButton.Left):new MouseState());
            }
            Wind(true);yield return null;yield return null;Wind(false);
            Debug.Log("QA hooked "+p.Hook);
            yield return Snap("24-line",.43f);
            int fish=p.Hook;
            if(fish==0){Debug.LogError("No fish in reticle");}
            else{
                while(p.Bite>0)yield return null;
                Wind(true);yield return Snap("25-bite",.97f);
                float limit=Time.realtimeSinceStartup+11;
                bool pull=true;
                while(p.Hook!=0&&Time.realtimeSinceStartup<limit){
                    if(p.Tension>.76f&&pull){Wind(false);pull=false;}
                    if(p.Tension<.14f&&!pull){Wind(true);pull=true;}
                    yield return null;
                }
                Wind(false);
                Debug.Log("QA catch "+p.Landed+" small="+session.Me.Pack[ItemId.Spark]+" big="+session.Me.Pack[ItemId.Whale]);
                if(p.Landed!=1)Debug.LogError("Fish escaped");
            }
            yield return Snap("26-caught",.31f);
            session.Do(new FarmCommand{Action=Verb.Flight});
            if(!p.Flying)Debug.LogError("QA unseated in sky");
            p.Pos=SkyFishing.AirPad+Vector3.up*2;
            KeyPress(Key.LeftCtrl);yield return new WaitForSecondsRealtime(.92f);
            KeyPress(Key.F);yield return null;yield return null;KeyPress();
            yield return new WaitForSecondsRealtime(.38f);
            Debug.Log("QA docked "+!p.Flying);
            session.Me.Pack.SetStock(ItemId.Wood,6);session.Me.Pack.SetStock(ItemId.Iron,4);w.Money=PackEconomy.FirstPackCost+6;
            ui.HudScreen.ToggleCraft();yield return Snap("27-gear");
            ui.PressControl(nameof(RecipesView.Improve));
            yield return Snap("28-pack");
            ui.PressControl(nameof(RecipesView.Choice),1);
            yield return Snap("32-tamed");
            if(w.Tamed!=2||session.Me.Pack[ItemId.Whale]!=0)Debug.LogError("QA missing tame");
            Debug.Log("QA backpack "+session.Me.Pack.Tier);
            ui.HudScreen.ToggleCraft();yield return new WaitForSecondsRealtime(.32f);
            KeyPress(Key.G);yield return null;yield return null;KeyPress();
            yield return new WaitForSecondsRealtime(2.3f);
            Debug.Log("QA G ride "+SkyFishing.Riding(p)+" kind="+p.Ride);
            if(!SkyFishing.Riding(p))Debug.LogError("QA boarding failed");
            w.Time=21;
            p.Yaw=66;p.Pitch=15;p.Pos=new Vector3(21,21,-7);
            art.HideHands=true;
            yield return Snap("33-whale",.57f);
            p.Pos=new Vector3(31,24,-3);p.Pitch=28;p.Yaw=93;
            yield return Snap("34-volume",.38f);
            art.HideHands=false;
            p.Pos=new Vector3(0,2,-8);
            KeyPress(Key.LeftCtrl);yield return new WaitForSecondsRealtime(.88f);
            KeyPress(Key.G);yield return null;yield return null;KeyPress();
            yield return new WaitForSecondsRealtime(.5f);
            session.Me.Pack.SetStock(ItemId.Spark,1);
            session.Do(new FarmCommand{Action=Verb.Tame,Target=1});
            session.Do(new FarmCommand{Action=Verb.Mount,Target=1});
            yield return new WaitForSecondsRealtime(.53f);
            p.Pos=new Vector3(24,11.99f,7);p.Yaw=15;p.Pitch=6;
            yield return Snap("35-rider",.72f);
            art.HideHands=true;
            p.Pos=new Vector3(15,17,2);p.Yaw=2;p.Pitch=10;
            yield return Snap("46-sunride",.38f);
            yield return PenTest(w,p);
            art.HideHands=false;
            session.Do(new FarmCommand{Action=Verb.Flight});
            yield return new WaitForSecondsRealtime(.48f);
            w.Time=WorldQuery.NightAt+19;w.Wave=2;
            p.Pos=new Vector3(0,0,11.65f);p.Yaw=-31;p.Pitch=0;Teleport(p);
            yield return Snap("29-beams");
            w.Beasts.Add(new Beast{Id=++w.NextId,Kind=BeastKind.Wisp,Pos=new Vector3(-2,0,15.5f),Hp=31,MaxHp=31});
            w.Beasts.Add(new Beast{Id=++w.NextId,Kind=BeastKind.Mite,Pos=new Vector3(.5f,0,14f),Hp=24,MaxHp=24});
            p.Yaw=-6;p.Pitch=11;
            yield return Snap("30-raid",.65f);
            w.Beasts.Clear();
        }
        static void CheckLegacy(string sample)
        {
            if(File.Exists(sample)&&File.ReadAllBytes(sample)[0]<9){
                var original=File.ReadAllBytes(sample);
                string suffix=original[0]==3?".v01":original[0]==4?".v02":original[0]==5?".v03":original[0]==6?".v04":original[0]==7?".v05":".v06";
                var legacy=FarmSave.Load(sample);
                Farm.Tick(legacy,.02f);
                string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
                try{
                    File.WriteAllBytes(path,original);
                    FarmSave.Save(legacy,path);FarmSave.Save(legacy,path);
                    bool saved=System.Linq.Enumerable.SequenceEqual(original,File.ReadAllBytes(path+suffix))
                        &&System.Linq.Enumerable.SequenceEqual(Wire.Encode(legacy),Wire.Encode(FarmSave.Load(path)));
                    Debug.Log("QA old save "+suffix+", migration, backup = "+saved);
                    if(!saved)Debug.LogError("QA save migration mismatch");
                }finally{
                    File.Delete(path);File.Delete(path+suffix);File.Delete(path+".bak");
                }
            }
        }
        IEnumerator Review()
        {
            Application.logMessageReceived+=(message,stack,type)=>{
                if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)reviewFailed=true;
            };
            yield return new WaitForSecondsRealtime(.7f);
            yield return Snap("01-menu");
            string sample=Environment.GetEnvironmentVariable("VYSOTA_LEGACY_TEST");
            if(!string.IsNullOrEmpty(sample)){
                if(Directory.Exists(sample)){
                    foreach(var slot in Directory.GetFiles(sample,"sovhoz.vys.v0?"))CheckLegacy(slot);
                }else CheckLegacy(sample);
            }
            Begin(Mode.Solo,true,false);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-yardTest")>=0){
                var p0=session.Me;
                session.World.Tamed=3;
                session.Do(new FarmCommand{Action=Verb.Mount,Target=1});
                yield return PenTest(session.World,p0);
                End(false);Application.Quit();yield break;
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-spiderTest")>=0){
                yield return CargoReview(session.World,session.Me);
                End(false);Application.Quit();yield break;
            }
            Select(Tool.WateringCan);
            yield return Snap("02-start");
            var p=session.Me;
            var w=session.World;
            string target=Aim(w,p);
            Debug.Log("QA aim = "+target+" pos="+p.Pos);
            if(reviewKeyboard!=null){
                InputSystem.QueueStateEvent(reviewKeyboard,new KeyboardState(Key.E,Key.W));
                yield return null;yield return null;
                Debug.Log("QA input E "+reviewKeyboard.eKey.isPressed+" p="+p.Pos+" watered="+w.Sites[2].Watered+" cam "+cam.transform.rotation.eulerAngles);
                InputSystem.QueueStateEvent(reviewKeyboard,new KeyboardState(Key.W));
                yield return Snap("20-pour",.19f);
                InputSystem.QueueStateEvent(reviewKeyboard,new KeyboardState());
            }
            yield return Snap("03-water");
            Debug.Log("QA movement = "+p.Pos+" watered "+w.Sites[2].Watered);
            ui.HudScreen.ToggleCraft();yield return Snap("04-craft");ui.HudScreen.ToggleCraft();
            yield return FlightReview();
            w.Time=15;w.Wave=0;w.Phase=Phase.Day;
            p.Pos=new Vector3(0,0,-4);Teleport(p);
            p.Pitch=3;p.Yaw=5;
            yield return new WaitForSecondsRealtime(1.9f);
            w.Wave=1;w.Time=258;w.Phase=Phase.Sunset;
            foreach(var s in w.Sites)if(s.Kind==SiteKind.Plot){s.Growth=1;s.Watered=true;}
            yield return Snap("05-sunset");
            p.Pitch=33;p.Yaw=-34;
            session.Me.Pack.SetStock(ItemId.Sprinkler,1);
            Select(Tool.Sprinkler);
            yield return Snap("06-sprinkler");
            p.Pos=new Vector3(0,0,13.8f);p.Yaw=0;p.Pitch=13;Teleport(p);
            session.Me.Pack.SetCrops(4,2,2);
            yield return Snap("07-station");
            Debug.Log("QA depot = "+Aim(w,p)+" pos="+p.Pos+" angle="+cam.transform.rotation.eulerAngles);
            if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var rhit,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))Debug.Log("QA ray "+rhit.collider.name);
            session.Do(new FarmCommand{Target=2});
            p.Pos=new Vector3(-4,0,5);p.Yaw=-26;p.Pitch=2;Teleport(p);
            w.Dispatch=.12f;w.Time=266;Select(Tool.Rye);
            yield return new WaitForSecondsRealtime(1.17f);
            yield return Snap("08-boss");
            w.Time=WorldQuery.NightAt+30;
            yield return Snap("09-night");
            ui.Back();yield return Snap("10-pause");
            ui.Back();
            w.Time=258;w.Wave=1;w.Beasts.Clear();w.Dispatch=w.Incursion=0;
            p.Pos=new Vector3(0,0,-4);p.Pitch=-4;p.Yaw=5;Teleport(p);
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Snap("17-view");
            p.Pos=new Vector3(23,0,14);p.Pitch=-8;p.Yaw=28;art.HideHands=true;Teleport(p);
            yield return Snap("18-vista");
            art.HideHands=false;p.Pos=new Vector3(0,0,-5);p.Pitch=0;p.Yaw=0;Teleport(p);
            w.Orders=2;w.BossOrder=2;w.Bosses=1;
            w.Beasts.Add(new Beast{Id=++w.NextId,Kind=BeastKind.Reaper,Hp=350,MaxHp=350,Pos=new Vector3(0,0,2)});
            yield return Snap("19-reaper");
            yield return CargoReview(w,p);
            End(false);
            ui.PressControl(nameof(TitleView.Multiplayer));
            yield return Snap("12-link");
            ui.PressControl(nameof(StationScreen.Close));
            ui.PressControl(nameof(TitleView.Help));yield return Snap("13-help");ui.PressControl(nameof(StationScreen.Close));
            ui.PressControl(nameof(TitleView.Settings));yield return Snap("14-options");ui.PressControl(nameof(StationScreen.Close));
            yield return Snap("11-return");
            Debug.Log("QA complete, success="+!reviewFailed);
            Application.Quit(reviewFailed?45:0);
        }
    }
}
#endif
