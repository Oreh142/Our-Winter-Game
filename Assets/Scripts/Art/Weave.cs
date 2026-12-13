using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    using static Dye;

    // Small hard-edged solids, bent strips and surfaces of revolution.
    // One mesh per rigid part, one palette material shared across the world.
    internal static class Dye
    {
        public const int Ink=0x191e28, Tar=0x342634, Cord=0x563636, Rust=0xa64629,
            Vermilion=0xff482c, Ember=0xff8732, Lamp=0xffdd85, Wax=0xfff6cf,
            Brass=0xca8b43, Ochre=0xf2b237, Sand=0xd3b989, Wood=0x935837,
            Leaf=0x5a8039, Lime=0xb6cc50, Pine=0x32472d, Root=0xcd1946,
            Plum=0x632b4c, Slate=0x495262, Iron=0x7e8b8c, Tin=0xb8c7ba,
            Enamel=0x348780, Sea=0x214952, Pool=0x78e9d9, Mist=0xc6ffed;

        public static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        public static Vector3 Up(float y) => new Vector3(0,y,0);
        public static Vector3 Turn(float angle, float r=1, float y=0) =>
            V(r*Mathf.Cos(angle),y,r*Mathf.Sin(angle));
    }


    internal sealed class Weave
    {
        readonly List<Vector3> vertices = new List<Vector3>(256), normals = new List<Vector3>(256);
        readonly List<int> indices = new List<int>(384);
        readonly List<Vector2> uv = new List<Vector2>(256);
        readonly List<Color32> colors = new List<Color32>(256);
        const float Tau = 2*Mathf.PI;

        public Mesh Finish(string name)
        {
            var mesh = new Mesh { name=name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        void Point(Vector3 p,Vector3 n,Color32 c)
        {
            vertices.Add(p);
            normals.Add(n);
            colors.Add(c);
            uv.Add(Mathf.Abs(n.y)>.6f ? new Vector2(p.x,p.z)
                : new Vector2(Mathf.Abs(n.x)>.65f?p.z:p.x,p.y));
        }

        public void Face(Vector3 a,Vector3 b,Vector3 c,int color,byte glow=0,bool both=false)
        {
            int first=vertices.Count;
            var normal=Vector3.Cross(b-a,c-a);
            // Unity normalizes vectors below 1e-5 to zero. Fine stitches are smaller.
            if(normal.sqrMagnitude<1e-15f) return;
            normal/=Mathf.Sqrt(normal.sqrMagnitude);
            var tint=new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,glow);
            Point(a,normal,tint); Point(b,normal,tint); Point(c,normal,tint);
            indices.Add(first); indices.Add(first+1); indices.Add(first+2);
            if(both) Face(a,c,b,color,glow);
        }

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int color,byte glow=0,bool both=false)
        {
            Face(a,b,c,color,glow,both);
            Face(a,c,d,color,glow,both);
        }

        public void Box(Vector3 origin,Vector3 extent,int color,byte glow=0,float yaw=0,float roll=0)
        {
            var q=Quaternion.Euler(0,yaw,roll);
            var x=q*Vector3.right*extent.x*.5f;
            var y=q*Vector3.up*extent.y*.5f;
            var z=q*Vector3.forward*extent.z*.5f;
            void Side(Vector3 a,Vector3 b,Vector3 c)
            {
                Vector3 p=origin+c;
                Quad(p-a-b,p+a-b,p+a+b,p-a+b,color,glow);
                p=origin-c;
                Quad(p-a+b,p+a+b,p+a-b,p-a-b,color,glow);
            }
            Side(x,y,z); Side(y,z,x); Side(z,x,y);
        }

        // x and z span the cross section, x cross z points back to a.
        public void Rod(Vector3 a,Vector3 b,float r,float s,int color,int sides=6,byte glow=0,bool caps=true)
        {
            if(s<.006f) s=0;
            var axis=(b-a).normalized;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.z)>.95f?Vector3.up:Vector3.forward).normalized;
            var z=Vector3.Cross(x,axis);
            var last=x;
            for(int i=1;i<=sides;i++)
            {
                var next=x*Mathf.Cos(i*Tau/sides)+z*Mathf.Sin(i*Tau/sides);
                var u=a+last*r; var v=a+next*r;
                var k=b+last*s; var l=b+next*s;
                if(s>0) Face(u,k,l,color,glow);
                if(r>0) Face(u,l,v,color,glow);
                if(caps && r>0) Face(a,u,v,color,glow);
                if(caps && s>0) Face(b,l,k,color,glow);
                last=next;
            }
        }

        public void Rim(float a,float b,float r,float s,int color,int sides=10,byte glow=0) =>
            Rod(Up(a),Up(b),r,s,color,sides,glow);

        public void Oval(Vector3 center,Vector3 rad,int color,int sides=8,int rows=5,byte glow=0)
        {
            Vector3 Ring(int i,int j)
            {
                if(j==0) return center-Up(rad.y);
                if(j==rows) return center+Up(rad.y);
                float h=Mathf.PI*(j/(float)rows-.5f);
                return center+Vector3.Scale(Turn(Tau*i/sides,Mathf.Cos(h),Mathf.Sin(h)),rad);
            }
            for(int j=0;j<rows;j++)
                for(int i=0;i<sides;i++)
                {
                    var a=Ring(i,j); var b=Ring(i,j+1);
                    var c=Ring(i+1,j+1); var d=Ring(i+1,j);
                    if(j<rows-1) Face(a,b,c,color,glow);
                    if(j>0) Face(a,c,d,color,glow);
                }
        }

        public void Band(Vector3 center,float radius,float width,int color,byte glow,int sides=32,bool dashed=false)
        {
            for(int i=0;i<sides;i++)
            {
                float a=Tau*i/sides,b=Tau*(i+(dashed?.52f:1f))/sides;
                Quad(center+Turn(a,radius),center+Turn(a,radius-width),
                     center+Turn(b,radius-width),center+Turn(b,radius),color,glow);
            }
        }
    }
}
