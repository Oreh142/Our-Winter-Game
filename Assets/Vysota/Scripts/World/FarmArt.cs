using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Vysota
{
    using static Dye;

    // A lot can change between snapshots. Reconcile by network ID, never by list index
    // or the managed object reference. The visual hierarchy does not own simulation data.
    public sealed partial class FarmArt : IDisposable
    {
        sealed class Puppet
        {
            public Transform root, body, head, left, right, armL, armR, warning, strip, cap;
            public Transform rotorL, rotorR, sensor, focus, bolt, loot;
            public bool boarding;
            public Transform waterLevel,spray,protest;
            public float angular, wait, impulse, adjust, born;
            public BeastKind kind;
            public SpiderRig walker;
            public VacuumRig vacuum;
            public StormRig storm;
            public CrewHead headgear;
            public WorkerRig worker;
            public float previousSlide,slidePose;
            public RailRig rail;
            public int seat;
            public SiteKind resource;
            public Vector3 windStart;
            public MeshFilter skin, sprout;
            public MeshRenderer paint;
            public BoxCollider hit;
            public Vector3 velocity;
            public int seen, variant=-1, status=-1, lastHp, soilCode=-1;
            public float pace, phase, recovery;
            public bool winding;
        }

        readonly Dictionary<int,Puppet> things=new Dictionary<int,Puppet>();
        readonly Dictionary<ulong,Puppet> farmers=new Dictionary<ulong,Puppet>();
        FarmLevel level;
        public WorksView Works { get; private set; }
        readonly Dictionary<int,Mesh> meshes=new Dictionary<int,Mesh>();
        readonly List<int> retired=new List<int>();
        readonly List<ulong> disconnected=new List<ulong>();
        readonly Transform[] giants=new Transform[3];
        Transform stage, wrist;
        GameObject pumpModel, workerModel;
        HandRig hand;
        Material fabric, skin, mist, hitFlash, contact, patina;
        int frame;
        float stride, walking, clock;

        public void Build(Transform parent, Camera camera,FarmLevel level)
        {
            this.level=level;
            var shader=GameConfig.Active.Shaders.FarmWeave;
            if(shader==null) throw new InvalidOperationException("GameConfig.Shaders.FarmWeave is not assigned");
            fabric=new Material(shader) {name="Painted Canvas"};
            patina=new Material(fabric) {name="Aged Metal"};
            patina.SetFloat("_Patina",1);
            skin=new Material(fabric) {name="Mitten",renderQueue=2480};
            skin.SetFloat("_Hands",1);
            hitFlash=new Material(fabric) {name="Recoil"};
            hitFlash.SetFloat("_Flash",.81f);
            mist=new Material(fabric) {name="Wanderers",renderQueue=3000};
            mist.SetFloat("_Sail",1);
            mist.SetFloat("_Opacity",.78f);
            mist.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mist.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            contact=new Material(mist) {name="Penumbra",renderQueue=2460};
            contact.SetFloat("_Sail",0);
            contact.SetFloat("_Opacity",.37f);
            stage=Node("Field Work",parent);
            pumpModel=Resources.Load<GameObject>("Field/Sprinkler");
            workerModel=Resources.Load<GameObject>("Field/Worker");
            railCamera=camera;
            wrist=Node("Mitten",camera.transform);
            hand=new HandRig(this,wrist);
            var air=Shape(250,"Seed Coat",AirShepherd);
            for(int i=0;i<giants.Length;i++)
            {
                var giant=giants[i]=Part("Wanderer",stage,air,default,mist);
                giant.localScale=Vector3.one*(i==0?6.7f:i==1?3.91f:4.8f);
                giant.localRotation=Quaternion.Euler(-4,i==0?208:i==1?228:39,8-i*7);
            }
            Works=new WorksView(level,stage);
            SetupPreview();
            SetupSwipe();
            PrepareEffects();
            UpdateSky();
        }

        public void Tick(WorldState w, ulong local, float walking01, float swing01)
        {
            if(!stage || w==null) return;
            frame++;
            clock+=Mathf.Min(Time.deltaTime,.12f);
            effects.Clock=clock;
            UpdateSky();
            var worker=WorldQuery.Player(w,local);
            AnimateHand(walking01,swing01,worker);
            DrawBus(w,worker);
            DrawCapybaras(w,worker);
            Works.Tick(w,worker,clock);
            ShowRaiders(w);
            LinkBeds(w);
            foreach(var s in w.Sites)
            {
                if(s.Kind==SiteKind.Tree) continue;
                if(!things.TryGetValue(s.Id,out var v))
                {
                    v=MakeSite(s);
                    things.Add(s.Id,v);
                    if(frame>1) Assemble(s);
                }
                v.seen=frame;
                Tend(v,s);
            }
            foreach(var b in w.Beasts)
            {
                if(!things.TryGetValue(b.Id,out var v))
                {
                    v=MakeBeast(b);
                    things.Add(b.Id,v);
                }
                v.seen=frame;
                if(v.walker!=null)
                {
                    v.walker.bossCount=w.Bosses;
                    if(w.Incursion>0) v.walker.sawBreach=true;
                }
                AnimateBeast(v,b);
                if(v.walker!=null) DrawStorm(v,b);
            }
            foreach(var p in w.Workers)
            {
                if(p.Id==local && p.Seat==0 && !CrewEmotes.Playing(p)) continue;
                if(!farmers.TryGetValue(p.Id,out var v) || (v.seat+1)/2!=(p.Seat+1)/2 || (v.rail!=null)!=OnRail(p))
                {
                    if(v!=null)
                    {
                        v.root.gameObject.SetActive(false);
                        Object.Destroy(v.root.gameObject);
                    }
                    v=MakeWorker(p,w);
                    farmers[p.Id]=v;
                }
                v.seen=frame;
                AnimateWorker(v,p,w);
            }

            retired.Clear();
            foreach(var kv in things) if(kv.Value.seen!=frame) retired.Add(kv.Key);
            foreach(var id in retired)
            {
                var v=things[id];
                level.Unregister(v.hit);
                if(v.storm!=null) v.storm.root.gameObject.SetActive(false);
                // Killing the last machine also clears Incursion in this snapshot.
                if(v.walker!=null) RetireLeviathan(v,v.boarding||w.Incursion<=0 && v.walker.sawBreach && w.Bosses==v.walker.bossCount);
                else
                {
                    if(!v.boarding)
                    {
                        if(v.warning) Breakdown(v);
                        else Collect(v);
                    }
                    Object.Destroy(v.root.gameObject);
                }
                things.Remove(id);
            }
            disconnected.Clear();
            foreach(var kv in farmers) if(kv.Value.seen!=frame) disconnected.Add(kv.Key);
            foreach(var id in disconnected)
            {
                farmers[id].root.gameObject.SetActive(false);
                Object.Destroy(farmers[id].root.gameObject);
                farmers.Remove(id);
            }
            TickWrecks();
            effects.Tick();
        }

        public void Dispose()
        {
            if(lastRun!=0)level.Sound?.BusEngine(100,0);
            ClearRaiders();
            capyCrew=null;
            Works?.Dispose();
            Works=null;
            if(stage) Object.Destroy(stage.gameObject);
            if(wrist) Object.Destroy(wrist.gameObject);
            if(railView!=null && railView.root) Object.Destroy(railView.root.gameObject);
            railView=null;
            railCamera=null;
            foreach(var shape in meshes.Values) Object.Destroy(shape);
            wrecks.Clear();
            meshes.Clear(); things.Clear(); farmers.Clear();
            Object.Destroy(accepted); Object.Destroy(refused);
            Object.Destroy(streak); Object.Destroy(contact); Object.Destroy(patina); Object.Destroy(fabric); Object.Destroy(skin); Object.Destroy(mist); Object.Destroy(hitFlash);
            frame=0;
            occupiedBeds.Clear();connections.Clear();bedSiteCount=bedSequence=-1;
        }

        Mesh Shape(int key,string name,Action<Weave> build)
        {
            if(meshes.TryGetValue(key,out var existing)) return existing;
            var builder=new Weave();
            build(builder);
            var mesh=builder.Finish(name);
            meshes.Add(key,mesh);
            return mesh;
        }

        static Transform Node(string name,Transform parent,Vector3 where=default)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=where;
            return t;
        }

        Transform Part(string name,Transform parent,Mesh mesh,Vector3 p=default,Material material=null)
        {
            var t=Node(name,parent,p);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var render=t.gameObject.AddComponent<MeshRenderer>();
            render.sharedMaterial=material?material:fabric;
            render.shadowCastingMode=ShadowCastingMode.Off;
            render.lightProbeUsage=LightProbeUsage.Off;
            render.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return t;
        }

        void Footprint(Transform owner,float radius)
        {
            var mesh=Shape(242,"Shadow",Disc);
            var item=Part("Shadow",owner,mesh,V(.07f,.016f,-.08f),contact);
            item.localScale=V(radius,1,radius*.81f);
        }

        static void Disc(Weave m)
        {
            for(int i=0;i<12;i++)
                m.Face(Vector3.zero,Turn((i+1)*Mathf.PI/6),Turn(i*Mathf.PI/6),Ink);
        }

        Puppet Entity(string name,int id,Vector3 p,Vector3 size,float bottom=0)
        {
            var v=new Puppet { root=Node(name,stage,p), phase=id*.913f };
            var box=v.hit=v.root.gameObject.AddComponent<BoxCollider>();
            box.isTrigger=true;
            box.center=Up(bottom+size.y*.5f);
            box.size=size;
            level.Register<FarmArt>(box,id,type:typeof(Site));
            return v;
        }

        void UpdateSky()
        {
            for(int i=0;i<giants.Length;i++)
            {
                Vector3 pos=ObserverPosition(i,clock);
                var giant=giants[i];
                giant.localPosition=pos;
                giant.localRotation=Quaternion.Euler(-4,Mathf.Atan2(-pos.x,-pos.z)*Mathf.Rad2Deg,8-i*7);
            }
        }

        public static Vector3 ObserverPosition(int index,float seconds)
        {
            float t=seconds*.103f;
            float angle=index switch{0=>29f,1=>55f,_=>219f};
            float radius=IslandPlots.Radius+(index==0?24:index==1?36:21);
            var facing=Quaternion.Euler(0,angle,0);
            float drift=index==0?Mathf.Sin(t)*3:Mathf.Cos(t)*(index==1?3:2);
            float height=index switch
            {
                0=>15.7f+Mathf.Sin(t*2.1f)*1.1f,
                1=>19+Mathf.Cos(t*2)*1.2f,
                _=>13+Mathf.Sin(t*1.87f)
            };
            return facing*new Vector3(drift,height,radius);
        }
    }
}
