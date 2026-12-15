using UnityEngine;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class WorksView
    {
        const int TileCount=Trails.Across*Trails.Across;
        readonly MeshFilter[] paths=new MeshFilter[TileCount];
        readonly int[] lastWear=new int[TileCount*32];
        int trailSeason=-1;
        float nextTrailDraw;

        const int Span=Trails.Size*2, Stride=Span+1;
        readonly float[] density=new float[Stride*Stride];
        readonly byte[] grades=new byte[Trails.Side*Trails.Side];

        void DrawTrails(WorldState w)
        {
            if(time<nextTrailDraw&&nextTrailDraw-time<.17f)return;
            nextTrailDraw=time+.15f;
            int season=WorldSeasons.SeasonIndex(w);
            ulong dirty=0;
            foreach(var tile in w.Trails)
            {
                int k=tile.Id-1;
                bool changed=false;
                int tx=k%Trails.Across,tz=k/Trails.Across;
                for(int j=0;j<tile.Wear.Count;j++)
                {
                    int word=tile.Wear[j],i=k*32+j;
                    if(lastWear[i]==word&&season==trailSeason)continue;
                    for(int s=0;s<8;s++)
                    {
                        int value=(word>>(s*4))&15;
                        int grade=value<Trails.Threshold?0:value<Trails.Threshold+2?1:value<Trails.Threshold+5?2:3;
                        int index=(tz*16+j/2)*Trails.Side+tx*16+(j%2)*8+s;
                        if(grades[index]!=grade||grade>0&&season!=trailSeason)changed=true;
                        grades[index]=(byte)grade;
                    }
                    lastWear[i]=word;
                }
                if(!changed)continue;
                // Margins also cross patch boundaries and diagonal corners.
                for(int z=Mathf.Max(0,tz-1);z<=Mathf.Min(Trails.Across-1,tz+1);z++)
                    for(int x=Mathf.Max(0,tx-1);x<=Mathf.Min(Trails.Across-1,tx+1);x++)
                        dirty|=1UL<<(z*Trails.Across+x);
            }
            trailSeason=season;
            for(int k=0;k<TileCount;k++)
            {
                if((dirty&(1UL<<k))==0)continue;
                var filter=paths[k];
                if(!DrawPatch(w.Seed,k%Trails.Across*16,k/Trails.Across*16,season==0))
                {
                    if(filter)Show(filter.transform,false);
                    continue;
                }
                var mesh=m.Bake("Worn ground");
                if(!filter)
                    paths[k]=kit.Part("Footpath "+k,root,V.zero,mesh).GetComponent<MeshFilter>();
                else
                {
                    Object.Destroy(filter.sharedMesh);
                    filter.sharedMesh=mesh;
                    Show(filter.transform,true);
                }
            }
        }

        // Stamp a soft kernel at each worn cell. Contour the combined density
        // so curves, crossings and varying widths share the same continuous edge.
        bool DrawPatch(int seed,int startX,int startZ,bool snow)
        {
            System.Array.Clear(density,0,density.Length);
            float peak=0;
            for(int z=-1;z<=16;z++)
            for(int x=-1;x<=16;x++)
            {
                if((uint)(x+startX)>=Trails.Side||(uint)(z+startZ)>=Trails.Side)continue;
                byte grade=grades[(startZ+z)*Trails.Side+startX+x];
                if(grade==0)continue;
                int cx=x*2+1,cz=z*2+1;
                for(int j=Mathf.Max(0,cz-2);j<=Mathf.Min(Span,cz+2);j++)
                for(int i=Mathf.Max(0,cx-2);i<=Mathf.Min(Span,cx+2);i++)
                {
                    int d=(i-cx)*(i-cx)+(j-cz)*(j-cz);
                    float weight=d switch {0=>1,1=>.73f,2=>.53f,4=>.28f,5=>.2f,8=>.08f,_=>0};
                    float value=density[j*Stride+i]+=weight*(.82f+grade*.125f);
                    peak=Mathf.Max(peak,value);
                }
            }
            if(peak<.83f)return false;
            float pitch=Trails.Pitch*.5f;
            V Vertex(int x,int z)
            {
                int i=startX*2+x,j=startZ*2+z;
                uint n=Meadow.Hash(seed,j*257+i);
                return At(i*pitch-IslandPlots.Radius, density[z*Stride+x]+((n&31)-15f)*.005f,j*pitch-IslandPlots.Radius);
            }
            for(int z=0;z<Span;z++)
            for(int x=0;x<Span;x++)
            {
                V a=Vertex(x,z),b=Vertex(x,z+1),c=Vertex(x+1,z+1),d=Vertex(x+1,z);
                float high=Mathf.Max(Mathf.Max(a.y,b.y),Mathf.Max(c.y,d.y));
                if(high<.83f)continue;
                void Band(float cutoff,float y,int colour)
                {
                    if(high<cutoff)return;
                    Clip(a,b,c,cutoff,y,colour);
                    Clip(a,c,d,cutoff,y,colour);
                }
                Band(.83f,.028f,snow?0xc2c8c6:0x989551);
                Band(1.08f,.034f,snow?0xb4ada2:0xb58d59);
                Band(1.74f,.04f,snow?0xa3998a:0x997245);
                if(a.y<1.21f)continue;
                uint grain=Meadow.Hash(seed,(startZ*2+z)*257+startX*2+x);
                float size=.025f+(grain&7)*.008f;
                V q=At(a.x+((grain>>4)&7)*.042f,.047f,a.z+((grain>>7)&7)*.046f);
                m.Face(q-V.right*size,q+V.forward*(size*.6f),q+V.right*size,q-V.forward*(size*.7f),
                    snow?0xd8d5ca:(grain&1)==0?0x77543b:0xb99c6e,Rock);
            }
            return true;
        }

        // y contains density until clipped, then it is the surface elevation.
        void Clip(V a,V b,V c,float cutoff,float height,int colour)
        {
            int mask=(a.y>=cutoff?1:0)|(b.y>=cutoff?2:0)|(c.y>=cutoff?4:0);
            if(mask==0)return;
            V Flat(V p)=>At(p.x,height,p.z);
            if(mask==7){m.Triangle(Flat(a),Flat(b),Flat(c),colour,Rough);return;}
            if(mask==2||mask==5)(a,b,c)=(b,c,a);
            else if(mask==4||mask==3)(a,b,c)=(c,a,b);
            V ab=Flat(V.Lerp(a,b,(cutoff-a.y)/(b.y-a.y)));
            V ac=Flat(V.Lerp(a,c,(cutoff-a.y)/(c.y-a.y)));
            if(a.y>=cutoff)m.Triangle(Flat(a),ab,ac,colour,Rough);
            else m.Face(ab,Flat(b),Flat(c),ac,colour,Rough);
        }

        void ReleaseTrails()
        {
            foreach(var filter in paths)if(filter&&filter.sharedMesh)Object.Destroy(filter.sharedMesh);
        }
    }
}
