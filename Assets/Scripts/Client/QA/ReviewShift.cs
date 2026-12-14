#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        // Record regular input and both render passes. Cuts skip the walks
        // between the well, tractor and parking bay. No state from the user's slot.
        IEnumerator FarmFilm()
        {
            yield return new WaitForSecondsRealtime(.65f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            var w=session.World;var p=session.Me;
            w.Time=24;w.Money=IslandPlots.IslandPrice(2)+28;p.Water=1;
            session.Me.Pack.SetStock(ItemId.Wood,3);session.Me.Pack.SetCrops(7,5,3);session.Me.Pack.SetStock(ItemId.Spark,2);session.Me.Pack.SetStock(ItemId.Whale,3);
            CrewControls.Skin(true);
            Select(Tool.WateringCan);
            StandAt(WorldQuery.Well+Vector3.back*2.85f,0,7);
            yield return new WaitForSecondsRealtime(.5f);
            Time.captureDeltaTime=1f/30;
            RenderForTest();
            var rgb=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            int count=0;
            using(var stream=System.IO.File.Create(System.IO.Path.Combine(output,"farm.rgb"))){
                IEnumerator Record(int frames){
                    for(int j=0;j<frames;j++){
                        yield return null;
                        RenderForTest();
                        RenderTexture.active=copy;
                        rgb.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);
                        RenderTexture.active=null;
                        var data=rgb.GetRawTextureData();
                        stream.Write(data,0,data.Length);
                        if(++count%100==0)Debug.Log($"QA capture {count} tractor={p.Tractor} score={w.Tractor.Combo} load={w.Tractor.TowCar} pos={p.Pos}");
                    }
                }
                void Pointer(Vector2 pt,MouseButton? button=null){
                    var m=new MouseState{position=pt};
                    InputSystem.QueueStateEvent(reviewMouse,button.HasValue?m.WithButton(button.Value):m);
                }
                yield return Tap(Key.E);
                yield return Record(18);
                var pivot=WellControls.WinchPixel(FarmLevel.CrankPin(WellControls.wellPos));
                var arm=WellControls.WinchPixel(FarmLevel.Handle(WellControls.wellPos,0))-pivot;
                for(int j=0;j<=120;j++){
                    float angle=-12*(60-Abs(j-60));
                    Pointer(pivot+(Vector2)(Quaternion.Euler(0,0,angle)*(Vector3)arm),MouseButton.Left);
                    yield return Record(j==60?16:1);
                }
                Pointer(Vector2.zero);
                yield return Record(14);
                yield return Tap(Key.Tab);
                yield return Record(24);
                for(int i=0;i<=30;i++){
                    var pt=Vector2.Lerp(ui.PackPoint(p.Pack.Find(ItemId.Wood)),ui.PackPoint(20),SmoothStep(0,1,i/30f));
                    Pointer(pt,MouseButton.Right);
                    yield return Record(1);
                }
                Pointer(ui.PackPoint(20));yield return Record(23);
                yield return Tap(Key.Tab);
                StandAt(w.Tractor.Pos+new Vector3(2.39f,0,-2.024f),-49.6f,9);
                yield return new WaitForSeconds(.45f);
                yield return Record(24);
                yield return Tap(Key.E);
                yield return Record(14);
                Hold(Key.W);yield return Record(16);
                Hold(Key.W,Key.D,Key.LeftShift,Key.Q);yield return Record(1);
                Hold();yield return Record(30);
                Hold(Key.W,Key.A,Key.Space);yield return Record(21);
                Hold(Key.Space);yield return Record(18);
                Hold();yield return Record(12);
                yield return Tap(Key.E);
                yield return new WaitForSeconds(.35f);
                yield return Tap(Key.M);
                yield return Record(36);
                session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=2});
                yield return Record(29);
                yield return Tap(Key.M);
                StandAt(SkyFishing.AirPad+Vector3.right*2.72f,-90,10);
                yield return new WaitForSeconds(.4f);
                yield return Tap(Key.F);
                yield return new WaitForSeconds(.38f);
                p.Pos=w.Tractor.Pos+Vector3.up*7.3f;
                FlightControls.velocity=Vector3.zero;
                var target=IslandPlots.IslandBay(2);
                var delta=target-p.Pos;
                p.Yaw=Atan2(delta.x,delta.z)*Rad2Deg;
                p.Pitch=14;
                yield return new WaitForSeconds(.55f);
                yield return Tap(Key.T);
                yield return Record(12);
                Hold(Key.W,Key.LeftShift,Key.Space);
                for(int i=0;i<50&&p.Pos.y<12;i++)yield return Record(1);
                Hold(Key.W,Key.LeftShift);
                for(int i=0;i<210&&Vector3.ProjectOnPlane(target-p.Pos,Vector3.up).magnitude>6.3f;i++)yield return Record(1);
                Hold();yield return Record(28);
                Hold(Key.LeftCtrl);
                for(int i=0;i<65&&p.Pos.y>7.58f;i++)yield return Record(1);
                Hold();yield return Record(15);
                yield return Tap(Key.T);
                for(int i=1;i<=21;i++){p.Pitch=Lerp(14,31,i/21f);yield return Record(1);}
                yield return Record(32);
            }
            Time.captureDeltaTime=0;
            UnityEngine.Object.Destroy(rgb);
            bool ok=p.Water==6&&p.Pack[20].Id==ItemId.Wood&&p.Pack[20].Count==2&&p.Pack[p.Pack.Find(ItemId.Wood)].Count==1&&w.Tractor.Score>0&&w.Tractor.TowCar==0&&IslandPlots.IslandAt(w.Tractor.Pos)==2;
            Debug.Log($"QA farm film complete={ok} frames={count} water={p.Water} stack={p.Pack[20].Count} score={w.Tractor.Score} destination={IslandPlots.IslandAt(w.Tractor.Pos)}");
            End(false);Application.Quit(ok?0:44);
        }

        IEnumerator WellTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            Begin(Mode.Solo,true,false);
            var w=session.World;var p=session.Me;
            w.Time=25;p.Water=1;
            Select(Tool.WateringCan);
            StandAt(WorldQuery.Well+Vector3.back*2.85f,0,7);
            yield return new WaitForSecondsRealtime(.47f);
            yield return Tap(Key.E);
            yield return Until(()=>p.WellId==1,"well interaction");
            yield return Snap("88-well",.38f);
            void MouseAt(Vector2 at,bool hold=true){
                var evt=new MouseState{position=at};
                InputSystem.QueueStateEvent(reviewMouse,hold?evt.WithButton(MouseButton.Left):evt);
            }
            Vector2 center=WellControls.WinchPixel(FarmLevel.CrankPin(WellControls.wellPos)),arm=WellControls.WinchPixel(FarmLevel.Handle(WellControls.wellPos,0))-center;
            MouseAt(center+arm);
            yield return null;yield return null;
            for(int i=1;i<=84;i++){
                MouseAt(center+(Vector2)(Quaternion.Euler(0,0,-9*i)*(Vector3)arm));
                yield return null;
            }
            yield return Snap("89-fill",.28f);
            Debug.Log("QA well depth="+p.Depth+" wet="+p.FullBucket+" grip="+WellControls.gripping);
            if(!p.FullBucket||p.Water!=1){Application.Quit(31);yield break;}
            for(int i=83;i>=0&&p.WellId>0;i--){
                MouseAt(center+(Vector2)(Quaternion.Euler(0,0,-9*i)*(Vector3)arm));
                yield return null;
            }
            MouseAt(center+arm,false);
            yield return Until(()=>p.WellId==0&&p.Water==6,"bucket up");
            Debug.Log("QA well water="+p.Water);
            for(int i=0;i<35;i++)Progression.Earn(w,(Discipline)(i%5),35+i);
            yield return new WaitForSecondsRealtime(.33f);
            yield return Tap(Key.P);
            yield return new WaitForSecondsRealtime(.3f);
            ui.PressControl(nameof(LedgerView.Upgrades));
            yield return Snap("90-ledger",.42f);
            yield return Until(()=>w.Career.Skills[0]>=1,"skill purchase");
            yield return Tap(Key.P);
            w.Time=WorldQuery.NightAt+5;w.Tamed=3;
            yield return new WaitForSecondsRealtime(.32f);
            yield return Tap(Key.G);
            yield return Until(()=>SkyFishing.Riding(p),"saddle");
            p.Pos=new Vector3(0,17,0);p.Pitch=0;
            yield return new WaitForSecondsRealtime(.46f);
            var d=SkyFishing.FishAt(w,1,.18f)-p.Pos;
            p.Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            yield return null;yield return null;
            MouseAt(Vector2.zero);
            yield return null;yield return null;
            MouseAt(Vector2.zero,false);
            yield return Until(()=>p.Hook!=0,"mounted cast");
            yield return Snap("91-onfish",.58f);
            yield return Until(()=>p.Bite<=0,"mounted bite");
            bool down=false;
            for(float end=Time.realtimeSinceStartup+12;p.Hook!=0&&Time.realtimeSinceStartup<end;){
                if(p.Tension<.14f&&!down){MouseAt(Vector2.zero);down=true;}
                if(p.Tension>.75f&&down){MouseAt(Vector2.zero,false);down=false;}
                yield return null;
            }
            MouseAt(Vector2.zero,false);
            Debug.Log($"QA saddle catch={p.Landed} XP={w.Career.XP}");
            bool ok=p.Landed==1&&SkyFishing.Riding(p);End(false);Application.Quit(ok?0:32);
        }

        IEnumerator ToolsTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.6f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37485");
            if(host){session.World.Time=18;session.World.Money=IslandPlots.IslandPrice(1);}
            yield return Until(()=>session.Me!=null&&session.World.Workers.Count==2,"tools connection");
            if(host){
                var w=session.World;var guest=w.Workers[1];
                guest.Water=0;Progression.Earn(w,Discipline.Field,180);
                yield return Until(()=>guest.WellId>0,"guest at well");
                yield return Until(()=>guest.FullBucket,"guest full bucket");
                yield return Until(()=>guest.Water==6&&guest.WellId==0,"guest full can");
                yield return Until(()=>guest.Tractor,"guest on tractor");
                yield return Until(()=>w.Tractor.Score>0&&!guest.Tractor,"guest finished ride");
            }else{
                yield return Until(()=>session.Me.Water==0,"tools ready");
                yield return new WaitForSecondsRealtime(.44f);
                Select(Tool.WateringCan);
                StandAt(WorldQuery.Well+Vector3.back*2.85f,0,7);
                yield return new WaitForSecondsRealtime(.33f);
                yield return Tap(Key.E);
                yield return Until(()=>session.Me.WellId==1,"client well");
                Hold(Key.D);
                yield return Until(()=>session.Me.FullBucket,"client water");
                Hold();yield return new WaitForSecondsRealtime(.32f);
                Hold(Key.A);
                yield return Until(()=>session.Me.WellId==0&&session.Me.Water==6,"client can");
                Hold();
                session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=1});
                session.Do(new FarmCommand{Action=Verb.Study,Target=1});
                session.Do(PackInventory.StackMove(session.Me.Pack,0,35));
                yield return Until(()=>!session.Me.Pack[35].Empty,"personal layout");
                StandAt(TractorActions.TractorHome+new Vector3(2.39f,0,-2.024f),-49.6f,9);
                yield return new WaitForSecondsRealtime(.36f);
                yield return Tap(Key.E);
                yield return Until(()=>session.Me.Tractor,"client tractor");
                yield return new WaitForSecondsRealtime(.37f);
                Hold(Key.W);
                yield return new WaitForSecondsRealtime(.48f);
                yield return Tap(Key.Q);
                yield return Until(()=>session.World.Tractor.Combo>0,"client combo");
                yield return Tap(Key.E);
                yield return Until(()=>session.World.Tractor.Score>0&&!session.Me.Tractor,"client bank");
            }
            var state=session.World;
            bool ok=state.Workers[1].Water==6&&IslandPlots.Owned(state,1)&&state.Money==0&&state.Career.Skills[1]==1&&!state.Workers[1].Pack[35].Empty&&state.Workers[0].Pack[35].Empty&&state.Tractor.Best>0;
            Debug.Log($"QA tools sync={ok} tractor={state.Tractor.Score} sent={session.Sent} delta={session.DeltaCount}");
            yield return new WaitForSecondsRealtime(host?1.5f:.65f);
            End(false);Application.Quit(ok?0:41);
        }

        IEnumerator LineTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.6f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37484");
            if(host){session.World.Time=22;session.World.Money=IslandPlots.IslandPrice(2);session.World.Tamed=1;}
            yield return Until(()=>session.Me!=null&&session.World.Workers.Count==2,"line connection");
            yield return new WaitForSecondsRealtime(.5f);
            StandAt(new Vector3(0,0,host?-15:-5),host?0:180,3);
            if(host){
                yield return new WaitForSecondsRealtime(.88f);
                yield return Tap(Key.C);
                if(session.Me.Snag!=0){Application.Quit(35);yield break;}
                yield return Tap(Key.G);
                yield return Until(()=>SkyFishing.Riding(session.Me),"host on fish");
                yield return new WaitForSecondsRealtime(.58f);
                session.Me.Pitch=17;
                yield return null;yield return null;
                yield return Tap(Key.C);
                yield return Until(()=>session.Me.Snag!=0,"crew cast");
                InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
                yield return Snap("92-pull",.48f);
                yield return Until(()=>session.Me.Snag==0,"friend freed");
                InputSystem.QueueStateEvent(reviewMouse,new MouseState());
                var q=session.World.Workers[1];
                Debug.Log($"QA partner pulled={q.Pos.z} cooldown={q.Grace}");
                if(q.Grace<=0||q.Pos.z> -6){Application.Quit(33);yield break;}
                session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=2});
                yield return Until(()=>session.World.Workers[1].Car==1,"guest pilot");
                yield return Until(()=>session.World.Cars[0].Auto,"observe auto");
                yield return Until(()=>!session.World.Cars[0].Auto,"observe park");
                yield return new WaitForSecondsRealtime(2.2f);
            }else{
                yield return Until(()=>session.Me.HookedBy!=0,"tether");
                yield return Snap("93-struggle",.26f);
                for(int j=0;j<RescueLines.EscapeTaps;j++)yield return Tap(Key.Space);
                yield return Until(()=>!RescueLines.Guided(session.Me)&&IslandPlots.Owned(session.World,2),"crew escape and island");
                StandAt(SkyFishing.AirPad+Vector3.right*2.49f,-90,12);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Tap(Key.F);
                yield return Until(()=>session.Me.Car==1,"pilot");
                Hold(Key.Space,Key.W);
                yield return Until(()=>session.Me.Pos.y>10,"lift");
                Hold();yield return new WaitForSecondsRealtime(.3f);
                yield return Tap(Key.X);
                yield return Until(()=>session.World.Cars[0].Auto&&!session.Me.Flying,"autopilot");
                yield return Snap("94-jump",.23f);
                yield return Until(()=>!session.World.Cars[0].Auto&&!RescueLines.Guided(session.Me),"autopilot return");
                yield return Snap("95-auto",.42f);
            }
            var c=session.World.Cars[0];
            bool ok=Vector3.Distance(c.Pos,SkyFishing.AirPad)<.1f&&!c.Auto&&IslandPlots.Owned(session.World,2);
            Debug.Log("QA line and jump="+ok+" pos="+c.Pos);
            if(!host)yield return new WaitForSecondsRealtime(2.55f);
            End(false);Application.Quit(ok?0:34);
        }
    }
}
#endif
