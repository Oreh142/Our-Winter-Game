using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        void FreightCrate(V p,float size,string code)
        {
            Crate(p,size);
            float half=size*.5f;
            V plaque=p+At(0,half,-half-.06f);
            m.Box(plaque,At(size*.58f,size*.346f,.032f),Ivory,Rough);
            FreightInk(plaque+V.back*.025f,V.right,code,size*.47f,Chassis,.18f);
            for(int j=-1;j<=1;j+=2)
            {
                m.Box(p+At(j*size*.309f,size+.013f,0),At(.042f,.035f,size+.016f),Steelwork);
                m.Box(p+At(j*size*.309f,half,-half-.034f),At(.042f,size+.028f,.029f),Steelwork);
            }
        }

        void FreightDrum(V p,int color)
        {
            m.Ring(p,p+V.up*.915f,.326f,.326f,10,color,Rough);
            for(int j=0;j<4;j++)
            {
                V a=p+V.up*(.023f+j*.289f);
                m.Ring(a,a+V.up*.048f,.347f,.347f,10,j==2?Ivory:Grime,Grain,false);
            }
            m.Ring(p+At(.173f,.91f,0),p+At(.173f,.956f,0),.063f,.063f,7,Steelwork);
        }

        void FreightPlatform()
        {
            FreightFrame(FlatCenter,8.65f,0x844b31);
            V p=At(FlatCenter,1.281f,0);
            m.Box(p-V.up*.029f,At(8.61f,.082f,2.617f),0x88613d,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                V skirt=p+At(0,.191f,s*1.266f);
                m.Box(skirt,At(8.594f,.426f,.117f),0x986745,Timber);
                m.Box(skirt+V.up*.225f,At(8.608f,.056f,.138f),Steelwork);
                for(int j=-3;j<=3;j++)
                {
                    V stake=skirt+At(j*1.377f,0,s*.078f);
                    m.Box(stake,At(.119f,.536f,.076f),Grime,Rough);
                    m.Box(stake+V.forward*(s*.05f),At(.056f,.072f,.046f),Alloy);
                }
                FreightInk(skirt+At(2.064f,0,s*.074f),V.left*s,"017",.56f);
                m.Box(p+At(4.221f*s,.353f,0),At(.122f,.721f,2.601f),0x8f6140,Timber);
            }
            // A covered pallet at the far end is lashed to the deck. Leave the opposite
            // end low so the sky remains visible above the loading crew.
            V tarp=p+At(-2.849f,.059f,0);
            m.Box(tarp+V.up*.666f,At(2.34f,1.291f,1.986f),0x52634f,Rough);
            for(int s=-1;s<=1;s+=2)
            {
                V a=tarp+At(-1.17f,1.306f,s*.991f),b=tarp+At(1.17f,1.306f,s*.991f);
                V c=tarp+At(1.061f,1.745f,0),d=tarp+At(-1.053f,1.745f,0);
                m.Face(s<0?a:b,s<0?d:c,s<0?c:d,s<0?b:a,0x758058,Rough);
                V left=tarp+At(1.17f*s,1.306f,-.991f),right=left+V.forward*1.982f;
                m.Triangle(left,tarp+At(1.057f*s,1.745f,0),right,0x68704f,Rough);
                for(int i=-1;i<=1;i++)
                {
                    V hook=tarp+At(i*.935f,-.016f,1.149f*s);
                    V bend=tarp+At(i*.83f,1.319f,1.009f*s);
                    m.Beam(hook,bend,.041f,0xc39d6d);
                    m.Beam(bend,tarp+At(i*.821f,1.761f,0),.039f,0xc39d6d);
                }
            }
            for(int i=0;i<3;i++)
            {
                for(int j=-1;j<=1;j+=2)
                    FreightCrate(p+At(-.994f+i*1.113f,.065f,.549f*j),.988f,i==2?"17":"ПС");
            }
            FreightCrate(p+At(-.994f,1.11f,-.553f),.931f,"17");
            FreightCrate(p+At(-.994f,1.11f,.539f),.939f,"ТК");
            FreightCrate(p+At(.084f,1.11f,.542f),.917f,"017");
            for(int i=0;i<3;i++)
            for(int j=0;j<3;j++)
                FreightDrum(p+At(2.103f+.794f*i,.049f,(j-1)*.752f),i==j?LocoBlue:i==1?Oxide:FreightRed);
        }

        void FreightTanker()
        {
            FreightFrame(TankCenter,8.60f,0x59493d);
            V p=At(TankCenter,2.488f,0);
            int paint=0xd1bd8c;
            FreightLathe(p-V.right*3.43f,p+V.right*3.43f,1.162f,1.162f,paint,16,Rough,0,false);
            for(int s=-1;s<=1;s+=2)
            {
                V end=V.right*s, outwards=V.forward*s, right=V.left*s;
                FreightLathe(p+end*3.429f,p+end*3.806f,1.162f,.934f,paint,16,Grain,0,false);
                FreightLathe(p+end*3.805f,p+end*3.997f,.934f,.383f,paint,16);
                m.Box(p+At(2.676f*s,-1.051f,0),At(.736f,.391f,2.037f),Grime);
                for(int i=0;i<2;i++)
                {
                    float x=2.648f+.25f*i;
                    FreightLathe(p+end*x,p+end*(x+.091f),1.189f,1.189f,
                        i==1?Oxide:Steelwork,16,Grain,0,false);
                }
                V flank=p+outwards*1.163f;
                m.Box(flank,At(6.815f,.336f,.051f),LocoShadow);
                V plate=flank+right*1.331f+outwards*.044f;
                m.Box(plate,At(1.786f,.738f,.084f),Grime);
                m.Box(plate+outwards*.039f,At(1.68f,.652f,.055f),0xebe0b8);
                FreightInk(plate+outwards*.072f,right,"МОЛОКО",1.438f,0x393d38,.11f);
                FreightScuffs(flank+At(.932f*s,.236f,0),1.6f,.089f,8,s);
                FreightScuffs(flank+At(0,-.223f,0),4.89f,.091f,13,s);
                // Inspection ladder on both sides of the cylindrical shell.
                for(int j=-1;j<=1;j+=2)
                {
                    V a=p+At(j*.32f,-1.234f,1.287f*s),b=a+V.up*1.659f;
                    V c=p+At(j*.32f,1.293f,.546f*s);
                    m.Beam(a,b,.056f,Steelwork);
                    m.Beam(b,c,.056f,Steelwork);
                }
                for(int j=0;j<=6;j++)
                    m.Box(p+At(0,-1.093f+.248f*j,1.287f*s),At(.642f,.048f,.069f),Tin);
                for(int j=1;j<=3;j++)
                    m.Box(p+At(0,.435f+.211f*j,(1.296f-.182f*j)*s),At(.642f,.045f,.063f),Steelwork);
                for(int j=-1;j<=1;j+=2)
                    m.Box(p+At(j*1.098f,1.486f,.493f*s),At(.061f,.532f,.057f),Steelwork);
                m.Box(p+At(0,1.733f,.493f*s),At(2.252f,.065f,.057f),Steelwork);
                V emblem=flank-right*1.187f+outwards*.034f;
                m.Box(emblem,At(.97f,.549f,.049f),0xb8884e);
                FreightInk(emblem+outwards*.031f,right,"21",.552f,Chassis);
            }
            m.Box(p+V.up*1.188f,At(2.276f,.123f,1.142f),Steelwork,Zinc);
            m.Ring(p+V.up*1.235f,p+V.up*1.539f,.42f,.39f,10,0x98825d);
            m.Ring(p+V.up*1.538f,p+V.up*1.655f,.455f,.455f,10,Oxide);
        }

        void FreightBoxcar()
        {
            FreightFrame(BoxCenter,8.7f,Oxide);
            V p=At(BoxCenter,1.252f,0);
            m.Box(p+V.up*1.206f,At(8.538f,2.429f,2.301f),0x603322,Timber);
            for(int s=-1;s<=1;s+=2)
            {
                V side=p+V.forward*1.187f*s, right=V.left*s, outwards=V.forward*s;
                for(int j=-1;j<=1;j+=2)
                {
                    V panel=side+At(2.918f*j,1.215f,0);
                    m.Box(panel,At(2.721f,2.338f,.093f),0x9a4930,Timber);
                    m.Beam(panel+At(-1.331f*j,-1.063f,.115f*s),
                        panel+At(1.315f*j,1.049f,.115f*s),.122f,Grime);
                    FreightScuffs(panel+At(0,-.807f,.062f*s),2.359f,.523f,11,s);
                    for(int k=-1;k<=1;k+=2)
                        m.Box(panel+At(1.316f*k,0,.104f*s),At(.106f,2.411f,.113f),Grime);
                    V patch=panel+outwards*.193f;
                    m.Box(patch,At(1.643f,.596f,.057f),0x6c3926);
                    FreightInk(patch+outwards*.035f,right,j==-1?"73-211":"ПОЧТА",1.371f);
                }
                V door=side+V.up*1.21f;
                m.Box(door,At(3.127f,2.352f,.128f),0x342a25);
                m.Box(door+right*.227f+outwards*.105f,At(2.622f,2.283f,.126f),0x7c3e2c,Zinc);
                for(int j=-2;j<=2;j++)
                    m.Box(door+right*(.228f+j*.586f)+outwards*.188f,At(.081f,2.162f,.055f),Grime);
                for(int j=-1;j<=1;j+=2)
                    m.Box(door+At(0,1.112f*j,.143f*s),At(3.64f,.085f,.132f),Steelwork);
                m.Box(door-right*.939f+outwards*.226f,At(.063f,.351f,.053f),Alloy);
                m.Box(door-right*1.275f+outwards*.097f,At(.166f,1.729f,.045f),0x6f5533,Timber);
                m.Box(door-right*1.352f+outwards*.139f,At(.032f,1.717f,.026f),FreightYellow,Grain,.89f);
                m.Box(door+At(0,1.201f,.077f*s),At(8.609f,.125f,.195f),Grime);
                V a=p+At(-4.331f,2.486f,s*1.363f), b=a+V.right*8.662f;
                V d=p+At(-4.331f,2.767f,0),c=d+V.right*8.662f;
                m.Face(s<0?a:b,s<0?d:c,s<0?c:d,s<0?b:a,0x634c42,Zinc);
                for(int j=0;j<9;j++)
                    m.Beam(a+V.right*(j*1.081f),d+V.right*(j*1.081f),.056f,Steelwork);
                m.Box(p+At(4.238f*s,1.197f,0),At(.159f,2.454f,2.576f),0x793f31,Timber);
                m.Triangle(p+At(4.30f*s,2.401f,-1.332f),p+At(4.30f*s,2.777f,0),
                    p+At(4.30f*s,2.401f,1.332f),0x793f31,Timber);
                V lamp=p+At(-4.338f,.517f,s*1.026f);
                m.Box(lamp,At(.192f,.349f,.268f),Steelwork);
                FreightLathe(lamp+V.left*.096f,lamp+V.left*.156f,.101f,.082f,FreightRed,8,Grain,1);
            }
        }
    }
}
