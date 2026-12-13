using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Vysota
{
    // One static mesh per landscape group. The atlas tile lives in uv.z, emission in uv.w.
    internal sealed class CountryMesh
    {
        internal const int Field = -1, Grain = 0, Timber = 1, Zinc = 2, Shingle = 3,
            Birch = 4, Leaf = 5, Rock = 6, Rough = 7;
        readonly List<V> points = new List<V>();
        readonly List<V> normals = new List<V>();
        readonly List<Vector4> uv = new List<Vector4>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();

        public static V At(float x, float y, float z) => new V(x,y,z);
        public static V Circle(float angle) => At(Sin(angle),0,Cos(angle));

        static Color32 Tint(int c, byte sway) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, sway);
        public void Face(V a, V b, V c, V d, int rgb, int tile=Grain, float glow=0, byte wind=0)
        {
            V n = V.Cross(b-a,d-a).normalized;
            float u = (d-a).magnitude*.5f, v = (b-a).magnitude*.5f;
            int i = points.Count;
            Color32 tint = Tint(rgb,wind);
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for(int j=0;j<4;j++) { normals.Add(n); colors.Add(tint); }
            uv.Add(new Vector4(0,0,tile,glow)); uv.Add(new Vector4(0,v,tile,glow));
            uv.Add(new Vector4(u,v,tile,glow)); uv.Add(new Vector4(u,0,tile,glow));
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }
        public void Triangle(V a, V b, V c, int rgb, int tile=Grain, byte wind=0, float glow=0)
        {
            V n=V.Cross(b-a,c-a).normalized;
            int i=points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            for(int j=0;j<3;j++) normals.Add(n);
            colors.Add(Tint(rgb,0)); colors.Add(Tint(rgb,wind)); colors.Add(Tint(rgb,0));
            uv.Add(new Vector4(0,0,tile,glow));
            uv.Add(new Vector4(0,(b-a).magnitude*.5f,tile,glow));
            uv.Add(new Vector4((c-a).magnitude*.5f,0,tile,glow));
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        }

        public void Box(V mid, V size, int rgb, int tile=Grain, float glow=0)
            => Block(mid, V.right*(size.x*.5f), V.up*(size.y*.5f), V.forward*(size.z*.5f), rgb,tile,glow);

        public void Block(V mid, V x, V y, V z, int rgb, int tile=Grain, float glow=0)
        {
            V a=mid-x-y-z, b=mid-x+y-z, c=mid+x+y-z, d=mid+x-y-z;
            V e=a+2*z, f=b+2*z, g=c+2*z, h=d+2*z;
            Face(a,b,c,d,rgb,tile,glow);
            Face(h,g,f,e,rgb,tile,glow);
            Face(e,f,b,a,rgb,tile,glow);
            Face(d,c,g,h,rgb,tile,glow);
            Face(b,f,g,c,rgb,tile,glow);
            Face(e,a,d,h,rgb,tile,glow);
        }

        public void Beam(V a,V b,float width,int rgb, int tile=Grain, float depth=0)
        {
            V y=(b-a).normalized;
            V x=V.Cross(y,Abs(y.z)<.91f ? V.forward : V.right).normalized;
            V z=V.Cross(x,y);
            Block((a+b)*.5f,x*(width*.5f),(b-a)*.5f,z*(depth>0?depth:width)*.5f,rgb,tile);
        }

        public void Ring(V a,V b,float ra,float rb,int sides,int rgb,int tile=Grain,
            bool cap=true,byte wind=0,float glow=0)
        {
            V first=Circle(0);
            for(int i=0;i<sides;i++)
            {
                V last=Circle((i+1)*2*PI/sides);
                Face(a+last*ra,b+last*rb,b+first*rb,a+first*ra,rgb,tile,glow,wind);
                if(cap) Triangle(b,b+first*rb,b+last*rb,rgb,tile,wind,glow);
                first=last;
            }
        }

        // Variable radius sections make rounded, sharply faceted tree canopies and aerostats.
        public void Bulb(V p,V size,int rgb,int sides=6,int tile=Leaf,byte wind=140)
        {
            V axis=V.up*size.y;
            V first=V.Scale(Circle(0),size);
            for(int i=0;i<sides;i++)
            {
                V last=V.Scale(Circle((i+1)*2*PI/sides),size);
                V a=p+first*.88f-axis*.40f, b=p+first*.77f+axis*.49f;
                V c=p+last*.77f+axis*.49f, d=p+last*.88f-axis*.40f;
                Face(d,c,b,a,rgb,tile,0,wind);
                Triangle(b,c,p+axis,rgb,tile,wind);
                Triangle(a,p-axis,d,rgb,tile,wind);
                first=last;
            }
        }

        public void Terrain(V a,V b,V c)
        {
            Triangle(a,b,c,0xffffff,Field);
            for(int i=uv.Count-3;i<uv.Count;i++)
                uv[i]=new Vector4(points[i].x*.5f,points[i].z*.5f,Field,0);
        }

        public Mesh Bake(string label)
        {
            Mesh m=new Mesh {name=label};
            if(points.Count>65535) m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(points); m.SetNormals(normals); m.SetColors(colors); m.SetUVs(0,uv);
            m.SetTriangles(indices,0,true);
            var bounds=m.bounds;
            bounds.Expand(.5f);
            m.bounds=bounds;
            m.UploadMeshData(true);
            points.Clear(); normals.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
            return m;
        }
    }
}
