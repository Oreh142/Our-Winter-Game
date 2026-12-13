using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;
using Object = UnityEngine.Object;

namespace Vysota
{
    /// <summary>Sky farm. Local coordinates are metres. Build with an unscaled parent at the origin.</summary>
    public sealed partial class FarmLevel : IDisposable
    {
        const int Bark=0x634332, Pine=0x384b43, Coal=0x2b2c2c, White=0xead6aa,
            Red=0xc04d32, Gold=0xe49c37, Teal=0x377975, Lamp=0xffcb65, Tin=0x71807a;
        readonly List<Object> assets=new List<Object>();
        System.Random random;
        CountryMesh m;
        Transform root, train, wheel;
        public readonly RailMotion Rail=new();
        float decorClock=-1;
        public Vector3 TrainPosition=>train.localPosition;
        Collider depot;
        Material material;
        Color32[] turf;
        const int Resolution=512;

        T Keep<T>(T obj) where T:Object { assets.Add(obj); return obj; }
        float F(float low,float high) => low+(float)random.NextDouble()*(high-low);
        int Pick(int a,int b) => random.Next(2)==0?a:b;
        Transform Group(string label)
        {
            Transform tr=new GameObject(label).transform;
            tr.SetParent(root,false);
            MeshFilter filter=tr.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh=Keep(m.Bake(label));
            MeshRenderer mesh=tr.gameObject.AddComponent<MeshRenderer>();
            mesh.sharedMaterial=material;
            mesh.shadowCastingMode=ShadowCastingMode.Off;
            mesh.receiveShadows=false;
            mesh.lightProbeUsage=LightProbeUsage.Off;
            mesh.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return tr;
        }

        BoxCollider Solid(string label, V center, V size, float yaw=0)
        {
            Transform tr=new GameObject(label).transform;
            tr.SetParent(root,false);
            tr.localPosition=center;
            tr.localRotation=Quaternion.Euler(0,yaw,0);
            BoxCollider box=tr.gameObject.AddComponent<BoxCollider>();
            box.size=size;
            return box;
        }

        public int Landmark(Collider c) => !c ? 0 : c==depot ? 2 : wellHits.TryGetValue(c,out int id)?id:0;

        public void Build(int seed, Transform parent)
        {
            Dispose();
            random=new System.Random(seed);
            root=new GameObject("Высота • остров").transform;
            root.SetParent(parent,false);
            material=Keep(new Material(Resources.Load<Shader>("Country")) { name="Сельские материи" });
            material.SetTexture("_Loom",Keep(Weave()));
            m=new CountryMesh();
            Ground();
            Group("Дерновый пласт");
            House();
            Well(Farm.Well,1);
            Station();
            Group("Усадьба, колодец, полустанок");
            Outskirts();
            BuildPens();
            SkyIslands();
            RollingStock();
            LostRoute();
            material.SetTexture("_Meadow",Keep(Map()));
            turf=null;
            m=null;
            Tick(Daylight.Postcard,0);
        }

