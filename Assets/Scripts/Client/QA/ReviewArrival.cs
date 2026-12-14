#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator CargoReview(WorldState w,Worker p)
        {
            w.Beasts.Clear();w.Incursion=w.Dispatch=0;
            w.Wave=0;w.Time=18;w.Phase=Phase.Day;
            p.Hp=100;p.HurtCd=0;
            void Place(float x,float z,float yaw,float pitch){
                p.Pos=new Vector3(x,0,z);p.Yaw=yaw;p.Pitch=pitch;Teleport(p);
            }
            art.HideHands=true;
            Place(9.2f,9.3f,-46,-4);
            yield return Snap("36-diesel");
            Place(-11.8f,5,12,0);
            yield return Snap("37-freight");
            Place(23,14,1,-6);
            w.Time=22;
            yield return Snap("38-ghost");
            Place(0,-4,4,-4);
            yield return Snap("39-firstlight");
            w.Orders=3;w.BossOrder=2;w.Dispatch=6.75f;w.Bosses=2;
            art.HideHands=false;
            Place(-12,7,-58,-3);
            yield return Snap("40-incoming",.78f);
            Place(-5,3,-17,-18);
            w.Dispatch=.31f;
            yield return Snap("41-unload",.92f);
            art.HideHands=true;
            yield return Snap("42-leviathan",.87f);
            art.HideHands=false;
            yield return Snap("43-stomp",.83f);
            var leviathan=w.Beasts.Find(b=>b.Kind==BeastKind.Leviathan);
            if(leviathan==null)Debug.LogError("QA missing leviathan");
            else{
                p.Hp=100;p.HurtCd=4;
                var side=leviathan.Pos+new Vector3(9,0,-4.5f);
                Place(side.x,side.z,-63.4f,-14);
                art.HideHands=true;
                yield return Snap("47-spider",.24f);
                // Isolate the silhouette against the cloud bank for comparison.
                w.Beasts.RemoveAll(b=>b!=leviathan);
                w.Time=264;w.Wave=1;
                leviathan.Intent=Intent.Hunt;leviathan.Timer=8;
                leviathan.Pos=leviathan.Aim=new Vector3(0,0,-23);
                leviathan.Yaw=8;
                Place(0,-12,180,-16);
                yield return Snap("48-crown",.94f);
                Place(-.35f,-15.62f,177.3f,-19);
                yield return Snap("51-dusk",.38f);
                w.Time=408;w.Wave=2;
                Place(0,-15.3f,180,-19);
                yield return Snap("49-hollow",.65f);
                w.Time=17;w.Wave=0;
                Place(6.6f,-14.7f,-141.5f,-14);
                yield return Snap("50-blades",.45f);
                // Use an actual foot collider from the newly planted rig.
                Physics.SyncTransforms();
                bool touched=false;
                foreach(var box in UnityEngine.Object.FindObjectsByType<BoxCollider>()){
                    if(art.Target(box)!=leviathan.Id||box.name!="Опорная лопасть")continue;
                    var foot=box.transform.TransformPoint(new Vector3(0,0,.88f));
                    var outside=Vector3.ProjectOnPlane(foot-leviathan.Pos,Vector3.up).normalized;
                    var origin=foot+outside*2+Vector3.up*.65f;
                    if(!Physics.Raycast(origin,foot-origin,out var hit,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)||hit.collider!=box)continue;
                    Place(origin.x,origin.z,Mathf.Atan2(-outside.x,-outside.z)*Mathf.Rad2Deg,0);
                    var view=p.Pos+Vector3.up*1.64f;
                    if(!Physics.Raycast(view,foot-view,out hit,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide)||hit.collider!=box)continue;
                    if((p.Pos-leviathan.Pos).magnitude<6)continue;
                    int health=leviathan.Hp;
                    session.Do(new FarmCommand{Action=Verb.Attack,Target=art.Target(box),Point=hit.point});
                    touched=leviathan.Hp<health;
                    if(touched)break;
                }
                Debug.Log("QA blade contact = "+touched);
                if(!touched)Debug.LogError("QA missing foot collider");
                art.HideHands=false;
            }
            Debug.Log("QA incursion active "+w.Incursion+" count="+w.Beasts.Count);
        }
        IEnumerator RailTest(bool host)
        {
            yield return new WaitForSecondsRealtime(.7f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37481");
            if(host&&session!=null){
                var w=session.World;var p=session.Me;
                w.Time=19;w.Orders=3;w.BossOrder=2;w.Dispatch=15.55f;
                session.Me.Pack.SetStock(ItemId.Whale,1);
                session.Do(new FarmCommand{Action=Verb.Tame,Target=2});
                p.Pos=new Vector3(-11,0,-7);p.Yaw=33;p.Pitch=-40;Teleport(p);
                Debug.Log("QA host approaching");
            }
            float stop=Time.realtimeSinceStartup+23;
            while(session!=null&&Time.realtimeSinceStartup<stop&&(session.Me==null||session.World.Workers.Count!=2))yield return null;
            if(session?.Me==null||session.World.Workers.Count!=2){Debug.LogError("QA rail connection timeout");Application.Quit(10);yield break;}
            if(!host){
                var p=session.Me;
                p.Pos=new Vector3(0,0,0);p.Yaw=-43;p.Pitch=0;Teleport(p);
                if(session.World.Tamed!=2||session.World.Dispatch<=0){Debug.LogError("QA incomplete snapshot");Application.Quit(11);yield break;}
                session.Do(new FarmCommand{Action=Verb.Mount,Target=2});
            }
            bool sawRide=false,warning=false,arrival=false,first=true,recorded=false;
            float last=0,peak=0,begin=0;
            int frames=0,backwards=0,frozen=0;
            stop=Time.realtimeSinceStartup+50;
            while(session!=null&&session.Me!=null&&Time.realtimeSinceStartup<stop)
            {
                var w=session.World;var p=session.Me;
                if(w.Workers.Exists(x=>SkyFishing.Riding(x)&&x.Pos.y>=11.98f))sawRide=true;
                warning|=TrainIncursions.Incoming(w);
                if(w.Incursion>0&&w.Beasts.Exists(b=>b.Kind==BeastKind.Leviathan))arrival=true;
                var x=level.TrainPosition.x;
                if(first){begin=x;first=false;}
                else if(w.Dispatch>.25f){
                    float dt=Mathf.Min(Time.deltaTime,.12f);
                    if(x<last-.0005f)backwards++;
                    if(x==last&&dt>.002f)frozen++;
                    peak=Mathf.Max(peak,(x-last)/Mathf.Max(.001f,dt));frames++;
                }
                last=x;
                if(!host&&SkyFishing.Riding(p)){p.Yaw=-49;p.Pitch=15;p.Pos.y=Mathf.MoveTowards(p.Pos.y,12,Time.deltaTime*8);}
                if(!recorded&&sawRide&&w.Dispatch<8&&w.Dispatch>2){
                    recorded=true;
                    yield return Snap(host?"44-remote":"45-trainclient",.05f);
                    // The screenshot coroutine consumes frames. Exclude the gap from the velocity measurement.
                    last=level.TrainPosition.x;
                }
                if(arrival&&Mathf.Abs(level.TrainPosition.x-RailTrajectory.Platform)<.001f)break;
                yield return null;
            }
            bool ok=frames>20&&peak<=38&&backwards==0&&frozen==0&&begin< -10&&sawRide&&warning&&arrival&&Mathf.Abs(last-RailTrajectory.Platform)<.001f;
            Debug.Log($"QA rail {(host?"host":"client")} ok={ok} frames={frames} peak={peak:F3}m/s backwards={backwards} frozen={frozen} start={begin:F2} end={last:F2} ride={sawRide} warning={warning} arrival={arrival}");
            yield return new WaitForSecondsRealtime(host?1.38f:.42f);
            End(false);Application.Quit(ok?0:12);
        }
    }
}
#endif
