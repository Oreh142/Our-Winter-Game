#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using VContainer;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewGrip()
        {
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"-reviewGrip");
            if(index<0||index+1>=args.Length)return;
            var game=FindAnyObjectByType<FarmGame>();
            var scenario=game.client.CheckGrip(args[index+1],Array.IndexOf(args,"-recordWeather")>=0);
            game.StartCoroutine(game.RunReview("GRIP",scenario));
        }
    }

    public sealed partial class FarmClient
    {
        internal IEnumerator CheckGrip(string path,bool record)
        {
            Directory.CreateDirectory(path);
            void Check(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException("Grip: "+why);
            }
            void Shot(string name)=>visual.SavePhoto(Path.Combine(path,name+".png"));
            var address="127.0.0.1:"+UnityEngine.Random.Range(40510,47900);
            Mode=Mode.Socket;
            using var scope=Session.Build(Mode,Identity);
            var host=scope.Resolve<Session>();
            host.Start(true,address,CreateFarm(941));
            host.Tick(17);
            host.Me.Pos=Farm.Spawn+new Vector3(1.15f,0,-1.38f);
            host.Me.Yaw=180;
            host.World.Day=6;
            host.World.Time=249;
            root=Session.Build(Mode,Identity);
            session=root.Resolve<Session>();
            session.Start(false,address,profile:Guid.NewGuid().ToString("N"));
            ui.Wait();
            while(loaded==null||session.Me.OnBus||session.World.BusRuns.Count!=0)
            {
                host.Tick(.12f);
                yield return null;
            }
            art.HideHands=true;
            var avatar=scenery.Find("Field Work/Foreman");
            Check(avatar,"guest sees host");
            var socket=avatar.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Grip.R");
            var held=socket.GetComponentInChildren<MeshFilter>(true);
            void Observe(float angle)
            {
                var focus=avatar.position+new Vector3(-.17f,.99f,-.1f);
                var eye=focus+Quaternion.Euler(0,angle,0)*new Vector3(0,.586f,-2.19f);
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
                cam.fieldOfView=52;
            }
            Worker Other()=>WorldQuery.Player(session.World,host.LocalId);
            var order=new[]{ItemId.Sickle,ItemId.WateringCan,ItemId.RyeSeed,ItemId.Rye,ItemId.Wood,ItemId.Spark};
            int checkedItems=0;
            foreach(var id in order.Concat(Items.All.Select(item=>item.Id).Except(order)))
            {
                // The catalog is bigger than a single pack. Supply each missing item
                // only for the duration of its replicated grip and contact check.
                bool temporary=host.Me.Pack[id]==0;
                if(temporary)Check(host.Me.Pack.TryAdd(id),"add "+id);
                host.Me.HoldItem(id);
                do
                {
                    host.Tick(.09f);
                    yield return null;
                }while(Other().Pack.Held.Id!=id);
                Check(held.gameObject.activeInHierarchy&&held.sharedMesh,"mesh "+id);
                Vector3 point=id==ItemId.WateringCan?new Vector3(-.151f,-.005f,.167f):Vector3.zero;
                Check((held.transform.TransformPoint(point)-socket.position).sqrMagnitude<.000001f,"socket "+id);
                Check(held.sharedMesh.bounds.SqrDistance(point)<.003f,"contact "+id);
                Observe(0);Shot(id.ToString());
                Observe(69);Shot(id+"-side");
                if(record&&checkedItems<order.Length)
                {
                    Time.captureDeltaTime=1f/60;
                    for(int i=0;i<72;i++)
                    {
                        host.Tick(1f/60);
                        yield return null;
                        int frame=checkedItems*72+i;
                        Observe(19*Mathf.Cos(frame*Mathf.PI/144f)-3);
                        Shot("hold"+frame.ToString("D3"));
                    }
                    Time.captureDeltaTime=0;
                }
                if(temporary)Check(host.Me.Pack.TryRemove(id),"put away "+id);
                checkedItems++;
            }
            host.Me.HoldItem(ItemId.Sickle);
            for(int i=0;i<12;i++)
            {
                host.Me.Pos+=Vector3.right*.083f;
                if(i==5)host.Me.AttackCd=.48f;
                host.Tick(.06f);
                yield return null;
                Check(held.transform.position==socket.position,"moving grip");
                if(i==8){Observe(15);Shot("swing");}
            }
            host.Me.Pack.TryRemove(ItemId.Sickle);
            while(!Other().Pack.Held.Empty){host.Tick(.09f);yield return null;}
            Check(!held.gameObject.activeInHierarchy,"empty hand");
            Observe(0);Shot("empty");
            Debug.Log("TCP guest verified "+checkedItems+" carried items, movement, swing and empty slot");

            // Simulate a long session, then receive discrete time samples near
            // the end of winter day six while rendering at 60 Hz.
            host.World.Time=404;
            host.Tick(.1f);yield return null;
            for(int i=0;i<12000;i++)visual.Seasons(session.World,session.Me,.12f);
            Vector4 Wind()=>Shader.GetGlobalVector("_SeasonWind");
            var paused=Wind();
            visual.Seasons(session.World,session.Me,0);
            Check(Wind()==paused,"pause");
            Time.captureDeltaTime=1f/60;
            yield return null;
            float prev=Wind().z,min=1,max=0;
            for(int frame=0;frame<180;frame++)
            {
                if(frame%6==0)host.Tick(.1f);
                yield return null;
                float y=Wind().z;
                float delta=y-prev;
                Check(delta>.02f&&delta<.032f,"fall step "+delta+" at frame "+frame);
                min=Mathf.Min(min,delta);max=Mathf.Max(max,delta);prev=y;
                cam.transform.SetPositionAndRotation(Farm.Spawn+new Vector3(1,1.65f,-6),Quaternion.Euler(-9,28,0));
                cam.fieldOfView=64;
                if(record||frame==60)Shot("snow"+frame.ToString("D3"));
            }
            Time.captureDeltaTime=0;
            Debug.Log($"Winter day {session.World.Day} time {session.World.Time} min/max fall per frame {min:F6}/{max:F6}");
            End(false);
        }
    }
}
#endif
