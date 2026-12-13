using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        const int Chassis=0x222328, Steelwork=0x424849, Alloy=0xa5aea5, Grime=0x523c32,
            Oxide=0x874428, RustPatch=0xb96534, Ivory=0xf8e6bd, Reflector=0xffdf85,
            FreightRed=0xbd3926, FreightYellow=0xedac3d, FreightGreen=0x326c60;
        const float FlatCenter=-11.175f,TankCenter=-20.35f,BoxCenter=-29.6f;
        const float TrackTop=.228f;

        // Axial mesh for wheels, tanks, tail lights and headlamp rings.
        void FreightLathe(V a, V b, float ra, float rb, int color, int n=12, int tile=Grain,
            float glow=0,bool caps=true)
        {
            V axis=(b-a).normalized;
            V right=V.Cross(Abs(axis.y)<.95f ? V.up : V.right,axis).normalized;
            V up=V.Cross(axis,right), u=right;
            for(int i=1;i<=n;i++)
            {
                float angle=i*2*PI/n;
                V v=right*Cos(angle)+up*Sin(angle);
                m.Face(a+u*ra,a+v*ra,b+v*rb,b+u*rb,color,tile,glow);
                if(caps)
                {
                    m.Triangle(a,a+v*ra,a+u*ra,color,tile,0,glow);
                    m.Triangle(b,b+u*rb,b+v*rb,color,tile,0,glow);
                }
                u=v;
            }
        }

        // Five-row painted stencils. The positive face of a locomotive reads left-to-right
        // along +Z and the platform-facing side reads along +X.
        static string FreightType(char c)
        {
            switch(c)
            {
                case 'А': return "010101111101101";
                case 'В': return "110101110101110";
                case 'Д': return "011011011111101";
                case 'Е': return "111100111100111";
                case 'Ж': return "1010110101011101010110101";
                case 'З': return "110001010001110";
                case 'И': return "1000110011101011100110001";
                case 'К': return "101101110101101";
                case 'Л': return "011011011011101";
                case 'М': return "1000111011101011000110001";
                case 'Н': return "101101111101101";
                case 'О': return "111101101101111";
                case 'П': return "111101101101101";
                case 'Р': return "111101111100100";
                case 'С': return "111100100100111";
                case 'Т': return "111010010010010";
                case 'У': return "101101111001110";
                case 'Ч': return "101101111001001";
                case 'Ш': return "1010110101101011010111111";
                case 'Ы': return "1000110001111011010111101";
                case 'Э': return "111001111001111";
                case 'Я': return "111101111011101";
                case '-': return "000000111000000";
                case '0': return "111101101101111";
                case '1': return "010110010010111";
                case '2': return "111001111100111";
                case '3': return "111001111001111";
                case '4': return "101101111001001";
                case '5': return "111100111001111";
                case '6': return "111100111101111";
                case '7': return "111001010010010";
                case '8': return "111101111101111";
                case '9': return "111101111001111";
                default: return "000000000000000";
            }
        }

        void FreightInk(V p, V right, string text, float width,int color=Ivory,float glow=.33f)
        {
            int count=-1;
            foreach(char letter in text) count+=1+FreightType(letter).Length/5;
            float unit=width/count;
            V topLeft=p+V.up*unit*2.50f-right*width*.5f;
            foreach(char ch in text)
            {
                string bits=FreightType(ch);
                int stride=bits.Length/5;
                for(int y=0;y<5;y++)
                for(int x=0;x<stride;x++)
                {
                    if(bits[y*stride+x]=='0') continue;
                    int start=x;
                    while(x+1<stride && bits[y*stride+x+1]=='1') ++x;
                    V q=topLeft+right*(start*unit)-V.up*(y*unit);
                    V v=V.down*(unit*1.01f),u=right*(unit*(x-start+1));
                    m.Face(q+v,q,q+u,q+u+v,color,Grain,glow);
                }
                topLeft+=right*((stride+1)*unit);
            }
        }

        void FreightStar(V p,V right,float r)
        {
            V outward=V.Cross(V.up,right);
            for(int k=0;k<2;k++)
            {
                float radius=r*(1-.18f*k);
                V hub=p+outward*.009f*k;
                for(int j=0;j<10;j++)
                {
                    float t=j*PI/5,u=(j+1)*PI/5;
                    V a=(V.up*Cos(t)+right*Sin(t))*(radius*(j%2==0?1:.47f));
                    V b=(V.up*Cos(u)+right*Sin(u))*(radius*(j%2==0?.47f:1));
                    m.Triangle(hub,hub+a,hub+b,k==0?FreightYellow:FreightRed,Grain,0,.46f);
                }
            }
        }

        void FreightScuffs(V center,float width,float height,int count,int side)
        {
            for(int i=0;i<count;i++)
            {
                float a=(i+1)*13.28f+center.x*3.73f;
                V point=center+At(Sin(a*4.7f)*width*.44f,Cos(a*.54f)*height*.37f,side*.008f);
                float thick=height*(.026f+.059f*Abs(Cos(a)));
                float length=width*(.028f+.067f*Abs(Sin(a)));
                V dir=V.right*length;
                m.Face(point,point+V.up*thick,point+dir+V.up*thick*.8f,point+dir,Oxide,Rough);
                m.Triangle(point+dir*.19f,point+dir*.29f+V.down*thick*1.69f,point+dir*.41f,RustPatch,Rough);
            }
        }

        // A visible flange sits just inside each rail. Centres of the tread bands follow
        // the same ±0.79 m as the two running rails in Station().
        void FreightBogie(float cx,bool locomotive)
        {
            int axles=locomotive?3:2;
            float spacing=locomotive?1.04f:1.27f;
            float length=(axles-1)*spacing+.61f;
            float radius=locomotive?.383f:.342f;
            float y=TrackTop+radius;
            m.Box(At(cx,.823f,0),At(length,.254f,1.57f),Chassis,Rough);
            for(int j=0;j<axles;j++)
            {
                float x=cx+(j-(axles-1)*.5f)*spacing;
                m.Box(At(x,y,0),At(.159f,.165f,1.68f),Steelwork);
                for(int s=-1;s<=1;s+=2)
                {
                    V dir=V.forward*s,p=At(x,y,0);
                    FreightLathe(p+dir*.698f,p+dir*.889f,radius,radius,0x73776f,12,Grain,0,false);
                    FreightLathe(p+dir*.665f,p+dir*.704f,radius+.043f,radius+.043f,Steelwork);
                    FreightLathe(p+dir*.887f,p+dir*.914f,radius,radius-.026f,Steelwork);
                    FreightLathe(p+dir*.915f,p+dir*.940f,radius-.053f,radius-.063f,Chassis);
                    m.Box(p+dir*.984f,At(.26f,.256f,.17f),Grime,Rough);
                    FreightLathe(p+dir*1.066f,p+dir*1.103f,.105f,.096f,Tin,8);
                    FreightLathe(p+dir*1.10f,p+dir*1.117f,.049f,.041f,Chassis,6);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float zSide=s*1.007f;
                m.Box(At(cx,.775f,zSide),At(length,.139f,.103f),Steelwork,Zinc);
                m.Box(At(cx,.722f,zSide),At(length-.032f,.044f,.14f),Grime);
                float reach=(axles-1)*spacing*.5f;
                for(int i=0;i<axles-1;i++)
                {
                    float x=cx-reach+(.5f+i)*spacing;
                    m.Beam(At(x-spacing*.48f,.627f,zSide),At(x-.13f,.418f,zSide),.071f,Steelwork);
                    m.Beam(At(x+spacing*.48f,.627f,zSide),At(x+.13f,.418f,zSide),.071f,Steelwork);
                    for(int j=0;j<4;j++)
                        m.Box(At(x,.422f+.074f*j,zSide),At(.345f,.047f,.149f),j==3?Tin:Steelwork);
                }
            }
        }

        void FreightFrame(float x,float length,int color,bool locomotive=false)
        {
            m.Box(At(x,.947f,0),At(length,.239f,2.298f),Chassis);
            m.Box(At(x,1.127f,0),At(length,.188f,2.624f),color,Rough);
            float overhang=locomotive?2.453f:1.536f;
            for(int s=-1;s<=1;s+=2)
            {
                FreightBogie(x+(length*.5f-overhang)*s,locomotive);
                V edge=At(x,.968f,1.223f*s);
                m.Box(edge,At(length,.158f,.103f),Steelwork);
                m.Box(edge+At(0,.084f,.089f*s),At(length,.045f,.055f),Tin);
                for(int i=0;i<8;i++)
                {
                    V patch=edge+At(length*(i/8f-.44f),0,.063f*s);
                    m.Box(patch,At(.117f,.143f,.036f),Grime);
                    m.Box(patch+V.forward*s*.025f,At(.043f,.045f,.03f),Alloy);
                }
                float end=x+s*length*.5f;
                m.Box(At(end,.87f,0),At(.095f,.264f,2.23f),Steelwork);
                m.Box(At(end+s*.157f,.865f,0),At(.344f,.185f,.216f),Chassis);
                m.Box(At(end+s*.309f,.866f,0),At(.125f,.234f,.371f),Grime,Rough);
                for(int j=-1;j<=1;j+=2)
                {
                    V a=At(end,.821f,.524f*j);
                    V b=a+At(.164f*s,-.265f,.068f*j);
                    m.Beam(a,b,.049f,Chassis);
                    m.Beam(b,b+At(.102f*s,.063f,.107f*j),.051f,Grime);
                }
            }
        }
    }
}
