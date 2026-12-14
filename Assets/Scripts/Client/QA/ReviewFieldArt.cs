#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator HandTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            session.World.Time=68;
            StandAt(Vector3.back*3.9f,0,34);
            session.Me.Pack.SetStock(ItemId.Sprinkler,1);
            Select(Tool.Sprinkler);
            yield return Snap("137-wrench",.7f);
            var model=GameObject.Find("Hands(Clone)").transform;
            var tools=model.Find("HandRig/Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
            var fingertip=model.Find("HandRig/Root/Sleeve/Wrist/Palm/Index.Base/Index.1/Index.2/Index.3");
            var grip=fingertip.localRotation;
            bool Showing(string item)=>tools.Find(item).gameObject.activeInHierarchy;
            bool ok=Showing("Wrench") && model.Find("Glove").GetComponent<SkinnedMeshRenderer>().bones.Length>=22;
            Select(Tool.Sickle);
            yield return Snap("138-harvest",.5f);
            ok &= Showing("Sickle") && !Showing("Wrench");
            // Use the interact key for the centre plot and the ordinary command
            // handler for its neighbours, without re-aiming during the short poses.
            foreach(var crop in new[]{Tool.Rye,Tool.Beet,Tool.Moon})
            {
                Select(crop);
                int count=session.Me.Pack[PackInventory.Seed((int)crop)];
                yield return new WaitForSecondsRealtime(.26f);
                if(crop==Tool.Rye)yield return Tap(Key.E);
                else Perform(new FarmCommand{Tool=crop,Point=new Vector3(crop==Tool.Beet?-1.5f:1.5f,0,-1.5f)});
                yield return Until(()=>Showing(crop.ToString()),"seed packet");
                ok &= session.Me.Pack[PackInventory.Seed((int)crop)]==count-1 && Quaternion.Angle(grip,fingertip.localRotation)>20;
                if(crop==Tool.Rye)yield return Snap("139-seeds",.13f);
                yield return new WaitForSecondsRealtime(.57f);
                ok &= Showing(crop.ToString())&&!Showing("Sickle");
            }
            Select(Tool.WateringCan);
            int water=session.Me.Water;
            yield return Tap(Key.E);
            yield return Until(()=>Showing("Can"),"watering can");
            yield return Snap("140-can",.28f);
            ok &= session.Me.Water<water;
            yield return new WaitForSecondsRealtime(.85f);
            ok &= Showing("Can");
            Select(Tool.Sickle);
            yield return Until(()=>Showing("Sickle"),"switch after pour");
            art.HideHands=true;
            yield return null;
            ok &= !model.gameObject.activeInHierarchy;
            art.HideHands=false;
            yield return Until(()=>Showing("Sickle"),"show hand");
            Debug.Log($"QA grip success={ok}");
            End(false); Application.Quit(ok?0:84);
        }

        // Raw RGB24 frames, bottom row first. The clock advances at a fixed 30 Hz.
        IEnumerator HandFilm()
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            var w=session.World;
            w.Day=8; w.Time=68; session.Me.Pack.SetStock(ItemId.Sprinkler,1);
            var field=Vector3.back*3.9f;
            StandAt(field,0,34);
            yield return new WaitForSecondsRealtime(.5f);
            Time.captureDeltaTime=1f/30;
            RenderForTest();
            var rgb=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            int count=0;
            using(var stream=System.IO.File.Create(System.IO.Path.Combine(output,"hand.rgb")))
            {
                var tree=w.Sites.Find(s=>s.Kind==SiteKind.Tree && s.Pos==Forestry.MeadowBirch);
                var planting=new Vector3(-7.13f,0,7.38f);
                for(int i=0;i<330;i++)
                {
                    if(i==4)InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
                    if(i==6)InputSystem.QueueStateEvent(reviewMouse,new MouseState());
                    if(i==25 || i==54 || i==89 || i==136 || i==170 || i==293)Hold(Key.E);
                    // Compress only the growth wait. The hand uses the normal game clock.
                    if(i==80)
                    {
                        var plot=w.Sites.Find(s=>s.Kind==SiteKind.Plot && s.Pos==Vector3.back*1.5f);
                        if(plot!=null && plot.Watered)plot.Growth=1;
                    }
                    if(i==19)Select(Tool.Rye);
                    if(i==48||i==161)Select(Tool.WateringCan);
                    if(i==81)Select(Tool.Sickle);
                    if(i==114)Select(Tool.Sprinkler);
                    if(i==219)Select(Tool.Axe);
                    if(i==203)Hold(Key.R);
                    if(i==218)StandAt(tree.Pos-Vector3.right*2.8f,90,12);
                    if(i==238)InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
                    if(i==242)InputSystem.QueueStateEvent(reviewMouse,new MouseState());
                    if(i==264){Select(Tool.Rye);StandAt(planting-Vector3.forward*2.72f,0,31);}
                    if(i==267)Hold(Key.N);
                    if(i==27 || i==56 || i==91 || i==138 || i==172 || i==205 || i==269 || i==295)Hold();
                    yield return null;
                    RenderForTest();
                    var saved=RenderTexture.active;
                    RenderTexture.active=copy;
                    rgb.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);
                    RenderTexture.active=saved;
                    var bytes=rgb.GetRawTextureData();
                    stream.Write(bytes,0,bytes.Length);
                    count++;
                }
            }
            Time.captureDeltaTime=0;
            Object.Destroy(rgb);
            Debug.Log($"QA grip film {count} frames, cuts={w.Sites.Find(s=>s.Kind==SiteKind.Tree && s.Pos==Forestry.MeadowBirch)?.Cuts} water={session.Me.Water}");
            End(false); Application.Quit();
        }

        IEnumerator FieldArtTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Socket,host,false,"127.0.0.1:37496");
            var place=new FarmCommand{Tool=Tool.Sprinkler,Point=Vector3.back*1.5f};
            if(host)
            {
                var world=session.World;
                world.Time=68;world.Day=8;session.Me.Pack.SetStock(ItemId.Sprinkler,1);
                StandAt(Vector3.back*3.9f,0,34);
                session.Do(new FarmCommand{Action=Verb.Skin,Target=0});
                Select(Tool.Sprinkler);
                yield return Snap("134-preview",.7f);
                art.Preview(place,true);
                var guide=GameObject.Find("Разметка");
                var preview=guide.transform.Find("Sprinkler(Clone)").GetComponentInChildren<MeshRenderer>();
                var block=new MaterialPropertyBlock();
                art.Preview(place,false);
                preview.GetPropertyBlock(block);
                bool refused=preview.gameObject.activeInHierarchy && block.HasColor("_Guide") &&
                    block.GetColor("_Guide")!=preview.sharedMaterial.GetColor("_Guide");
                art.HidePreview();
                if(!refused || guide.activeSelf || session.Me.Pack[ItemId.Sprinkler]!=1){
                    Debug.LogError("QA pump preview");Application.Quit(81);yield break;
                }
                session.Do(place);
                var pump=world.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
                if(pump==null){Debug.LogError("QA pump missing");Application.Quit(82);yield break;}
                Select(Tool.WateringCan);
                session.Do(new FarmCommand{Target=pump.Id});
                yield return new WaitForSecondsRealtime(2.4f);
                StandAt(new Vector3(-.84f,0,-1.02f),164,4);
                Debug.Log("QA field ready for guest");
            }
            yield return Until(()=>session.Me!=null && session.World.Workers.Count==2,"field join");
            if(!host)
            {
                session.Do(new FarmCommand{Action=Verb.Skin,Target=0});
                StandAt(new Vector3(.1f,0,-4.24f),-9,15);
            }
            yield return Until(()=>GameObject.Find("Oilskin") && GameObject.Find("Fill"),"field rig");
            var actor=GameObject.Find("Oilskin").GetComponent<SkinnedMeshRenderer>();
            var hood=actor.transform.parent.Find("Hood").GetComponent<Renderer>();
            var level=GameObject.Find("Fill").transform;
            var tank=session.World.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            if(tank==null){Debug.LogError("QA missing replicated pump");Application.Quit(82);yield break;}
            bool ok=actor && actor.bones.Length>=16 && tank.Tank>0 &&
                Mathf.Abs(level.localScale.z-(float)tank.Tank/IrrigationTanks.TankCapacity)<.001f;
            bool Equipped(string prop)
            {
                var held=actor.transform.parent.Find("Worker/Root/Pelvis/Spine/Chest/Clavicle.R/UpperArm.R/Forearm.R/Hand.R/Grip.R/HandTool(Clone)");
                var local=GameObject.Find("Hands(Clone)").transform.Find("HandRig/Root/Sleeve/Wrist/Palm/ToolSocket/Tools/"+prop);
                return held&&held.gameObject.activeInHierarchy&&held.GetComponent<MeshFilter>().sharedMesh==local.GetComponent<MeshFilter>().sharedMesh;
            }
            yield return Until(()=>hood.enabled,"initial hood");
            yield return Until(()=>Equipped(host?"Sickle":"Can"),"tool in late snapshot");
            yield return Snap(host?"135-field-host":"136-field-guest",1.3f);
            // Wait for the peer to see each change before making the next one.
            // Loading and capturing a frame can take longer than a snapshot interval.
            if(host)
            {
                yield return Until(()=>!hood.enabled,"guest ready");
                yield return Until(()=>Equipped("Forester"),"guest axe");
                Select(Tool.Sapling);
                session.Do(new FarmCommand{Action=Verb.Skin,Target=1});
                yield return Until(()=>hood.enabled,"guest acknowledged");
                session.Do(new FarmCommand{Action=Verb.Skin,Target=0});
                yield return new WaitForSecondsRealtime(.8f);
                session.Do(new FarmCommand{Action=Verb.Remove,Target=tank.Id});
            }
            else
            {
                Select(Tool.Axe);
                session.Do(new FarmCommand{Action=Verb.Skin,Target=1});
                yield return Until(()=>!hood.enabled,"hood hidden");
                yield return Until(()=>Equipped("Sapling"),"host sapling");
                session.Do(new FarmCommand{Action=Verb.Skin,Target=0});
                yield return Until(()=>hood.enabled,"hood restored");
            }
            yield return Until(()=>!level,"pump retired");
            ok &= session.World.Workers[0].Pack[ItemId.Sprinkler]==1;
            Debug.Log($"QA field host={host} success={ok}");
            yield return new WaitForSecondsRealtime(host?1.5f:.2f);
            End(false); Application.Quit(ok?0:83);
        }
    }
}
#endif
