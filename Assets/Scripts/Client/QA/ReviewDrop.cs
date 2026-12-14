#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        // Fixed frame steps keep the recording independent of the speed of GPU readback.
        // The normal game update, keyboard actions and both render passes still run.
        IEnumerator TrainFilm()
        {
            yield return new WaitForSecondsRealtime(.53f);
            Begin(Mode.Solo,true,false);
            session.World.Time=19;
            session.Me.Pack.SetStock(ItemId.Rye,4);session.Me.Pack.SetStock(ItemId.Beet,2);
            StandAt(new Vector3(-1.9f,.15f,16.42f),0,-6);
            yield return new WaitForSecondsRealtime(.5f);
            Time.captureDeltaTime=1f/30;
            RenderForTest();
            var color=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            using(var outputFile=System.IO.File.Create(System.IO.Path.Combine(output,"train.rgb"))){
                for(int i=0;i<660;i++){
                    if(i==34)Hold(Key.F);
                    if(i==76)Hold(Key.E);
                    if(i==37||i==79)Hold();
                    yield return null;
                    // A hidden Windows player can skip automatic rendering.
                    RenderForTest();
                    RenderTexture.active=copy;
                    color.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);
                    RenderTexture.active=null;
                    var data=color.GetRawTextureData();
                    outputFile.Write(data,0,data.Length);
                    if(i%90==0)Debug.Log($"QA film {i} train={session.World.Dispatch} fall={session.Me.FallTime} pos={session.Me.Pos}");
                }
            }
            Time.captureDeltaTime=0;
            UnityEngine.Object.Destroy(color);
            bool ok=session.World.Orders==1&&session.Me.RailSeat==0&&body.enabled&&session.Me.Pos.z< -3.9f;
            Debug.Log("QA film complete="+ok);
            End(false);Application.Quit(ok?0:18);
        }
        IEnumerator DropTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.65f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37483");
            if(host){
                session.World.Time=18;
            }
            yield return Until(()=>session.Me!=null&&session.World.Workers.Count==2,"drop connect");
            yield return new WaitForSecondsRealtime(.48f);
            if(host){
                session.World.Workers[1].Pack.SetCrops(4,2,0);
                StandAt(new Vector3(-4.04f,0,15.68f),34,-4);
                art.HideHands=true;
                yield return Until(()=>session.World.Workers[1].RailSeat>0,"remote boarding");
                yield return Snap("66-hook",.38f);
                yield return Until(()=>session.World.Workers[1].FallTime>0,"remote release");
                yield return Until(()=>session.World.Workers[1].FallTime>6,"remote rooms");
                bool isolated=TrainControls.backrooms==null&&session.Me.RailSeat==0&&cam.transform.position.y>1;
                Debug.Log("QA drop local room isolated="+isolated);
                if(!isolated){Application.Quit(16);yield break;}
                yield return Until(()=>session.World.Workers[1].RailSeat==0,"remote recovery");
                yield return new WaitForSecondsRealtime(1.7f);
            }else{
                StandAt(new Vector3(-1.9f,.14f,16.41f),0,-6);
                yield return new WaitForSecondsRealtime(.33f);
                yield return Tap(Key.F);
                yield return Until(()=>session.Me.RailSeat>0,"train boarding");
                yield return Snap("67-boarded",.72f);
                yield return Tap(Key.E);
                yield return Until(()=>session.World.Dispatch>0&&level.TrainPosition.x>12,"departure");
                yield return Snap("68-ride",.095f);
                Debug.Log("QA drop carriage error="+Vector3.Distance(session.Me.Pos,TrainRiders.Footboard(level.TrainPosition.x,session.Me.RailSeat)));
                yield return Until(()=>session.Me.FallTime>.83f,"release");
                yield return Snap("69-slip",.07f);
                yield return Until(()=>session.Me.FallTime>2.09f,"tumble");
                yield return Snap("70-fall",.11f);
                yield return Until(()=>session.Me.FallTime>6.94f,"wake");
                yield return Snap("71-floor",.1f);
                Debug.Log("QA drop floor="+(cam.transform.position-Backrooms.Origin));
                yield return Until(()=>session.Me.FallTime>10,"rooms");
                yield return Snap("72-rooms",.21f);
                yield return Until(()=>session.Me.RailSeat==0,"recovery");
                yield return Snap("73-return",.67f);
            }
            var p=host?session.World.Workers[1]:session.Me;
            bool success=session.World.Orders==1&&session.World.Dispatch>0&&p.Hp==100&&p.RailSeat==0&&p.FallTime==0
                &&Vector3.Distance(p.Pos,new Vector3(0,0,-4))<.24f&&body.enabled&&cam.transform.position.y>1;
            Debug.Log($"QA drop recovered={success} pos={p.Pos} trip={session.World.Dispatch} hp={p.Hp}");
            if(!host)yield return new WaitForSecondsRealtime(1.84f);
            End(false);Application.Quit(success?0:17);
        }
    }
}
#endif
