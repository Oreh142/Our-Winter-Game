using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    // All airborne meshes share the same paper-grain sheet. A body or a joint costs one renderer.
    internal sealed class SkyMotorParts : IDisposable
    {
        static readonly int Sun=Shader.PropertyToID("_VysotaSun");
        static readonly int Sky=Shader.PropertyToID("_VysotaAmbient");
        static readonly int Light=Shader.PropertyToID("_Sun");
        static readonly int Fill=Shader.PropertyToID("_Ambient");
        static int users, updated=-1;
        static Texture2D grain;
        static Material enamel, cloth, glass;
        readonly List<Mesh> meshes=new List<Mesh>();
        public readonly Transform Root;
        public readonly CountryMesh Draw=new CountryMesh();
        bool disposed;

        public SkyMotorParts(Transform parent,string label)
        {
            Root=new GameObject(label).transform;
            Root.SetParent(parent,false);
            if(!enamel)
            {
                grain=new Texture2D(128,64,TextureFormat.RGBA32,false,true)
                    { name="Frost and Enamel", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Repeat };
                var pixels=new Color32[128*64];
                var rng=new System.Random(137);
                for(int y=0;y<64;y++) for(int x=0;x<128;x++)
                {
                    int cell=x/32+4*(y/32);
                    int n=rng.Next(-13,13);
                    if(cell==Rough || cell==Rock) n*=3;
                    if(cell==Zinc && x%4==0) n-=45;
                    if(cell==Timber && y%6==0) n-=52;
                    if(cell==Leaf && (x+((y/2)%2)*2)%4==0 && y%2==0) n+=40;
                    byte g=(byte)(186+n);
                    pixels[x+128*y]=new Color32(g,g,g,255);
                }
                grain.SetPixels32(pixels);
                grain.Apply(false,true);
                enamel=new Material(GameConfig.Active.Shaders.Country) { name="Aircraft" };
                enamel.SetTexture("_Loom",grain);
                updated=-1;
            }
            users++;
            SyncLight();
        }

        public static void SyncLight()
        {
            if(updated==Time.frameCount || !enamel) return;
            updated=Time.frameCount;
            Vector4 sky=Shader.GetGlobalVector(Sky);
            if(sky.y<=0) return;
            enamel.SetVector(Fill,sky);
            enamel.SetVector(Light,Shader.GetGlobalVector(Sun));
        }

        public Transform CrewPart(Transform parent,string name,V pos,Action<Weave> build)
        {
            if(!cloth) cloth=new Material(GameConfig.Active.Shaders.FarmWeave) { name="Passengers" };
            var shape=new Weave();
            build(shape);
            var mesh=shape.Finish(name);
            meshes.Add(mesh);
            return Part(name,parent,pos,mesh,cloth);
        }

        public void Windows(Transform parent,Weave shape)
        {
            if(!glass)
            {
                glass=new Material(GameConfig.Active.Shaders.FarmWeave) { name="Windshield",renderQueue=2980 };
                glass.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_Opacity",.23f);
            }
            var mesh=shape.Finish("Windows");
            meshes.Add(mesh);
            Part(mesh.name,parent,V.zero,mesh,glass);
        }

        public Transform Part(string name,Transform parent, V pos, Mesh shared=null,Material material=null)
        {
            if(!shared)
            {
                shared=Draw.Bake(name);
                meshes.Add(shared);
            }
            var tr=new GameObject(name).transform;
            tr.SetParent(parent,false);
            tr.localPosition=pos;
            tr.gameObject.AddComponent<MeshFilter>().sharedMesh=shared;
            var mr=tr.gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial=material?material:enamel;
            mr.shadowCastingMode=ShadowCastingMode.Off;
            mr.receiveShadows=false;
            mr.lightProbeUsage=LightProbeUsage.Off;
            mr.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return tr;
        }

        // Replace a private mesh without replacing its renderer, children or bindings.
        internal void Rebuild(Transform part)
        {
            var filter=part.GetComponent<MeshFilter>();
            var old=filter.sharedMesh;
            var fresh=Draw.Bake(part.name);
            filter.sharedMesh=fresh;
            meshes.Remove(old);
            meshes.Add(fresh);
            Object.Destroy(old);
        }

        // Polygonal cylinders, rims and lenses with an arbitrary axis.
        public void Round(V a,V b,float r,float R,int paint,int count=10,float glow=0,bool cap=true,int tile=Grain)
        {
            V normal=(b-a).normalized;
            V right=V.Cross(Abs(normal.y)<.94f?V.up:V.forward,normal).normalized;
            V up=V.Cross(normal,right);
            V u=right;
            for(int j=1;j<=count;j++)
            {
                float t=j*PI*2/count;
                V v=right*Cos(t)+up*Sin(t);
                Draw.Face(a+u*r,a+v*r,b+v*R,b+u*R,paint,tile,glow);
                if(cap)
                {
                    Draw.Triangle(a,a+v*r,a+u*r,paint,tile,0,glow);
                    Draw.Triangle(b,b+u*R,b+v*R,paint,tile,0,glow);
                }
                u=v;
            }
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(Root)
            {
                Root.gameObject.SetActive(false);
                Object.Destroy(Root.gameObject);
            }
            foreach(var mesh in meshes) if(mesh) Object.Destroy(mesh);
            meshes.Clear();
            if(--users==0)
            {
                Object.Destroy(enamel);
                Object.Destroy(grain);
                if(cloth) Object.Destroy(cloth);
                if(glass) Object.Destroy(glass);
                cloth=glass=enamel=null;
                grain=null;
            }
        }
    }
}
