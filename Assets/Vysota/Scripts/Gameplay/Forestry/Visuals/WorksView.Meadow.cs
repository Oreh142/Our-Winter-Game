using UnityEngine;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class WorksView
    {
        const int PlotsPerWord=16;
        readonly MeshFilter[] patches=new MeshFilter[Meadow.Count/PlotsPerWord];
        readonly int[] lastCover=new int[Meadow.Count/PlotsPerWord];
        static readonly int[] petals={0xffefc8,0xff926d,0xffc953,0xbdcaff,0xffb2c0,0xfff5de};
        Material plants;
        int meadowSeed;
        void DrawMeadow(WorldState w)
        {
            bool reseed=meadowSeed!=w.Seed;
            meadowSeed=w.Seed;
            for(int n=0;n<patches.Length;n++)
            {
                var word=w.Works.Meadow[n];
                if(lastCover[n]==word&&!reseed)continue;
                lastCover[n]=word;
                if(word==0)
                {
                    if(patches[n])Show(patches[n].transform,false);
                    continue;
                }
                for(int j=0;j<PlotsPerWord;j++)
                {
                    var cover=(Cover)((word>>(2*j))&3);
                    if(cover==Cover.Bare)continue;
                    int index=n*PlotsPerWord+j;
                    var point=Meadow.Point(w.Seed,index);
                    var hash=Meadow.Hash(w.Seed,index);
                    MeadowPatch(point,cover,hash);
                }
                var mesh=m.Bake("Wild grass and flowers");
                if(patches[n])
                {
                    Object.Destroy(patches[n].sharedMesh);
                    patches[n].sharedMesh=mesh;
                    Show(patches[n].transform,true);
                }
                else
                {
                    var part=kit.Part("Meadow "+n,root,V.zero,mesh,plants);
                    patches[n]=part.GetComponent<MeshFilter>();
                    if(!plants)
                    {
                        var surface=part.gameObject.GetComponent<MeshRenderer>();
                        plants=new Material(surface.sharedMaterial){name="Seasonal meadow"};
                        plants.SetFloat("_Plants",1);
                        surface.sharedMaterial=plants;
                    }
                }
            }
        }
        void MeadowPatch(V at,Cover cover,uint hash)
        {
            float angle=(hash&255)*.046f;
            float phase=(hash>>10&255)/255f;
            int clumps=5+(int)(hash%6);
            int leaf=(hash&4)==0?0x83a347:0x729443;
            for(int i=0;i<clumps;i++)
            {
                var root=at+Circle(angle+i*2.4f)*(.17f+.89f*i/clumps);
                for(int j=0;j<4;j++)
                {
                    var side=Circle(angle+.97f*i+1.49f*j);
                    var foot=root+side*(j*.039f);
                    float length=.115f+.234f*Abs(Sin(phase*62+i*8+j*3.2f));
                    var half=V.Cross(V.up,side)*(.03f+.03f*phase);
                    m.Triangle(foot+half,foot+V.up*length+side*length*.46f,foot-half,
                        j==0?0xa3b85d:j==3?0x4e7436:leaf,Leaf,156);
                }
            }
            if(cover==Cover.Flowers)
            {
                int color=petals[(hash>>16)%petals.Length];
                int count=3+(int)(hash%4);
                for(int i=0;i<count;i++)
                {
                    V side=Circle(angle+i*2.4f),q=at+side*(.12f+i*.112f);
                    V top=q+V.up*(.35f+.16f*Sin(i*5.3f+angle))+.06f*side;
                    var edge=V.Cross(side,V.up);
                    m.Face(q-edge*.018f,q+edge*.018f,top+edge*.014f,top-edge*.014f,0x618944,Leaf,0,72);
                    var middle=V.Lerp(q,top,.49f);
                    m.Triangle(middle-side*.054f,middle+edge*.11f+V.up*.111f,middle+side*.054f,0x9bbc56,Leaf,91);
                    for(int j=0;j<5;j++)
                    {
                        var direction=Circle(j*PI*.4f+angle);
                        var flank=V.Cross(V.up,direction)*.052f;
                        var tip=direction*.119f+V.up*(.047f+direction.x*.048f);
                        m.Face(top,top+tip*.61f-flank,top+tip,top+tip*.61f+flank,i==0?0xfff0cb:color,Grain,.07f,72);
                    }
                    m.Bulb(top+.025f*V.up,At(.047f,.032f,.047f),0xe5992e,4,Grain,72);
                }
            }
            if(cover!=Cover.Bush)return;
            float height=.59f+.24f*phase;
            for(int i=0;i<6;i++)
            {
                var facing=Circle(angle+i*2.4f);
                V q=at+facing*(i*.1f)+V.up*(height-.072f*i);
                m.Beam(at,q,.061f,0x79503a,Timber);
                m.Bulb(q,At(.483f,.398f,.449f),i%2==1?0x557746:0x7f993d,6,Leaf,42);
                V berry=q+facing*.314f+V.up*.209f;
                m.Bulb(berry,V.one*.062f,0xd95136,4,Grain,42);
                m.Bulb(berry+V.Cross(facing,V.up)*.089f+V.up*.041f,V.one*.048f,0xffac52,4,Grain,42);
            }
        }

        void ReleaseMeadow()
        {
            foreach(var view in patches)if(view&&view.sharedMesh)Object.Destroy(view.sharedMesh);
            if(plants)Object.Destroy(plants);
        }
    }
}
