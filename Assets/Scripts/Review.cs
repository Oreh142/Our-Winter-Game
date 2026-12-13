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
    public sealed partial class FarmGame
    {
        string output;
        RenderTexture copy;
        Camera display;
        void RenderForTest(){
            if(!copy){
                copy=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
                copy.Create();
                display=GameObject.Find("Экран").GetComponent<Camera>();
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
            InputSystem.AddDevice<Keyboard>().MakeCurrent();
            InputSystem.AddDevice<Mouse>().MakeCurrent();
            output=Path.Combine(Application.dataPath,"../../Frames");
            Directory.CreateDirectory(output);
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-tcpTestHost")>=0) StartCoroutine(SocketTest(true));
            else if(Array.IndexOf(args,"-tcpTestGuest")>=0) StartCoroutine(SocketTest(false));
            else if(Array.IndexOf(args,"-steamTestHost")>=0) StartCoroutine(SteamTest());
            else StartCoroutine(Review());
        }
        IEnumerator Snap(string name,float delay=.44f)
        {
            yield return new WaitForSecondsRealtime(delay);
            RenderForTest();
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            RenderTexture.active=copy;
            tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);tex.Apply();RenderTexture.active=null;
            File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());Destroy(tex);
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
                session.Do(new FarmCommand{Target=3});
                session.Do(new FarmCommand{Tool=Tool.Sprinkler,Point=new Vector3(1.5f,0,-1.5f)});
                session.Me.Pitch=4;session.Me.Yaw=14;
                Debug.Log("QA host ready");
            }
            float limit=Time.realtimeSinceStartup+14;
            while(session!=null&&Time.realtimeSinceStartup<limit&&(session.Me==null||session.World.Workers.Count!=2))yield return null;
            if(session?.Me==null||session.World.Workers.Count!=2){Debug.LogError("QA connection timeout");Application.Quit(2);yield break;}
            if(!host){
                var w=session.World;
                bool late=w.Sites[2].Watered&&w.Sites.Exists(x=>x.Kind==SiteKind.Sprinkler);
                Debug.Log("QA client late join, sprinkler & wet plot = "+late+" seed="+w.Seed);
                session.Me.Pos=new Vector3(2,0,.74f);session.Me.Yaw=210;session.Me.Pitch=4;
                Teleport(session.Me);
                session.Do(new FarmCommand{Point=new Vector3(3,0,1.5f),Tool=Tool.Beet});
                yield return Snap("16-client");
            }else yield return Snap("15-host");
            yield return new WaitForSecondsRealtime(host?1.2f:.65f);
            var farm=session?.World;
            bool success=farm!=null&&farm.Sites.Exists(x=>x.Kind==SiteKind.Plot&&x.Pos==new Vector3(3,0,1.5f)&&x.Crop==Tool.Beet)&&farm.Seeds[1]==3;
            Debug.Log("QA "+(host?"host":"guest")+" shared plot = "+success+" seed="+farm?.Seed+" sent="+session?.Sent+" delta="+session?.DeltaCount);
            End(false);Application.Quit(success?0:3);
        }
        IEnumerator Review()
        {
            yield return new WaitForSecondsRealtime(.7f);
            yield return Snap("01-menu");
            Begin(Mode.Solo,true,false);
            yield return Snap("02-start");
            var p=session.Me;
            var w=session.World;
            string target=Aim(w,p);
            Debug.Log("QA aim = "+target+" pos="+p.Pos);
            if(Keyboard.current!=null){
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.E,Key.W));
                yield return null;yield return null;
                Debug.Log("QA input E "+Keyboard.current.eKey.isPressed+" p="+p.Pos+" watered="+w.Sites[2].Watered+" cam "+cam.transform.rotation.eulerAngles);
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));
                yield return Snap("20-pour",.19f);
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
            }
            yield return Snap("03-water");
            Debug.Log("QA movement = "+p.Pos+" watered "+w.Sites[2].Watered);
            ui.ToggleCraft();yield return Snap("04-craft");ui.ToggleCraft();
            p.Pitch=3;p.Yaw=5;
            yield return new WaitForSecondsRealtime(1.9f);
            w.Wave=1;w.Time=142;w.Phase=Phase.Sunset;
            foreach(var s in w.Sites)if(s.Kind==SiteKind.Plot){s.Growth=1;s.Watered=true;}
            yield return Snap("05-sunset");
            p.Pitch=33;p.Yaw=-34;
            Select(Tool.Sprinkler);
            yield return Snap("06-sprinkler");
            p.Pos=new Vector3(0,0,13.8f);p.Yaw=0;p.Pitch=13;Teleport(p);
            w.Harvest=new int[]{4,2,2};
            yield return Snap("07-station");
            Debug.Log("QA depot = "+Aim(w,p)+" pos="+p.Pos+" angle="+cam.transform.rotation.eulerAngles);
            if(Physics.Raycast(cam.transform.position,cam.transform.forward,out var rhit,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide))Debug.Log("QA ray "+rhit.collider.name);
            session.Do(new FarmCommand{Target=2});
            p.Pos=new Vector3(-4,0,5);p.Yaw=-26;p.Pitch=2;Teleport(p);
            w.Dispatch=18;w.Time=161;Select(Tool.Rye);
            yield return Snap("08-boss");
            w.Time=186;
            yield return Snap("09-night");
            ui.Back();yield return Snap("10-pause");
            ui.Back();
            w.Time=138;w.Wave=1;w.Beasts.Clear();w.Dispatch=0;
            p.Pos=new Vector3(0,0,-4);p.Pitch=-4;p.Yaw=5;Teleport(p);
            yield return new WaitForSecondsRealtime(3.2f);
            yield return Snap("17-view");
            p.Pos=new Vector3(23,0,14);p.Pitch=-8;p.Yaw=28;art.HideHands=true;Teleport(p);
            yield return Snap("18-vista");
            art.HideHands=false;p.Pos=new Vector3(0,0,-5);p.Pitch=0;p.Yaw=0;Teleport(p);
            w.Orders=2;w.BossOrder=2;w.Bosses=1;
            w.Beasts.Add(new Beast{Id=++w.NextId,Kind=BeastKind.Reaper,Hp=350,MaxHp=350,Pos=new Vector3(0,0,2)});
            yield return Snap("19-reaper");
            End(false);
            void Press(string label){
                foreach(var b in ui.Canvas.GetComponentsInChildren<UnityEngine.UI.Button>())
                    if(b.GetComponentInChildren<UnityEngine.UI.Text>().text==label) {b.onClick.Invoke();return;}
                Debug.LogError("QA button missing "+label);
            }
            Press("СЕТЕВАЯ ИГРА");
            yield return Snap("12-link");
            Press("X");
            Press("ПАМЯТКА РАБОТНИКА");yield return Snap("13-help");Press("X");
            Press("НАСТРОЙКИ");yield return Snap("14-options");Press("X");
            yield return Snap("11-return");
            Debug.Log("QA complete");
            Application.Quit();
        }
    }
}
#endif