using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    // Lifetime is local to the farm scene. Models, ghosts and repeated crop
    // sections share meshes, while only the host owns the harvest and economy.
    public sealed partial class WorksView : IDisposable
    {
        const int Pine=0x29756b, Pond=0x53bdad, Ink=0x243238, Iron=0x59767a, Paint=0xd8532b;
        const int Ice=0x7df6e2, Sun=0xffc459, Wheat=0xf7dc9b, Warm=0xffdc82, Cream=0xfff1c6;
        const int Clay=0xa24b2d, Oak=0x905438, Larch=0xc78750, Bark=0x543a32, Brass=0xc68435;
        sealed class Model
        {
            internal Transform root,rotor,door,lit,water,rope,net,hook,indicator,rack,feeder,spool;
            internal Collider hit;
            internal int frame;
            internal BuildingKind kind;
        }
        readonly SkyMotorParts kit;
        readonly FarmLevel level;
        readonly Dictionary<string,Mesh> shapes=new();
        readonly Dictionary<int,Model> models=new();
        readonly List<int> gone=new();
        readonly List<Collider> fixedHits=new();
        readonly Transform root;
        CountryMesh m=>kit.Draw;
        int frame;
        float time,delta;
        public WorksView(FarmLevel level,Transform stage)
        {
            this.level=level;
            kit=new SkyMotorParts(stage,"Island Works");
            root=kit.Root;
            SetUpPier();
            SetUpFreight();
            SetUpTransport();
            SetUpNursery();
            SetUpPlan();
            SetUpGarage();
            var receiving=Node(root,"Windmill receiving bin",IslandPlan.HomeMill+At(0,0,-2.21f));
            Art("Feed hopper",receiving,default,MakeHopper);
            var hit=Box(receiving,At(0,.66f,0),At(2.16f,1.32f,1.12f));
            level.Register<MillState>(hit,0);fixedHits.Add(hit);
        }
        static Transform Node(Transform parent,string name,V offset=default)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);t.localPosition=offset;
            return t;
        }
        static BoxCollider Box(Transform t,V center,V size,bool trigger=false)
        {
            var hit=t.gameObject.AddComponent<BoxCollider>();
            hit.center=center;hit.size=size;hit.isTrigger=trigger;
            return hit;
        }
        Mesh Shape(string name,Action draw)
        {
            if(shapes.TryGetValue(name,out var mesh))return mesh;
            draw();mesh=m.Bake(name);
            shapes.Add(name,mesh);
            return mesh;
        }
        Transform Art(string name,Transform parent,V p,Action draw)=>
            kit.Part(name,parent,p,Shape(name,draw));
        static void Show(Transform item,bool visible)
        {
            if(item&&item.gameObject.activeSelf!=visible)item.gameObject.SetActive(visible);
        }
        static void Connect(Transform t,V from,V to,float radius=1)
        {
            var d=to-from;
            t.position=from;
            if(d.sqrMagnitude>.00001f)t.rotation=Quaternion.FromToRotation(V.up,d);
            t.localScale=At(radius,d.magnitude,radius);
        }
        void Beam(V a,V b,float r,int color)=>m.Beam(a,b,r,color,Timber);
        void Bar(V from,V to,float r,int color,int sides=8,float glow=0)=>kit.Round(from,to,r,r,color,sides,glow);
        void Post(V at,float height,float r,int color)=>m.Box(at+V.up*(height*.5f),At(r,height,r),color,Timber);
        void Crate(V q,float size=1)
        {
            V S(float x,float y,float z)=>At(x,y,z)*size;
            m.Box(q+S(0,.38f,0),S(.94f,.76f,.9f),Larch,Timber);
            for(int side=-1;side<2;side+=2)
            {
                m.Box(q+S(0,.39f,.46f*side),S(.84f,.63f,.02f),Oak,Timber);
                Beam(q+S(-.38f*side,.11f,.48f*side),q+S(.38f*side,.69f,.48f*side),.092f*size,Wheat);
                m.Box(q+S(.34f*side,.39f,0),S(.075f,.82f,.955f),Ink,Zinc);
            }
        }
        void MakeHopper()
        {
            for(int i=-1;i<=1;i+=2)
            {
                Post(At(i*.86f,0,.34f),1.37f,.12f,Bark);
                Post(At(i*.86f,0,-.34f),1.37f,.12f,Bark);
            }
            m.Box(At(0,.6f,0),At(1.52f,.9f,.78f),Pine,Timber);
            m.Box(At(0,.97f,0),At(2.01f,.32f,1.05f),Oak,Timber);
            m.Box(At(0,1.12f,0),At(2.14f,.1f,1.14f),Brass,Zinc);
            m.Box(At(0,1.18f,0),At(1.88f,.025f,.84f),Ink);
            for(int i=-6;i<=6;i++)m.Box(At(.14f*i,1.2f,0),At(.045f,.054f,.89f),Iron,Zinc);
            m.Box(At(0,.65f,-.414f),At(1.3f,.3f,.06f),Paint);
            for(int i=-2;i<3;i++)Beam(At(i*.25f-.09f,.77f,-.46f),At(i*.25f+.04f,.53f,-.46f),.086f,Wheat);
        }
        void Release(Model model)
        {
            if(model.hit)level.Unregister(model.hit);
            if(model.root){Show(model.root,false);Object.Destroy(model.root.gameObject);}
        }
        internal void Tick(WorldState world,Worker local,float clock)
        {
            SkyMotorParts.SyncLight();frame++;delta=Clamp(clock-time,0,.125f);time=clock;
            foreach(var b in world.Works.Buildings)
            {
                if(!models.TryGetValue(b.Id,out var visual)||visual.kind!=b.Kind)
                {
                    if(visual!=null)Release(visual);
                    visual=models[b.Id]=MakeBuilding(b);
                }
                visual.frame=frame;
                visual.root.SetPositionAndRotation(b.Pos,b.Rotation);
                AnimateBuilding(visual,b,world);
            }
            gone.Clear();
            foreach(var pair in models)if(pair.Value.frame!=frame)gone.Add(pair.Key);
            foreach(int id in gone){Release(models[id]);models.Remove(id);}
            DrawFreight(world);
            DrawRows(world,local);
            DrawTrails(world);
            DrawMeadow(world);
            DrawTransport(world,local);
            DrawNursery(world,local);
        }
        public void Dispose()
        {
            foreach(var pair in models)if(pair.Value.hit)level.Unregister(pair.Value.hit);
            foreach(var c in fixedHits)if(c)level.Unregister(c);
            foreach(var mesh in shapes.Values)if(mesh)Object.Destroy(mesh);
            if(level!=null)
            {
                ReleaseFreight();
                ReleasePlan();
                ReleaseMeadow();
                ReleaseTrails();
            }
            kit.Dispose();
        }
    }
}
