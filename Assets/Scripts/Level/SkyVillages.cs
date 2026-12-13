using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        readonly V[] moorings={
            At(-28,13,45), At(-25,17,73), At(5,11,56), At(-34,1,-29),
            At(47,4,-27), At(31,12,-53), At(-19,-4,-47), At(-49,15,2)
        };
        readonly Transform[] balloons=new Transform[8];

        void Aerostat(int i)
        {
            const int sides=14;
            int tint=i%3==0?Red:i%3==1?Teal:Gold;
            float s=F(.71f,1.08f);
            float[] radii={.48f,1.24f,1.85f,2.08f,1.89f,1.15f,.29f};
            float[] heights={ -2.83f,-1.69f,-.64f,.22f,1.17f,1.96f,2.28f };
            for(int j=0;j<sides;j++)
            {
                V a=Circle(2*PI*j/sides), b=Circle(2*PI*(j+1)/sides);
                for(int k=0;k<heights.Length-1;k++)
                {
                    V low=V.up*heights[k]*s, high=V.up*heights[k+1]*s;
                    float x=radii[k]*s,y=radii[k+1]*s;
                    m.Face(low+b*x,high+b*y,high+a*y,low+a*x,
                        k==0?Bark:((j+(i%2==1&&k==2?1:0))%2==0?tint:0xffcf7d),Rough,.12f);
                }
                m.Triangle(a*radii[6]*s+V.up*heights[6]*s,b*radii[6]*s+V.up*heights[6]*s,
                    V.up*2.35f*s,Bark);
            }
            for(int j=0;j<4;j++)
            {
                V u=Circle(PI/4+j*PI/2);
                m.Beam((u*.51f-V.up*3.91f)*s,(u*.61f-V.up*2.68f)*s,.054f,Bark);
            }
            m.Box(V.down*4.01f*s,At(.94f,.68f,.94f)*s,0x6f4e32,Timber);
            m.Box(V.down*3.64f*s,At(1.04f,.14f,1.04f)*s,Bark);
            m.Ring(V.down*3.3f*s,V.down*2.74f*s,.11f,.23f,6,Lamp,Grain,true,0,1);
            balloons[i]=Group("Почтовый аэростат "+i);
        }

        void Island(V p,float radius,int kind)
        {
            const int n=15;
            V[] rim=new V[n], waist=new V[n], roots=new V[n];
            for(int i=0;i<n;i++)
            {
                V axis=Circle(i*2*PI/n);
                float r=radius*F(.88f,1.13f);
                rim[i]=p+axis*r;
                waist[i]=p+axis*r*.82f-V.up*radius*F(.20f,.35f);
                roots[i]=p+axis*r*F(.30f,.47f)-V.up*radius*F(.53f,.73f);
            }
            V tip=p+At(radius*.21f,-radius*.86f,-radius*.21f);
            for(int i=0;i<n;i++)
            {
                int j=(i+1)%n;
                m.Triangle(p,rim[i],rim[j],0x8b8e43,Leaf);
                V a=rim[i]-V.up*.52f,b=rim[j]-V.up*.52f;
                m.Face(b,rim[j],rim[i],a,0x817244,Leaf);
                m.Face(waist[j],b,a,waist[i],Pick(0x584137,0x655348),Rock);
                m.Face(roots[j],waist[j],waist[i],roots[i],Pick(0x4c3d38,0x51453e),Rock);
                m.Triangle(roots[i],roots[j],tip,0x362e31,Rock);
                if(i%3==0)
                {
                    V start=waist[i];
                    m.Beam(start,start-At(.33f,F(1,4),.53f),.18f,Bark);
                }
            }
            for(int j=0;j<12;j++)
            {
                V pine=p+Circle(j*2*PI/12)*radius*F(.58f,.85f);
                float h=F(1.8f,4.5f);
                m.Ring(pine,pine+V.up*h,h*.26f,.047f,5,Pick(Pine,0x59683d),Leaf,false);
            }
            if(kind==0)
            {
                // Distant concrete workers' dormitory with a few lit stairwells.
                m.Box(p+V.up*4.30f,At(10.73f,8.6f,4.2f),0x9b9583,Rock);
                m.Box(p+V.up*8.70f,At(11,.22f,4.46f),Coal);
                m.Box(p+At(2.75f,9.17f,0),At(2.4f,.87f,2.54f),Bark);
                for(int x=-4;x<=4;x++) for(int y=0;y<4;y++)
                {
                    bool lit=random.Next(7)==0;
                    m.Box(p+At(x*1.10f,1.19f+y*2.08f,0),At(.68f,1.13f,4.24f),lit?Lamp:Coal,Grain,lit?.92f:0);
                }
                m.Beam(p+At(2.8f,9.4f,0),p+At(2.8f,14.65f,0),.114f,Coal);
                m.Box(p+At(2.8f,14.68f,0),V.one*.33f,Red,Grain,1);
            }
            else if(kind==1)
            {
                V basePoint=p+V.right*1.28f;
                for(int s=-1;s<=1;s+=2)
                for(int t=-1;t<=1;t+=2)
                {
                    V lower=basePoint+At(s*1.89f,0,t*1.89f);
                    V upper=basePoint+At(s*1.21f,7.04f,t*1.21f);
                    m.Beam(lower,upper,.37f,Bark);
                    m.Beam(lower,upper-V.right*s*2.42f,.18f,Bark);
                }
                m.Ring(basePoint+V.up*6.80f,basePoint+V.up*10.24f,2.21f,2.21f,10,Red,Zinc);
                m.Ring(basePoint+V.up*8.64f,basePoint+V.up*9.30f,2.24f,2.24f,10,White);
                m.Ring(basePoint+V.up*10.24f,basePoint+V.up*11.62f,2.49f,.12f,10,Teal);
            }
            else
            {
                for(int i=-1;i<=1;i++)
                {
                    V q=p+At(i*radius*.47f,0,i==0?-1.56f:2.12f);
                    float w=radius*.42f;
                    float h=F(1.92f,3.13f);
                    Gable(q,w,w*.77f,h,w*.37f,Pick(0x9e784f,0xe0c799),Pick(Red,Teal),false);
                    m.Box(q+V.up*(h*.59f),At(.75f,.97f,w*.78f),Lamp,Grain,.85f);
                    m.Box(q+At(w*.28f,h+w*.36f,0),At(.37f,1.84f,.37f),Bark);
                }
            }
        }

        void SkyIslands()
        {
            // Preserve the central strip of open sky and the +X flying creature's route.
            Island(At(-47,5.6f,47),10.6f,2);
            Island(At(-37,26.12f,74),9.46f,1);
            Island(At(21,28.27f,75),11.48f,2);
            Island(At(59,6.3f,47),12.1f,2);
            Island(At(69,0,20.7f),9.54f,1);
            Island(At(-77,0,20.7f),11.77f,0);
            Island(At(43,-3,-26),8.88f,1);
            Island(At(-50,6.56f,-35),10.57f,2);
            Island(At(-31,6,-65),12.17f,0);
            Island(At(13,4.76f,-49),8.88f,2);
            Island(At(50,-2.21f,-60),11.52f,2);
            Group("Разломы • соседние совхозы");
            for(int i=0;i<64;i++)
            {
                V center=Circle(i*2*PI/64)*F(41,98)-V.up*F(14,34);
                for(int k=0;k<4;k++)
                {
                    V u=center+At(F(-9,9),F(-1.6f,1.6f),F(-9,9));
                    m.Bulb(u,At(F(8,17),F(2,6),F(6,12)),Pick(0xd6cbc1,0xe8dfc8),6,Grain,0);
                }
            }
            Group("Облачное море");
            for(int j=0;j<balloons.Length;j++) Aerostat(j);
        }
    }
}
