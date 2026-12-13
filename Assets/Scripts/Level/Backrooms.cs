using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    /// <summary>Isolated camera set below the railway. Coordinates are metres, the rug is at y=0.</summary>
    public sealed class Backrooms : IDisposable
    {
        public static readonly V Origin=new V(0,-400f,0);
        const float Height=2.74f, Limit=18f;
        const int Rug=0, Paper=1, Tile=2, Trim=3, Diffuser=4, Fascia=5, Brass=6, Grille=7;
        const int Linen=0xf2d667, Mustard=0xb39042, Undercoat=0x715629;
        const int OcclusionResolution=384;
        static readonly int Seconds=Shader.PropertyToID("_PassageTime");
        readonly List<Rect> walls=new List<Rect>();
        readonly GameObject stage;
        readonly Mesh mesh;
        readonly Material material;
        readonly Texture2D corners,lamps;
        CountryMesh geometry;
        bool disposed;

        public Backrooms(Transform parent)
        {
            stage=new GameObject("Отдел возврата • нижний этаж");
            stage.transform.SetParent(parent,false);
            stage.transform.position=Origin;
            geometry=new CountryMesh();
            Fabric();
            Plan();
            Outlets();
            corners=BakeCorners();
            lamps=Fluorescents();
            mesh=geometry.Bake("Комнаты за полотном");
            geometry=null;
            walls.Clear();
            material=new Material(Resources.Load<Shader>("Backrooms")) {name="Жёлтый свет"};
            material.SetTexture("_Corners",corners);
            material.SetTexture("_Lamplights",lamps);
            stage.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=stage.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            Tick(0);
        }

        public void Tick(float seconds)
        {
            if(!disposed) material.SetFloat(Seconds,seconds);
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            if(stage)
            {
                stage.SetActive(false);
                Object.Destroy(stage);
            }
            if(mesh) Object.Destroy(mesh);
            if(corners) Object.Destroy(corners);
            if(lamps) Object.Destroy(lamps);
            if(material) Object.Destroy(material);
        }

        void Fabric()
        {
            geometry.Face(At(-Limit,0,-Limit),At(-Limit,0,Limit),At(Limit,0,Limit),
                At(Limit,0,-Limit),0xc7a149,Rug);
            geometry.Face(At(-Limit,Height,Limit),At(-Limit,Height,-Limit),
                At(Limit,Height,-Limit),At(Limit,Height,Limit),0xb4a16c,Tile);
        }

        void Partition(float x,float z,float width,float depth,int paper=Linen)
        {
            walls.Add(new Rect(x-width*.5f,z-depth*.5f,width,depth));
            var p=At(x,0,z);
            geometry.Box(p+V.up*(Height*.5f),At(width,Height+.02f,depth),paper,Paper);
            // Old rubber skirting and a slightly brighter piping along its top edge.
            geometry.Box(p+V.up*.048f,At(width+.041f,.098f,depth+.041f),Mustard,Trim);
            geometry.Box(p+V.up*.104f,At(width+.056f,.017f,depth+.056f),0xd3af5f,Trim);
            geometry.Box(p+V.up*(Height-.029f),At(width+.056f,.062f,depth+.056f),Undercoat,Fascia);
        }

        void Plan()
        {
            // Opening view along +Z. Two broad portals lead into smaller unlit side passages.
            Partition(-2.86f,3.61f,.92f,1.02f);
            Partition(3.18f,3.92f,1.46f,1.62f,0xead36c);
            Partition(-3.63f,8.58f,2.96f,.43f,0xeed06b);
            Partition(3.91f,8.58f,3.37f,.43f);
            Partition(-2.31f,9.44f,.32f,1.81f);
            Partition(2.38f,9.84f,.31f,2.55f);
            Partition(-2.54f,12.34f,1.2f,.44f,0xf1d675);
            Partition(1.12f,12.34f,3.72f,.44f,0xf1d675);
            // A doorless opening onto a deeper, unlit return corridor.
            geometry.Box(At(-1.34f,2.448f,12.34f),At(1.2f,.604f,.44f),0xf1d675,Paper);
            geometry.Box(At(-1.34f,2.141f,12.34f),At(1.26f,.066f,.487f),Mustard,Trim);
            foreach(float x in new[]{-1.94f,-.74f})
                geometry.Box(At(x,1.07f,12.34f),At(.062f,2.14f,.487f),Mustard,Trim);
            Partition(-1.91f,14.3f,2.42f,.25f,0xbda456);
            Partition(-5.75f,5.02f,.37f,7.32f);
            Partition(5.61f,4.11f,.43f,4.92f,0xd9c15d);
            Partition(7.22f,7.04f,.56f,5.93f);
            Partition(-8.23f,9.63f,.71f,5.13f);
            Partition(-9.65f,4.19f,3.39f,.55f);
            Partition(9.72f,2.96f,2.86f,.56f);
            Partition(5.70f,12.71f,1.17f,2.05f);
            Partition(-6.07f,12.41f,.72f,1.48f);
            // Keep the landing point clear. A turn reveals an asymmetric open-plan office.
            Partition(3.95f,-1.04f,.58f,3.45f,0xd8c269);
            Partition(5.62f,-2.55f,3.58f,.41f);
            Partition(-3.76f,-.71f,.93f,1.08f);
            Partition(-5.49f,-2.76f,3.46f,.45f);
            Partition(-1.94f,-4.97f,.63f,3.46f);
            Partition(.34f,-6.59f,4.84f,.39f);
            Partition(3.49f,-5.96f,.78f,1.56f);
            Partition(6.61f,-8.78f,.66f,4.37f);
            Partition(-6.13f,-8.61f,1.12f,1.16f);
            Partition(-8.67f,-10.78f,4.34f,.44f);
            Partition(-8.79f,-.56f,.67f,4.83f);
            Partition(-10.98f,-6.24f,.37f,4.99f);
            Partition(10.79f,-5.46f,2.57f,.39f);
            Partition(12.01f,-2.41f,.74f,6.51f);
            Partition(2.95f,-11.78f,4.65f,.37f);
            Partition(-1.04f,-10.76f,.64f,2.48f);
            // End caps remain behind a second layer of posts in every direction.
            for(int s=-1;s<=1;s+=2)
            {
                Partition(s*12.71f,8.21f,.65f,2.68f);
                Partition(s*10.21f,11.79f,4.39f,.48f);
                Partition(s*13.81f,-11.38f,2.61f,3.77f);
                Partition(s*6.94f,-14.77f,3.61f,.73f);
                Partition(s*4.35f,14.75f,3.66f,.67f);
                Partition(s*Limit,0,.62f,Limit*2);
                Partition(0,s*Limit,Limit*2,.62f);
            }
        }

        void Outlets()
        {
            // Ceramic outlets, one missing faceplate, dirty air-return grilles and a cable chase.
            void Socket(V p,bool broken)
            {
                geometry.Box(p,At(.183f,.109f,.023f),broken?Undercoat:0xd8be79,Fascia);
                for(int s=-1;s<=1;s+=2)
                {
                    V q=p+At(s*.042f,0,-.014f);
                    geometry.Box(q,At(.066f,.073f,.015f),broken?0x342719:0xab935a,Fascia);
                    for(int j=-1;j<=1;j+=2)
                        geometry.Box(q+At(j*.013f,0,-.01f),At(.009f,.015f,.007f),0x251d13,Fascia);
                }
            }
            Socket(At(-2.71f,.294f,3.091f),false);
            Socket(At(3.45f,.317f,3.106f),true);
            Socket(At(.83f,.295f,12.109f),false);
            Socket(At(-3.71f,.284f,8.357f),false);
            geometry.Box(At(-2.408f,1.376f,3.124f),At(.067f,2.714f,.069f),0xcdb672,Trim);
            geometry.Box(At(2.683f,.418f,3.104f),At(.313f,.229f,.027f),Undercoat,Fascia);
            for(int i=0;i<7;i++)
                geometry.Box(At(2.683f,.332f+i*.029f,3.08f),At(.284f,.019f,.041f),0xbca05f,Trim);
            for(int i=-2;i<=2;i++)
            {
                V center=At(i*4.8f+2.4f,Height-.014f,i%2==0?5.4f:-4.2f);
                geometry.Box(center,At(1.151f,.021f,.559f),0x584829,Grille);
                geometry.Box(center+V.down*.013f,At(1.078f,.017f,.501f),0x6c5635,Grille);
            }
        }

        // Packed distances to the nearest and second nearest partition. The second
        // channel allows wallpaper to darken where it meets a perpendicular wall.
        Texture2D BakeCorners()
        {
            const int n=OcclusionResolution;
            const float reach=1.88f;
            var pixels=new Color32[n*n];
            for(int j=0;j<pixels.Length;j++) pixels[j]=new Color32(255,255,0,255);
            float step=2*Limit/n;
            foreach(var r in walls)
            {
                float left=r.xMin,right=r.xMax,near=r.yMin,far=r.yMax;
                int x0=Max(0,FloorToInt((left+Limit-reach)/step)),x1=Min(n,CeilToInt((right+Limit+reach)/step));
                int z0=Max(0,FloorToInt((near+Limit-reach)/step)),z1=Min(n,CeilToInt((far+Limit+reach)/step));
                for(int j=z0;j<z1;j++)
                {
                    float z=(j+.5f)*step-Limit;
                    float dz=Max(0,Max(near-z,z-far));
                    for(int i=x0;i<x1;i++)
                    {
                        float x=(i+.5f)*step-Limit;
                        float dx=Max(0,Max(left-x,x-right));
                        float d=Sqrt(dx*dx+dz*dz);
                        if(d>=reach) continue;
                        byte val=(byte)(d*(255f/reach));
                        int index=i+j*n;
                        var px=pixels[index];
                        if(val<px.r) { px.g=px.r; px.r=val; }
                        else if(val<px.g) px.g=val;
                        pixels[index]=px;
                    }
                }
            }
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false,true)
                {name="Мягкие углы",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        // The shared 9 x 15 index is also used by the shader to light nearby surfaces.
        Texture2D Fluorescents()
        {
            var map=new Texture2D(9,15,TextureFormat.RGBA32,false,true)
                {name="План освещения",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var cells=new Color32[9*15];
            for(int j=0;j<15;j++) for(int i=0;i<9;i++)
            {
                int id=i+9*j;
                float x=(i-4)*4.8f,z=(j-7)*2.4f+.60f;
                bool hero=i==4 && j>=7&&j<=11;
                if(Abs(x)>16.5f || Abs(z)>17f) continue;
                var area=new Rect(x-.97f,z-.381f,1.94f,.762f);
                if(walls.Exists(rect=>rect.Overlaps(area))) continue;
                if(!hero && (i*13+j*5+2)%7<2) continue;
                bool dark=!hero && ((id*17+21)%11<3 || (j==10&&(i==3||i==5)));
                V center=At(x,Height-.033f,z);
                geometry.Box(center,At(1.807f,.063f,.618f),0x524a38,Fascia);
                geometry.Box(center+V.down*.035f,At(1.752f,.027f,.563f),0xb0a789,Brass);
                geometry.Box(center+V.down*.053f,At(1.684f,.019f,.495f),0xfff0d5,Diffuser,id);
                cells[id]=new Color32(dark?(byte)0:(byte)255,0,0,255);
            }
            map.SetPixels32(cells);
            map.Apply(false,true);
            return map;
        }
    }
}
