using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        // Painted railway lettering uses solid horizontal spans instead of a separate font material.
        static string Stencil(char c)
        {
            switch(c)
            {
                case 'В': return "111101101110101101111";
                case 'О': return "111101101101101101111";
                case 'Д': return "011011101101101111101";
                case 'А': return "010101101111101101101";
                case 'С': return "111100100100100100111";
                case 'Т': return "111010010010010010010";
                case 'Ы': return "10001100011000111101101011010111101";
                case 'П': return "111101101101101101101";
                case 'Ч': return "101101101111001001001";
                case 'З': return "110001001010001001110";
                case 'Я': return "111101101111011101101";
                case 'Ь': return "100100100111101101111";
                case '1': return "010110010010010010111";
                case '7': return "111001010010100100100";
                case '→': return "00000000100000111111000010001000000";
                case '←': return "00000001000100011111010000010000000";
                default: return "000000000000000000000";
            }
        }

        void Label(V center,string caption,float width,int color=White,float glow=.35f)
        {
            int cells=-1;
            foreach(char ch in caption) cells+=1+Stencil(ch).Length/7;
            float px=width/cells;
            V left=center+At(-width*.5f,px*3.55f,0);
            foreach(char ch in caption)
            {
                string bits=Stencil(ch);
                int w=bits.Length/7;
                for(int y=0;y<7;y++)
                for(int x=0;x<w;x++)
                {
                    if(bits[x+y*w]!='1') continue;
                    int x0=x;
                    while(x+1<w && bits[x+1+y*w]=='1') x++;
                    V p=left+At(px*x0,-px*y,0);
                    V r=V.right*(px*(x-x0+1)), b=V.down*(px*1.01f);
                    m.Face(p+b,p,p+r,p+r+b,color,Grain,glow);
                }
                left+=V.right*(px*(w+1));
            }
        }

        void Gable(V p,float w,float depth,float h,float rise,int wall,int roof,bool finish=true)
        {
            m.Box(p+V.up*(h*.5f),At(w,h,depth),wall,Timber);
            V ridge=p+V.up*(h+rise);
            V side=V.right*(w*.5f), front=V.back*(depth*.5f);
            V eave=p+V.up*h;
            m.Triangle(eave-side+front,ridge+front,eave+side+front,wall,Timber);
            m.Triangle(eave+side-front,ridge-front,eave-side-front,wall,Timber);
            V halfSpan=V.right*(w*.5f+.33f);
            V g=front+V.back*.42f;
            V high=ridge+V.up*.12f, low=eave-V.up*.10f;
            m.Face(low-halfSpan-g,high-g,high+g,low-halfSpan+g,roof,Zinc);
            m.Face(low+halfSpan+g,high+g,high-g,low+halfSpan-g,roof,Zinc);
            if(!finish) return;
            m.Beam(high+g,high-g,.125f,Bark);
            for(int s=-1;s<=1;s+=2)
            {
                V corner=low+s*halfSpan;
                m.Beam(corner+g,corner-g,.125f,Bark);
                m.Beam(corner+g,high+g,.14f,White,Timber);
                m.Beam(corner-g,high-g,.14f,White,Timber);
                m.Beam(corner+g+V.up*.16f,high+g+V.up*.16f,.07f,Teal);
                for(int k=0;k<11;k++)
                {
                    V a=V.Lerp(corner,high,(k+.08f)/11)+g;
                    V b=V.Lerp(corner,high,(k+.92f)/11)+g;
                    m.Triangle(a,(a+b)*.5f-V.up*.23f,b,White);
                }
            }
        }

        // Local +z points into the wall. Windows are recesses edged with carved wooden frames.
        void Window(V p,float yaw,bool light)
        {
            Quaternion q=Quaternion.Euler(0,yaw,0);
            void W(float x,float y,float z,float width,float height,float depth,int c,float emission=0)
            {
                m.Block(p+q*At(x,y,z),q*V.right*(width*.5f),V.up*(height*.5f),q*V.forward*(depth*.5f),
                    c,Grain,emission);
            }
            W(0,0,0,1.21f,1.56f,.08f,Coal);
            W(0,0,-.057f,.9f,1.23f,.06f,light?Lamp:0x537780,light?.90f:.14f);
            W(0,0,-.10f,.045f,1.30f,.06f,Bark);
            W(0,.20f,-.11f,.96f,.055f,.06f,Bark);
            for(int s=-1;s<2;s+=2)
            {
                W(.55f*s,.015f,-.085f,.17f,1.43f,.13f,Teal);
                W(.47f*s,.04f,-.13f,.06f,1.37f,.12f,White);
                W(.58f*s,.02f,-.15f,.04f,.92f,.035f,White);
                W(.55f*s,.53f,-.15f,.12f,.11f,.07f,White);
            }
            W(0,.72f,-.12f,1.42f,.20f,.17f,White);
            W(0,.87f,-.12f,1.48f,.083f,.24f,Teal);
            W(0,-.70f,-.12f,1.40f,.13f,.36f,White);
            W(0,-.83f,-.07f,1.13f,.14f,.15f,Teal);
            for(int i=-2;i<=2;i++) W(i*.23f,.71f,-.22f,.10f,.075f,.035f,Teal);
        }

        void House()
        {
            V p=At(8.5f,0,4);
            Shade(8.7f,2.4f,5.8f,5.4f,.56f);
            Solid("Изба",p+V.up*1.88f,At(6,3.76f,6));
            Solid("Крыльцо",At(8.5f,.22f,.32f),At(2.40f,.44f,1.46f));
            Gable(p,6,6,3.37f,1.92f,0xbd8553,Red);
            m.Box(p+V.up*.23f,At(6.08f,.46f,6.08f),0x60574e,Rock);
            m.Box(p+V.up*.48f,At(6.16f,.095f,6.16f),0x604029,Timber);
            m.Box(p+V.up*3.22f,At(6.24f,.27f,6.24f),0x603c29,Timber);
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-3:3,z=i<2?-3:3;
                m.Box(p+At(x,1.84f,z),At(.22f,2.82f,.22f),Teal,Timber);
                for(int k=0;k<11;k++)
                    m.Box(p+At(x,.59f+k*.24f,z),k%2==0?At(.33f,.19f,.26f):At(.26f,.19f,.33f),
                        k%2==0?0xdeb477:0x9e6a43,Rock);
            }
            for(int n=-1;n<=1;n+=2)
            {
                Window(p+At(n*1.92f,1.81f,-3.03f),0,n<0);
                Window(p+At(n*1.53f,1.81f,3.03f),180,true);
                for(int i=-1;i<=1;i++)
                    Window(p+At(n*3.03f,1.81f,i*1.87f),-n*90,i!=1);
            }
            m.Box(p+At(0,4.05f,-3.04f),At(.89f,1,.11f),Teal);
            m.Box(p+At(0,4.05f,-3.11f),At(.70f,.84f,.10f),White);
            m.Box(p+At(0,4.05f,-3.17f),At(.54f,.64f,.08f),0x3d5259);
            m.Box(p+At(0,4.05f,-3.22f),At(.06f,.68f,.06f),White);
            m.Box(p+At(0,4.12f,-3.22f),At(.56f,.06f,.06f),White);
            m.Box(p+At(1.55f,4.67f,1.48f),At(.65f,2.98f,.65f),0xb56d50,Shingle);
            m.Box(p+At(1.55f,6.14f,1.48f),At(.86f,.24f,.86f),Bark);
            m.Box(p+At(1.55f,6.39f,1.48f),At(.51f,.30f,.51f),Coal);
            m.Box(p+At(1.55f,6.60f,1.48f),At(.82f,.12f,.82f),Tin);
            // Entrance and lamp.
            m.Box(At(8.5f,1.56f,.96f),At(1.38f,2.33f,.18f),White);
            m.Box(At(8.5f,1.54f,.82f),At(1.14f,2.14f,.11f),Teal,Timber);
            m.Box(At(8.15f,1.43f,.69f),At(.12f,.09f,.17f),Gold);
            for(int i=0;i<3;i++)
            {
                m.Box(At(8.5f,.073f+i*.148f,-.36f+i*.36f),At(2.6f,.148f,.42f),Bark,Timber);
                m.Box(At(8.5f,.159f+i*.148f,-.36f+i*.36f),At(2.64f,.047f,.44f),0x9c7041,Timber);
            }
            m.Box(At(8.5f,.36f,.69f),At(2.58f,.17f,.62f),0x916446,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(8.5f+s*1.12f,1.45f,-.04f),At(.14f,2.79f,.14f),Teal,Timber);
                m.Beam(At(8.5f+s*1.12f,2.11f,-.04f),At(8.5f+s*.5f,2.75f,-.04f),.085f,White);
            }
            m.Face(At(7,2.71f,-.48f),At(7,3.16f,1.05f),At(10,3.16f,1.05f),At(10,2.71f,-.48f),Red,Zinc);
            m.Box(At(8.5f,2.68f,-.47f),At(3,.14f,.13f),White);
            Lantern(At(8.5f,2.43f,-.15f));
            m.Box(At(7.55f,2.26f,.93f),At(.45f,.41f,.11f),Teal);
            Label(At(7.55f,2.26f,.865f),"17",.31f);
            // Clothes line by the side of the house.
            V pole=At(13.05f,2.5f,10.6f);
            m.Beam(pole,At(pole.x,0,pole.z),.115f,Bark,Timber);
            V peg=At(7.2f,2.6f,7.12f);
            Wire(peg,pole,.27f,.023f);
            for(int j=0;j<4;j++)
            {
                float t=.14f+j*.17f;
                V a=V.Lerp(peg,pole,t)-V.up*(1.08f*t*(1-t));
                float u=t+.132f;
                V b=V.Lerp(peg,pole,u)-V.up*(1.08f*u*(1-u));
                V flap=At(-.25f,j==1?-.82f:-1.26f,.22f);
                m.Face(a+flap,a,b,b+flap,j==1?Red:j==2?0x74a5a7:White,Grain,0,180);
            }
        }

        void Lantern(V p)
        {
            m.Ring(p-V.up*.11f,p+V.up*.14f,.09f,.14f,6,Lamp,Grain,true,0,1);
            m.Ring(p+V.up*.14f,p+V.up*.25f,.23f,.066f,7,Coal);
            m.Ring(p-V.up*.17f,p-V.up*.11f,.12f,.12f,7,Coal);
        }

        void Well()
        {
            V p=At(-5,0,2);
            well=Solid("Well",p+V.up*1.25f,At(1.75f,2.5f,1.75f));
            Shade(-4.75f,1.3f,1.96f,1.9f,.6f);
            for(int j=0;j<4;j++)
            {
                V center=p+V.up*(j*.23f+.115f);
                for(int i=0;i<12;i++)
                {
                    float a=(i+(j%2)*.5f)*PI/6;
                    m.Block(center+Circle(a)*.71f,Circle(a+PI/2)*.196f,V.up*.116f,Circle(a)*.102f,
                        Pick(0x939582,0x817d70),Rock);
                }
            }
            m.Ring(p+V.up*.62f,p+V.up*.65f,.66f,.66f,12,0x386872,Grain,true,0,.36f);
            for(int i=-1;i<=1;i+=2)
            {
                m.Box(p+At(i*.82f,1.14f,0),At(.16f,2.35f,.23f),Bark,Timber);
                m.Box(p+At(i*.82f,.99f,0),At(.24f,.19f,.29f),Teal);
                m.Beam(p+At(i*.82f,1.78f,0),p+At(i*.82f,2.13f,.64f),.1f,Bark);
                m.Beam(p+At(i*.82f,1.78f,0),p+At(i*.82f,2.13f,-.64f),.1f,Bark);
            }
            m.Box(p+At(0,1.57f,0),At(2.27f,.12f,.12f),Coal);
            m.Box(p+At(0,1.57f,0),At(1.24f,.24f,.24f),0x996435,Timber);
            m.Box(p+At(-.15f,1.57f,0),At(.32f,.28f,.28f),0xcfaa65,Zinc);
            m.Box(p+At(1.12f,1.40f,0),At(.07f,.4f,.08f),Coal);
            m.Box(p+At(1.26f,1.21f,0),At(.32f,.092f,.09f),0xab6536);
            m.Beam(p+At(-.15f,1.54f,-.12f),p+At(-.15f,1.08f,-.12f),.036f,White);
            m.Ring(p+At(-.15f,.86f,-.12f),p+At(-.15f,1.19f,-.12f),.145f,.192f,8,Tin,Zinc,false);
            m.Ring(p+At(-.15f,1.16f,-.12f),p+At(-.15f,1.19f,-.12f),.203f,.203f,8,White,Grain,false);
            m.Ring(p+At(-.15f,1.09f,-.12f),p+At(-.15f,1.10f,-.12f),.175f,.177f,8,0x5f9da7,Grain,true,0,.5f);
            V ridge=p+V.up*2.72f, eave=p+V.up*2.18f;
            for(int i=-1;i<=1;i+=2)
            {
                V a=eave+At(-1.16f,0,i*.96f),b=eave+At(1.16f,0,i*.96f);
                V c=ridge+At(1.16f,0,0),d=ridge+At(-1.16f,0,0);
                m.Face(i==1?b:a,i==1?c:d,i==1?d:c,i==1?a:b,Teal,Shingle);
                m.Beam(a,b,.114f,Bark);
                m.Beam(a,d,.115f,White);
                m.Beam(b,c,.115f,White);
            }
            m.Beam(ridge+V.left*1.19f,ridge+V.right*1.19f,.13f,Bark);
            m.Box(p+At(0,2.09f,-1),At(1.14f,.49f,.09f),Teal);
            Label(p+At(0,2.09f,-1.055f),"ВОДА",.87f,White,.67f);
            Lantern(p+At(.86f,1.87f,-.80f));
        }
    }
}