        public void Tick(float secs,float dispatch,int order=0,float dt=0,bool host=true,bool alarm=false)
        {
            if(!root)return;
            var light=new Daylight(secs);
            float dusk=light.Dusk,night=light.Night,morning=light.Dawn;
            V ambient=V.Lerp(V.Lerp(V.Lerp(At(.68f,.71f,.73f), At(.68f,.49f,.47f),dusk),
                At(.64f,.47f,.47f),morning),At(.18f,.235f,.37f),night);
            V sunlight=V.Lerp(V.Lerp(V.Lerp(At(.78f,.70f,.51f),At(1.15f,.63f,.24f),dusk),
                At(1.29f,.78f,.34f),morning),At(.12f,.16f,.23f),night);
            var sun=new Vector4(sunlight.x,sunlight.y,sunlight.z,night+.23f*light.Warm);
            material.SetVector("_Sun",sun);
            material.SetVector("_Ambient",ambient);
            Shader.SetGlobalVector("_VysotaSun",sun);
            Shader.SetGlobalVector("_VysotaAmbient",ambient);
            Rail.Tick(order,dispatch,dt,host);
            train.localPosition=Rail.Position;
            bool visible=Rail.Elapsed<15.95f||Rail.Elapsed>Farm.TrainDuration-15.95f;
            if(train.gameObject.activeSelf!=visible)train.gameObject.SetActive(visible);
            // Keep moving parts and smoke on a render clock between guest snapshots.
            // Daylight and arrival gameplay still use the replicated time.
            if(host || decorClock<0 || Abs(secs-decorClock)>1f)decorClock=secs;
            else decorClock=Lerp(decorClock+dt,secs,dt*4f);
            secs=decorClock;
            FreightDetails(secs,Rail.Speed,alarm);
            DriftRoute(secs);
            wheel.localRotation=Quaternion.Euler(0,0,-secs*6);
            for(int i=0;i<balloons.Length;i++)
            {
                float t=secs*PI/30+i*2.62f;
                balloons[i].localPosition=moorings[i]+At(Sin(t)*3.2f,Sin(2*t)*1.45f,Cos(t)*2.3f);
                balloons[i].localRotation=Quaternion.Euler(0,secs*1.5f,Sin(t*2)*4.2f);
            }
        }

        public void Dispose()
        {
            DisposeGrove();
            DisposePens();
            if(root) { root.gameObject.SetActive(false); Object.Destroy(root.gameObject); }
            foreach(Object asset in assets) if(asset) Object.Destroy(asset);
            assets.Clear();
            depot=null;wells.Clear();wellHits.Clear();
            root=null;
        }

        // Eight 64px repeatable swatches. Nearest filtering throughout.
        Texture2D Weave()
        {
            var t=new Texture2D(256,128,TextureFormat.RGBA32,false,true)
                { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat, name="Срезы материалов" };
            var pixels=new Color32[256*128];
            for(int iy=0;iy<128;iy++) for(int ix=0;ix<256;ix++)
            {
                int tile=ix/64+iy/64*4;
                int x=ix%64,y=iy%64;
                float noise=F(-.084f,.08f);
                float low=PerlinNoise((x>>1)*.35f,(y>>1)*.32f)-.5f;
                float grain=1+noise+low*.25f;
                switch(tile)
                {
                    case Timber:
                        grain+=.29f*(PerlinNoise(x*.1f,y*1.85f)-.5f);
                        if(y%8==0) grain*=.55f;
                        if(y%8==1) grain*=1.1f;
                        if(y%8==4 && (x+17*(y/8))%32==0) grain*=.24f;
                        break;
                    case Zinc:
                        grain+=x%8==0?-.32f:x%8==1?.2f:0;
                        if(y%32==0) grain*=.72f;
                        break;
                    case Shingle:
                        if((x+(y/8%2)*6)%12==0) grain*=.68f;
                        grain*=y%8==0?.50f:.85f+(y%8)*.05f;
                        break;
                    case Birch:
                        grain+=.15f*low;
                        if(PerlinNoise(x*.135f,y*.76f)>.67f || (x+5*y)%28<3 && y%5==0) grain*=.14f;
                        break;
                    case Leaf: grain+=low*.73f+(noise>0?.12f:-.12f); break;
                    case Rock: grain+=low*.45f; break;
                    case Rough: grain+=noise*1.7f; break;
                }
                byte value=(byte)Clamp((int)(185*grain),0,255);
                pixels[ix+iy*256]=new Color32(value,value,value,255);
            }
            t.SetPixels32(pixels);
            t.Apply(false,true);
            return t;
        }

        static float Segment(float x,float z,float ax,float az,float bx,float bz)
        {
            float u=bx-ax,v=bz-az;
            float t=Clamp01(((x-ax)*u+(z-az)*v)/(u*u+v*v));
            u=(x-ax)-u*t; v=(z-az)-v*t;
            return Sqrt(u*u+v*v);
        }

