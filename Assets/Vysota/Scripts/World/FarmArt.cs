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
            public Transform rotorL, rotorR, sensor, focus, bolt;
            public Transform waterLevel,spray,protest;
            public float angular, wait, impulse, adjust, born;
            public BeastKind kind;
            public SpiderRig walker;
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
            public int seen, variant=-1, status=-1, lastHp;
            public float pace, phase, recovery;
            public bool winding;
        }

        readonly Dictionary<int,Puppet> things=new Dictionary<int,Puppet>();
        readonly Dictionary<ulong,Puppet> farmers=new Dictionary<ulong,Puppet>();
        readonly Dictionary<Collider,int> targets=new Dictionary<Collider,int>();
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

        public void Build(Transform parent, Camera camera)
        {
            var shader=GameConfig.Active.Shaders.FarmWeave;
            if(shader==null) throw new InvalidOperationException("GameConfig.Shaders.FarmWeave is not assigned");
            fabric=new Material(shader) {name="Окрашенный холст"};
            patina=new Material(fabric) {name="Старый металл"};
            patina.SetFloat("_Patina",1);
            skin=new Material(fabric) {name="Рукавица",renderQueue=2480};
            skin.SetFloat("_Hands",1);
            hitFlash=new Material(fabric) {name="Отдача"};
            hitFlash.SetFloat("_Flash",.81f);
            mist=new Material(fabric) {name="Странники",renderQueue=3000};
            mist.SetFloat("_Sail",1);
            mist.SetFloat("_Opacity",.78f);
            mist.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            mist.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            contact=new Material(mist) {name="Полутень",renderQueue=2460};
            contact.SetFloat("_Sail",0);
            contact.SetFloat("_Opacity",.37f);
            stage=Node("Полевые работы",parent);
            pumpModel=Resources.Load<GameObject>("Field/Sprinkler");
            workerModel=Resources.Load<GameObject>("Field/Worker");
            railCamera=camera;
            wrist=Node("Рукавица",camera.transform);
            hand=new HandRig(wrist);
            var air=Shape(250,"Семенная оболочка",AirShepherd);
            for(int i=0;i<giants.Length;i++)
            {
                var giant=giants[i]=Part("Странник",stage,air,default,mist);
                giant.localScale=Vector3.one*(i==0?6.7f:i==1?3.91f:4.8f);
                giant.localRotation=Quaternion.Euler(-4,i==0?208:i==1?228:39,8-i*7);
            }
            SetupPreview();
            SetupSwipe();
            PrepareEffects();
            UpdateSky();
        }

        public int Target(Collider collider) =>
            collider && targets.TryGetValue(collider,out int id)?id:0;

        public void Tick(WorldState w, ulong local, float walking01, float swing01)
        {
            if(!stage || w==null) return;
            frame++;
            clock+=Mathf.Min(Time.deltaTime,.12f);
            effects.Clock=clock;
            UpdateSky();
            var worker=WorldQuery.Player(w,local);
            AnimateHand(walking01,swing01,worker);
            foreach(var s in w.Sites)
            {
                if(s.Kind is SiteKind.Well or SiteKind.Depot or SiteKind.Tree) continue;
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
                if(p.Id==local && p.Seat==0) continue;
                if(!farmers.TryGetValue(p.Id,out var v) || (v.seat+1)/2!=(p.Seat+1)/2 || (v.rail!=null)!=OnRail(p))
                {
                    if(v!=null)
                    {
                        v.root.gameObject.SetActive(false);
                        Object.Destroy(v.root.gameObject);
                    }
                    v=MakeWorker(p);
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
                targets.Remove(v.hit);
                if(v.storm!=null) v.storm.root.gameObject.SetActive(false);
                // Killing the last machine also clears Incursion in this snapshot.
                if(v.walker!=null) RetireLeviathan(v,w.Incursion<=0 && v.walker.sawBreach && w.Bosses==v.walker.bossCount);
                else
                {
                    if(v.warning) Breakdown(v);
                    else Collect(v);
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
            if(stage) Object.Destroy(stage.gameObject);
            if(wrist) Object.Destroy(wrist.gameObject);
            if(railView!=null && railView.root) Object.Destroy(railView.root.gameObject);
            railView=null;
            railCamera=null;
            foreach(var shape in meshes.Values) Object.Destroy(shape);
            wrecks.Clear();
            meshes.Clear(); things.Clear(); farmers.Clear(); targets.Clear();
            Object.Destroy(accepted); Object.Destroy(refused);
            Object.Destroy(streak); Object.Destroy(contact); Object.Destroy(patina); Object.Destroy(fabric); Object.Destroy(skin); Object.Destroy(mist); Object.Destroy(hitFlash);
            frame=0;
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
            var mesh=Shape(242,"Тень",Disc);
            var item=Part("Тень",owner,mesh,V(.07f,.016f,-.08f),contact);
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
            targets.Add(box,id);
            return v;
        }

        Puppet MakeSite(Site s)
        {
            if(s.Kind==SiteKind.Workbench)return MakeTable(s);
            bool plot=s.Kind==SiteKind.Plot;
            bool beacon=s.Kind==SiteKind.Beacon;
            var size=plot?V(1.37f,.29f,1.37f):beacon?V(.81f,2.15f,.81f):V(.92f,.93f,.92f);
            var v=Entity(s.Kind.ToString(),s.Id,s.Pos,size);
            if(!plot)
            {
                v.root.localRotation=Quaternion.Euler(0,s.Id*131,0);
                Footprint(v.root,.656f);
            }
            v.resource=s.Kind;
            v.born=frame>1 ? clock : clock-1;
            if(s.Kind==SiteKind.Sprinkler)
            {
                v.body=Node("Основание",v.root);
                var model=Object.Instantiate(pumpModel,v.body,false).transform;
                v.head=model.Find("Rotor");
                v.spray=v.head.Find("Spray");
                v.waterLevel=model.Find("Fill");
                return v;
            }
            v.body=Part("Основание",v.root,null);
            v.skin=v.body.GetComponent<MeshFilter>();
            if(plot)
            {
                v.head=Part("Всходы",v.root,null,Up(.117f));
                v.sprout=v.head.GetComponent<MeshFilter>();
            }
            if(beacon)
            {
                v.skin.sharedMesh=Shape(66,"Опора",m=>Beacon(m,false));
                v.head=Part("Вертушка",v.root,Shape(67,"Вертушка",m=>Beacon(m,true)));
            }
            return v;
        }

        void Tend(Puppet v,Site site)
        {
            if(site.Kind==SiteKind.Workbench){AnimateTable(v,site);return;}
            if(site.Kind==SiteKind.Plot)
            {
                int status=(int)site.Crop*2+(site.Watered?1:0);
                int variant=(int)site.Crop*2+(site.Growth>=1?1:0);
                if(status!=v.status || variant!=v.variant) UpdateBed(v,site,status,variant);
                float scale=(.22f+site.Growth*.78f)*(1+v.impulse*.145f*S(17*v.impulse));
                v.head.localScale=V(.612f+scale*.388f,scale,.612f+scale*.388f);
                v.head.localRotation=Quaternion.Euler(0,site.Id*83,Mathf.Sin(clock*2.9f+v.phase)*2.8f);
                // Update the picking height in steps so the broadphase stays quiet.
                float height=.33f+Mathf.Floor(site.Growth*5f)*.15f;
                if(Mathf.Abs(v.hit.size.y-height)>.01f)
                {
                    v.hit.size=V(1.37f,height,1.37f);
                    v.hit.center=Up(height*.5f);
                }
            }
            else if(site.Kind==SiteKind.Stump || site.Kind==SiteKind.Scrap)
            {
                int state=(site.Kind==SiteKind.Stump?2:0)+(site.Cooldown>0?1:0);
                if(v.status!=state) UpdateResource(v,state);
            }
            else if(site.Kind==SiteKind.Sprinkler)AnimateTank(v,site);
            else if(site.Kind==SiteKind.Beacon)
            {
                v.head.localRotation=Quaternion.Euler(0,clock*62+v.phase*8,0);
                if(site.Cooldown>v.recovery+.08f && frame>1)
                {
                    effects.Flurry(v.root.position+Up(1.81f),Mote.Spark,5,.9f,1.1f);
                    effects.Ripple(v.root.position,2.4f,Mote.AmberRing,.36f);
                }
                v.recovery=site.Cooldown;
            }
            v.impulse=Mathf.MoveTowards(v.impulse,0,Time.deltaTime*2.2f);
            if(clock-v.born<.63f)
            {
                bool machinery=site.Kind==SiteKind.Beacon || site.Kind==SiteKind.Sprinkler;
                float arrival=Mathf.Clamp01((clock-v.born)/(machinery?.57f:.29f));
                float lift=Mathf.Sin(arrival*Mathf.PI)*.075f;
                float spring=1-Mathf.Pow(1-arrival,3)*Mathf.Cos(8.2f*arrival);
                v.body.localScale=V(1+lift,.06f+.94f*spring,1+lift);
                if(site.Kind==SiteKind.Beacon) v.head.localScale=v.body.localScale;
            }
        }

        void UpdateResource(Puppet v,int state)
        {
            if(v.status!=-1 && (state&1)!=0)
            {
                effects.Flurry(v.root.position+Up(.35f),state>=2?Mote.Chip:Mote.Scrap,8,1.85f,2.9f);
                effects.Flurry(v.root.position+Up(.41f),state>=2?Mote.Leaf:Mote.Spark,5,2.4f,2.2f);
            }
            v.status=state;
            v.skin.sharedMesh=Shape(54+state,"Запасы",m=>Salvage(m,state>=2,(state&1)!=0));
        }

        void UpdateBed(Puppet v,Site s,int status,int variant)
        {
            if(v.status!=-1 && v.status!=status && s.Watered)
            {
                effects.Flurry(s.Pos+Up(.234f),Mote.Drop,10,1.37f,1.68f);
                v.impulse=1;
            }
            if(v.variant!=-1 && v.variant!=variant && s.Growth>=1)
            {
                effects.Flurry(s.Pos+Up(.714f),Mote.Pollen,6,1.1f,1.48f);
                v.impulse=1;
            }
            v.status=status; v.variant=variant;
            v.skin.sharedMesh=Shape(30+status,"Почва",m=>Soil(m,s.Watered,s.Crop));
            v.sprout.sharedMesh=Shape(40+variant,"Посев",m=>CropModel(m,s.Crop,s.Growth>=1));
        }

        void UpdateSky()
        {
            float t=clock*.103f;
            giants[0].localPosition=V(29+Mathf.Sin(t)*3,13.7f+Mathf.Sin(t*2.1f)*1.1f,51);
            giants[1].localPosition=V(48+Mathf.Cos(t)*3,18+Mathf.Cos(t*2)*1.2f,62);
            giants[2].localPosition=V(-37+Mathf.Cos(t)*2,11+Mathf.Sin(t*1.87f),-46);
        }
    }
}
