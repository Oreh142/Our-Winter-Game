using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        void Tree(V p,float h,bool birch)
        {
            Shade(p.x+.55f,p.z-1.72f,2.45f,3.86f,.37f);
            Shade(p.x,p.z,.63f,.73f,.49f);
            float r=h*.031f;
            V middle=p+At(F(-.32f,.32f),h*.53f,F(-.32f,.32f));
            V tip=p+At(F(-.55f,.55f),h,F(-.55f,.55f));
            if(birch)
            {
                m.Ring(p,middle,r,r*.63f,6,0xe4dfc7,Birch,false);
                m.Ring(middle,tip,r*.63f,.04f,5,White,Birch,false);
                for(int i=0;i<7;i++)
                {
                    V axis=Circle(2.4f*i+F(-.53f,.53f));
                    V branch=V.Lerp(p,tip,.36f+.075f*i);
                    V outer=branch+axis*F(.127f,.25f)*h+V.up*F(.45f,1.36f);
                    m.Beam(branch,outer,.09f,i<3?Coal:0xcfc9b1,Birch);
                    float d=h*F(.138f,.225f);
                    int color=i<3?Pick(0x747d40,0x657334):Pick(0x9fa336,0x938d42);
                    m.Bulb(outer,At(d,d*1.34f,d),color,5,Leaf,170);
                    if(i%2==0)
                    {
                        V q=outer+axis*d*.5f;
                        m.Bulb(q-V.up*d*.77f,At(d*.56f,d*.97f,d*.56f),0x6d7637,5,Leaf,210);
                    }
                }
                m.Bulb(tip,At(h*.16f,h*.22f,h*.15f),Pick(0xb2ac49,0x9b9e46),5,Leaf);
            }
            else
            {
                m.Ring(p,p+V.up*h*.54f,r,r*.45f,6,Bark,Timber,false);
                for(int i=0;i<4;i++)
                {
                    V baseRing=p+V.up*(.19f+i*.172f)*h;
                    float w=(.255f-i*.044f)*h;
                    m.Ring(baseRing,baseRing+V.up*(.40f-.025f*i)*h,w,.016f,7,
                        i==0?Pine:Pick(0x4d6545,0x4b654b),Leaf,false,84);
                    for(int n=0;n<7;n++)
                        m.Triangle(baseRing,baseRing+Circle((n+1)*2*PI/7)*w,baseRing+Circle(n*2*PI/7)*w,0x394d3f,Leaf,70);
                }
            }
            Solid("Лесополоса",p+V.up*1.5f,At(r*1.73f,3,r*1.73f));
        }

        void Fence(V a,V b)
        {
            V right=(b-a).normalized;
            float length=(b-a).magnitude;
            int count=RoundToInt(length/2.18f);
            V prev=a;
            for(int i=0;i<=count;i++)
            {
                V post=V.Lerp(a,b,(float)i/count);
                V lean=right*F(-.12f,.12f);
                float h=F(.97f,1.32f);
                m.Beam(post,post+lean+V.up*h,.148f,Bark,Timber);
                m.Beam(post+lean+V.up*(h-.14f),post+lean+V.up*h,.153f,White);
                Shade(post.x,post.z,.44f,.58f,.4f);
                if(i>0)
                {
                    m.Beam(prev+V.up*F(.72f,.84f),post+V.up*F(.7f,.91f),.126f,0x927054,Timber,.096f);
                    m.Beam(prev+V.up*F(.32f,.47f),post+V.up*F(.32f,.42f),.123f,0x795837,Timber,.083f);
                }
                prev=post;
            }
            Solid("Плетень",(a+b)*.5f+V.up*.53f,At(length,1.06f,.21f),-Atan2(right.z,right.x)*Rad2Deg);
        }

        void Windmill()
        {
            V p=At(-17.7f,0,13.8f);
            Solid("Мельница",p+V.up*2.7f,At(3.73f,5.4f,3.73f));
            Shade(p.x+.45f,p.z-1.9f,3.36f,4.66f,.53f);
            m.Ring(p,p+V.up*.76f,2.39f,2.25f,8,0x7b6b56,Rock);
            m.Ring(p+V.up*.76f,p+V.up*6.54f,2.25f,1.32f,8,0xb69366,Timber);
            m.Ring(p+V.up*6.40f,p+V.up*6.64f,1.55f,1.55f,8,Bark);
            m.Ring(p+V.up*6.64f,p+V.up*8.31f,1.58f,.16f,8,Red,Shingle);
            m.Box(p+At(0,1.19f,-2.1f),At(1.35f,2.34f,.26f),Bark,Timber);
            m.Box(p+At(.30f,1.05f,-2.28f),At(.14f,.15f,.15f),Gold);
            m.Box(p+At(0,5.70f,-2.07f),At(.47f,.47f,1.98f),Coal);
            for(int i=0;i<4;i++)
            {
                float a=PI*i*.5f+PI*.25f;
                V u=Circle(a);
                m.Box(p+u*1.41f+V.up*4.28f,At(.79f,.95f,.80f),Coal);
                m.Box(p+u*1.48f+V.up*4.28f,At(.71f,.82f,.76f),Lamp,Grain,.83f);
            }
            Group("Мельница");
            m.Box(V.zero,At(.63f,.63f,.32f),Bark);
            m.Box(V.back*.19f,At(.35f,.35f,.16f),Gold);
            for(int i=0;i<4;i++)
            {
                float a=PI*i*.5f;
                V r=At(Cos(a),Sin(a),0),up=At(-Sin(a),Cos(a),0);
                m.Beam(V.zero,r*4.65f,.142f,Bark);
                m.Beam(r*.98f+up*.36f,r*4.62f+up*.83f,.091f,Bark);
                for(int j=0;j<13;j++)
                {
                    V q=r*(.98f+j*.29f);
                    float height=.38f+j*.04f;
                    m.Beam(q,q+up*height,.122f,0xad7747);
                    m.Face(q+V.forward*.034f,q+up*height+V.forward*.034f,q+up*height+r*.262f+V.forward*.034f,
                        q+r*.262f+V.forward*.034f,j>10?Red:White,Grain);
                }
            }
            wheel=Group("Крылья");
            wheel.localPosition=p+At(0,5.70f,-3.03f);
        }

        void MeadowTuft(V p,float h)
        {
            int tint=Pick(Pick(0x8c9339,0xbba94d),Pick(0x73823f,0x958734));
            V q=At(F(-.10f,.10f),0,F(-.10f,.10f));
            for(int j=0;j<4;j++)
            {
                V axis=Circle(j*1.78f+q.x);
                V center=p+axis*F(.01f,.14f);
                V a=Circle(j*1.78f+PI*.5f)*h*F(.09f,.21f);
                V b=axis*F(.01f,.13f)+V.up*h*F(.46f,1.23f);
                m.Triangle(center-a,center+b+q,center+a,tint,Leaf,110);
            }
        }

        void Poppy(V p)
        {
            V q=p+At(F(-.20f,.2f),F(.24f,.59f),F(-.20f,.20f));
            m.Beam(p,q,.018f,0x656d31);
            int rgb=Pick(0xe46027,0xdc341b);
            for(int i=0;i<5;i++)
            {
                V next=q+Circle((i+1)*2*PI/5)*.085f+V.up*.044f;
                m.Triangle(q,q+Circle(i*2*PI/5)*.085f+V.up*.042f,next,rgb,Grain,0,.45f);
            }
        }

        void Hedges()
        {
            Fence(At(-13,0,3.5f),At(-13.9f,0,11.35f));
            Fence(At(13.8f,0,4.1f),At(13.63f,0,11.85f));
            Fence(At(-12,0,14.2f),At(-6,0,14.2f));
            Fence(At(1.86f,0,14.22f),At(5.72f,0,14.22f));
            Fence(At(10,0,14.25f),At(14.24f,0,14.25f));
            Fence(At(14,0,-3.4f),At(15,0,-11));
            Fence(At(-14.67f,0,-3.72f),At(-14.42f,0,-10));
            Fence(At(-12.54f,0,-24.7f),At(-4.18f,0,-24.78f));
            Fence(At(3.93f,0,-24.71f),At(12.61f,0,-24.81f));
            for(int i=0;i<12;i++)
            {
                float angle=i*PI/6;
                Fence(Circle(angle-.145f)*30.5f,Circle(angle+.145f)*30.5f);
            }
        }

        void PowerLines()
        {
            V[] poles={ At(-18,0,-22), At(-15.8f,0,-6.75f), At(-13.65f,0,4.15f),
                At(-13,0,15), At(14.63f,0,14.9f), At(15.35f,0,2.07f), At(16.23f,0,-13.21f) };
            for(int i=0;i<poles.Length;i++)
            {
                V p=poles[i];
                m.Beam(p,p+V.up*6.83f,.17f,0x675038,Timber);
                m.Beam(p,p+V.up*1.1f,.196f,White);
                Solid("Столб",p+V.up*2.88f,At(.23f,5.76f,.23f));
                m.Box(p+V.up*6.24f,At(2.24f,.17f,.16f),Bark);
                for(int j=-1;j<=1;j++)
                {
                    V r=At(j*.84f,j==0?6.87f:6.37f,0);
                    m.Ring(p+r,p+r+V.up*.16f,.088f,.088f,6,White);
                    if(i>0 && i!=4) Wire(p+r+V.up*.12f,poles[i-1]+r+V.up*.12f,.86f);
                }
            }
            Wire(poles[5]+At(-.84f,6.49f,0),At(11.44f,3.35f,2.52f),.64f);
            // Signal flag above the weigh house.
            V post=At(12.88f,0,15.55f);
            m.Beam(post,post+V.up*6.22f,.092f,Coal);
            V origin=post+V.up*6.14f;
            for(int i=0;i<7;i++)
            {
                V a=origin+At(i*.32f,-.03f*i,Sin(i*1.50f)*.16f);
                V b=origin+At((i+1)*.32f,-.03f*(i+1),Sin((i+1)*1.5f)*.16f);
                m.Face(a-V.up*1.20f,a,b,b-V.up*1.20f,i==1?Gold:Red,Rough,.12f,250);
            }
        }

        // A break in the tree belt and a resting place facing the railway across the cloud sea.
        void Lookout()
        {
            var p=At(22.6f,0,11.6f);
            for(int i=-5;i<=5;i++)m.Box(p+At(i*.36f,.011f,0),At(.348f,.072f,3.4f),i%3==0?0x876240:0x947251,Timber);
            var bench=p+At(-.49f,.47f,-.82f);
            for(int i=-1;i<=1;i++)m.Box(bench+V.forward*(i*.162f),At(2.62f,.082f,.15f),Teal,Timber);
            for(int k=0;k<2;k++)m.Box(bench+At(0,.255f+k*.19f,-.27f),At(2.62f,.167f,.08f),Teal,Timber);
            foreach(int side in new[]{-1,1}){
                var point=bench+V.right*side;
                m.Box(point+At(0,-.24f,.146f),At(.109f,.46f,.09f),Coal);
                m.Box(point+At(0,.01f,-.208f),At(.109f,.97f,.088f),Coal);
            }
            lookoutBench=Solid("Скамья",bench,At(2.63f,.97f,.54f));
            var lamp=p+At(1.7f,0,1.52f);
            m.Beam(lamp,lamp+V.up*2.65f,.11f,Coal);
            m.Beam(lamp+V.up*2.62f,lamp+At(-.52f,2.62f,0),.087f,Coal);
            m.Beam(lamp+V.up*2.22f,lamp+At(-.38f,2.62f,0),.075f,Coal);
            var glow=lamp+At(-.52f,2.36f,0);
            m.Ring(glow+V.up*.11f,glow+V.up*.28f,.284f,.07f,8,Teal);
            m.Bulb(glow,At(.112f,.172f,.112f),Lamp,7,Grain,0);
            Solid("Светильник",lamp+V.up*1.32f,At(.16f,2.64f,.16f));
            Shade(p.x,p.z,3.6f,2.78f);
            Group("Смотровая площадка");
        }

        void Outskirts()
        {
            Lookout();
            Windmill();
            PowerLines();
            Hedges();
            Group("Межи и провода");
            for(int i=0;i<4;i++)
            {
                for(int j=0;j<23;j++)
                {
                    float a=F(0,PI*.5f)+i*PI*.5f;
                    V p=Circle(a)*F(21.75f,29.60f);
                    // Keep a clear view across the southern lip for takeoffs and returning riders.
                    if(ReservedForTransport(p,2.32f))continue;
                    if(p.x>16 && p.z>=8 && p.z<18)continue;
                    if(Abs(p.z-20.7f)<4.56f || p.z>14 && Abs(p.x)<15 || (p-At(-17.7f,0,13.8f)).sqrMagnitude<12) continue;
                    Tree(p,F(4.13f,8.63f),j%4!=1);
                }
                for(int j=0;j<20;j++)
                {
                    V p=Circle(F(0,PI*.5f)+i*PI*.5f)*F(22,29.6f);
                    if(ReservedForTransport(p,1.2f))continue;
                    if(p.x>16&&p.z>8&&p.z<18)continue;
                    if(Abs(p.z-20.7f)<3 || p.z>14&&Abs(p.x)<15) continue;
                    float r=F(.33f,.90f);
                    Shade(p.x,p.z,r*1.7f,r*1.6f);
                    m.Bulb(p,At(r,r*F(.7f,1.4f),r),Pick(0x68733e,0x717a44),6,Leaf);
                }
                Group("Берёзовая роща "+i);
            }
            Tree(At(-13.97f,0,6.17f),7.6f,true);
            Tree(At(-15.72f,0,8.05f),5.55f,true);
            Tree(At(14.02f,0,.85f),8.17f,true);
            Tree(At(14.10f,0,12.22f),6.20f,true);
            for(int i=0;i<4200;i++)
            {
                V p=Circle(F(0,PI*2))*Sqrt(F(0,31.75f*31.75f));
                if(ReservedForTransport(p,.30f))continue;
                if(Abs(p.x-22.6f)<2.15f&&Abs(p.z-11.6f)<1.84f)continue;
                if(p.z>15&&p.z<22.8f || p.x>5.35f&&p.x<11.64f&&p.z>.82f&&p.z<7.14f) continue;
                bool managed=Abs(p.x)<12.05f&&p.z>-10&&p.z<13.5f;
                float verge=Abs(p.x+2.9f-.65f*Sin(p.z*.45f)-Max(0,p.z-11)*.43f);
                if(managed && (verge<1.09f||random.Next(4)!=1)) continue;
                MeadowTuft(p,managed?F(.08f,.18f):F(.16f,.54f));
                if(!managed && i%30==0)
                    for(int k=0;k<4;k++) Poppy(p+Circle(k*1.78f)*F(.18f,.63f));
            }
            // Clover clutches on the paths lead the eye to the two interaction points.
            for(int i=0;i<82;i++)
            {
                V p=(i%2==0?At(-5,0,2):At(8.5f,0,4))+Circle(F(0,2*PI))*(i%2==0?F(1.04f,1.53f):F(3.06f,3.48f));
                if(p.z<.9f && p.x>0) continue;
                MeadowTuft(p,.25f);
                if(i%5==0) Poppy(p);
            }
            Group("Лесная опушка и луговая трава");
        }
    }
}