        void Lawn()
        {
            turf=new Color32[Resolution*Resolution];
            float bx=F(10,135),bz=F(10,135);
            for(int j=0;j<Resolution;j++) for(int i=0;i<Resolution;i++)
            {
                float x=i/8f-32,z=j/8f-32;
                float hue=PerlinNoise(x*.18f+bx,z*.18f+bz);
                float blot=PerlinNoise(x*.82f+bx,z*.82f+bz);
                float speck=F(-.08f,.08f);
                float limit=Max(0,Max(z-17,-z-15))*.6f;
                float path=Min(Abs(x+2.9f-.65f*Sin(z*.45f)-Max(0,z-11)*.43f)+limit,
                    Segment(x,z,-3,-3,8.45f,-1.04f));
                path=Min(path,Segment(x,z,-10,1.8f,-2.4f,.67f));
                path=Min(path,Segment(x,z,-15,16.5f,16,16.5f));
                float scuff=Clamp01((2.28f+blot*.83f-path-.36f*hue+speck)*.58f);
                float road=Clamp01((1.35f+blot*.53f-path-.28f*hue+speck)*2.25f);
                float edge=Clamp01((x*x+z*z-905)*.013f);
                float k=Clamp01(hue*.9f+blot*.32f-.27f+scuff*.42f+edge*.20f+speck);
                Color32 grass=Color32.Lerp(new Color32(76,95,54,255),new Color32(179,159,73,255),k);
                Color32 gravel=Color32.Lerp(new Color32(120,90,63,255),new Color32(200,167,113,255),blot+speck*2);
                turf[i+j*Resolution]=Color32.Lerp(grass,gravel,road);
            }
        }

        // Bake contact shadows into the meadow, avoiding stacked transparent ground decals.
        void Shade(float x,float z,float rx,float rz,float weight=.45f)
        {
            for(int j=Max(0,(int)((z+32-rz)*8)); j<Min(Resolution,(int)((z+32+rz)*8)+1); j++)
            for(int i=Max(0,(int)((x+32-rx)*8)); i<Min(Resolution,(int)((x+32+rx)*8)+1); i++)
            {
                float dx=(i/8f-32-x)/rx,dz=(j/8f-32-z)/rz;
                float dark=Clamp01((1-dx*dx-dz*dz)*2)*weight;
                int idx=i+j*Resolution;
                turf[idx]=Color32.Lerp(turf[idx],new Color32(26,28,38,255),dark);
            }
        }
        Texture2D Map()
        {
            var tex=new Texture2D(Resolution,Resolution,TextureFormat.RGBA32,false)
                {name="План полей",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(turf);
            tex.Apply(false,true);
            return tex;
        }

        void Ground()
        {
            Lawn();
            const int n=80;
            var vertices=new V[n+1]; var tris=new int[n*3];
            for(int i=0;i<n;i++)
            {
                vertices[i+1]=Circle(i*2*PI/n)*32;
                tris[i*3]=0; tris[i*3+1]=i+1; tris[i*3+2]=(i+1)%n+1;
            }
            for(int i=0;i<n;i++)
            {
                V a=vertices[i+1], b=vertices[(i+1)%n+1];
                // Constant material flag. UV coordinates follow the position for seamless ground.
                m.Terrain(V.zero,a,b);
                m.Face(b-V.up*1.2f,b,a,a-V.up*1.2f,0x77553b,Rock);
                m.Triangle(a-V.up*1.2f,b-V.up*1.2f,At(0,-18,0),0x534339,Rock);
            }
            var ground=Keep(new Mesh { name="Ground",vertices=vertices,triangles=tris });
            var floor=new GameObject("Ground");
            floor.transform.SetParent(root,false);
            floor.AddComponent<MeshCollider>().sharedMesh=ground;
        }
    }
}
