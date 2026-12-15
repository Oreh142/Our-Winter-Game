using System;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    /// <summary>Four-door survey saloon. Root is the wheel contact plane, nose along local +Z.</summary>
    public sealed partial class SkyMotor : IDisposable
    {
        const int Black=0x191b21, Rubber=0x25272b, Steel=0x55595a, Chrome=0xbec7ba,
            Bone=0xe7d8ab,
            Old=0x92472a, Rust=0xc67239, Primer=0x69332a, Glass=0x26404d, Tint=0x49606a,
            Signal=0xfc6328, Orange=0xffae38, Red=0xec3521, Glow=0xffeb95;
        readonly int Body,BodyLight,BodyShade,Cool;
        readonly int paint,roof,trim,neon,spoiler,lights,rims,decal;
        public uint Fittings {get;}
        bool OpenTop=>roof==2;
        readonly SkyMotorParts kit;
        readonly SteeringRig column;
        CountryMesh m=>kit.Draw;
        public Transform Root=>kit.Root;
        readonly Transform body, rack, bumper, pennant;
        readonly Transform[] wheels=new Transform[4], rotors=new Transform[4], jets=new Transform[2];
        float roll,rotorAngle,lastTime=-1;

        public SkyMotor(Transform parent,uint fittings=0)
        {
            Fittings=fittings;
            paint=CarParts.Choice(fittings,CarParts.Paint);
            roof=CarParts.Choice(fittings,CarParts.Roof);
            trim=CarParts.Choice(fittings,CarParts.Trim);
            neon=CarParts.Choice(fittings,CarParts.Neon);
            spoiler=CarParts.Choice(fittings,CarParts.Spoiler);
            lights=CarParts.Choice(fittings,CarParts.Lights);
            rims=CarParts.Choice(fittings,CarParts.Rims);
            decal=CarParts.Choice(fittings,CarParts.Decal);
            Body=CarParts.Menu[CarParts.Paint][paint].Color;
            BodyLight=paint==0?0x7abeb0:Blend(Body,0xfff2d9,.21f);
            BodyShade=paint==0?0x337971:Blend(Body,Black,.36f);
            Cool=neon==0?0x7affeb:CarParts.Menu[CarParts.Neon][neon].Color;
            kit=new SkyMotorParts(parent,"Flying Sedan");
            Coachwork();
            var panes=Cabin();
            Interior();
            Nose();
            Rear();
            Turbines();
            CustomBody();
            body=kit.Part("Body",Root,V.zero);
            column=new SteeringRig(kit,body,false);
            kit.Windows(body,panes);
            if(roof==0)
            {
                BuildRoofRack();
                rack=kit.Part("Fishing Weight",body,At(0,1.488f,-.18f));
                Flag();
                pennant=kit.Part("Pennant",rack,At(-.53f,.29f,-.41f));
            }
            HangingBumper();
            bumper=kit.Part("Suspended Bumper",body,At(.63f,.43f,-2.093f));
            RunningGear();
            if(neon!=0) NeonPool();
            Tick(0,0,false);
            lastTime=-1;
        }

        void Coachwork()
        {
            m.Box(At(0,.40f,0),At(1.27f,.32f,3.90f),Black,Rough);
            // Leave the front footwell open below the rotating wheel and elbows.
            m.Box(At(0,.799f,-1.0375f),At(1.596f,.146f,1.915f),Body);
            m.Box(At(0,.799f,1.3275f),At(1.596f,.146f,1.335f),Body);
            for(int side=-1;side<=1;side+=2)
                m.Box(At(side*.759f,.799f,.29f),At(.078f,.146f,.74f),Body);
            m.Box(At(0,.858f,1.47f),At(1.54f,.086f,1.05f),BodyLight);
            m.Box(At(0,.861f,-1.64f),At(1.55f,.10f,.72f),BodyLight);
            m.Box(At(0,.59f,-1.86f),At(1.58f,.52f,.28f),BodyShade);
            m.Box(At(0,.58f,1.86f),At(1.58f,.52f,.28f),Body);
            m.Box(At(0,.47f,-.04f),At(1.57f,.39f,1.56f),BodyShade);
            // Negative space below the sill describes the wheel wells.
            float[] ends={-2,-1.69f,-1.61f,-1.47f,-1.33f,-1.12f,-.98f,-.85f,-.77f,
                           .77f,.85f,.98f,1.12f,1.33f,1.47f,1.61f,1.69f,2};
            float[] profile={.35f,.33f,.56f,.69f,.736f,.736f,.69f,.56f,.32f,
                             .32f,.56f,.69f,.736f,.736f,.69f,.56f,.33f,.35f};
            for(int s=-1;s<=1;s+=2)
            {
                V side=V.right*s;
                for(int i=0;i<ends.Length-1;i++)
                {
                    V a=At(s*.817f,profile[i],ends[i]);
                    V b=At(s*.817f,profile[i+1],ends[i+1]);
                    V c=At(s*.805f,.843f,b.z);
                    V d=At(s*.805f,.843f,a.z);
                    int paint=this.paint==0&&s==1&&a.z<-1.61f?0x986850:Body;
                    if(s>0) m.Face(a,d,c,b,paint);
                    else m.Face(b,c,d,a,paint);
                    m.Face(a,b,b-side*.228f,a-side*.228f,Black,Rough);
                    if(profile[i]>=.556f || profile[i+1]>=.556f)
                        m.Beam(a+side*.008f,b+side*.008f,.032f,BodyLight);
                }
                m.Box(At(s*.816f,.787f,0),At(.03f,.036f,3.98f),Chrome);
                m.Box(At(s*.813f,.838f,-.11f),At(.029f,.05f,2.37f),BodyLight);
                m.Box(At(s*.804f,.302f,0),At(.068f,.055f,1.59f),Chrome);
                m.Box(At(s*.826f,.307f,-1.671f),At(.175f,.244f,.058f),Black,Rough);
                m.Box(At(s*.821f,.525f,-.13f),At(.013f,.451f,.02f),BodyShade);
                for(int d=-1;d<=1;d+=2)
                {
                    V handle=At(s*.827f,.718f,d<0?-.808f:.026f);
                    m.Box(handle,At(.032f,.064f,.22f),BodyShade);
                    m.Box(handle+side*.024f,At(.049f,.039f,.173f),Chrome);
                    m.Beam(At(s*.82f,.39f,d*.786f),At(s*.82f,.84f,d*.998f),.016f,BodyShade);
                    m.Box(At(.71f*s,.895f,1.46f*d),At(.027f,.024f,d>0?1:.74f),BodyShade);
                }
                // Jacket pockets of exposed oxide, a replacement patch and two loose rivets.
                if(paint==0)for(int j=0;j<9;j++)
                {
                    float z=.68f*Sin(6.7f*j+s),y=.36f+.187f*(.5f+.5f*Cos(j*2+s));
                    V p=At(s*.821f,y,z);
                    m.Box(p,At(.009f,.041f+.024f*(j%3),.052f+.048f*(j%4)),j%3==0?Primer:Old,Rough);
                    m.Box(p+At(s*.006f,.023f,-.016f),At(.005f,.038f,.082f),j%2==1?Rust:Primer,Rough);
                }
                V patch=At(s*.813f,.605f,s>0?1.786f:-1.802f);
                m.Box(patch,At(.034f,.167f,.254f),Old,Rough);
                m.Box(patch+side*.022f,At(.016f,.126f,.207f),0x7a7970,Zinc);
                for(int k=-1;k<=1;k+=2) m.Box(patch+At(s*.035f,.025f,k*.075f),V.one*.027f,Chrome);
                m.Box(At(s*.652f,.914f,1.53f),At(.044f,.036f,.76f),BodyLight);
                m.Box(At(s*.497f,.915f,-1.917f),At(.182f,.021f,.031f),Chrome);
                m.Box(At(s*.478f,.926f,-1.314f),At(.084f,.036f,.142f),Chrome);
            }
            for(int j=0;j<15;j++)
                m.Box(At((j-7)*.048f,.912f,1.162f),At(.024f,.012f,.142f),Steel);
            if(paint==0)for(int j=0;j<21;j++)
            {
                float x=Sin(j*1.68f)*.59f,z=j%2==0?-1.96f+.146f*Abs(Cos(j*3.7f)):1.90f-.145f*Abs(Cos(j*3.7f));
                m.Box(At(x,.911f,z),At(.042f+.031f*(j%4),.012f,.034f+.023f*(j%3)),j%2==0?Old:Rust,Rough);
            }
        }

        Weave Cabin()
        {
            var panes=new Weave();
            V left=At(-.756f,.894f,1.033f), right=At(.756f,.894f,1.033f);
            V highLeft=At(-.64f,1.411f,.521f), highRight=At(.64f,1.411f,.521f);
            V bandL=V.Lerp(left,highLeft,.84f),bandR=V.Lerp(right,highRight,.84f);
            panes.Quad(right,bandR,bandL,left,0x668b98,80);
            panes.Quad(bandR,highRight,highLeft,bandL,Glass,70);
            m.Beam(left,right,.042f,Black);
            m.Beam(highLeft,highRight,.044f,Black);
            m.Beam(highLeft+V.up*.018f,highRight+V.up*.018f,.029f,Chrome);
            V a=At(-.756f,.901f,-1.308f),b=At(.756f,.901f,-1.308f);
            V c=At(-.64f,1.411f,-.835f),d=At(.64f,1.411f,-.835f);
            if(!OpenTop)
            {
                panes.Quad(a,c,d,b,Tint,68);
                m.Beam(c,d,.039f,Black);
                for(int i=1;i<6;i++)
                {
                    V offset=V.back*.006f;
                    m.Beam(V.Lerp(a,c,i/6f)+offset,V.Lerp(b,d,i/6f)+offset,.011f,0x7e7560);
                }
                // Diagonal sky reflection and the red triangle on the rear glass.
                V pane=At(-.16f,1.214f,-1.033f);
                m.Face(pane,pane+At(.13f,.135f,.126f),pane+At(.26f,.135f,.126f),pane+V.right*.14f,0x7ca3a0,Grain,.20f);
                V decal=At(.44f,.999f,-1.251f);
                m.Triangle(decal-V.right*.093f,decal+At(0,.126f,.115f),decal+V.right*.093f,Red,Grain,0,.34f);
                m.Box(At(0,1.437f,-.157f),At(1.357f,.079f,1.44f),Bone);
                m.Box(At(0,1.478f,-.157f),At(1.258f,.041f,1.335f),0xe0d6b2);
            }
            else SoftTop();
            m.Box(At(0,.897f,-1.321f),At(1.53f,.055f,.062f),Chrome);
            for(int s=-1;s<=1;s+=2)
            {
                V rear=s>0?b:a, end=s>0?d:c;
                V front=s>0?right:left, top=s>0?highRight:highLeft;
                V side=V.right*s;
                if(!OpenTop)
                {
                    if(s>0) panes.Quad(rear,end,top,front,0x698c97,65);
                    else panes.Quad(front,top,end,rear,0x698c97,65);
                    V A=rear+side*.01f, B=end+side*.01f, C=top+side*.01f, D=front+side*.01f;
                    m.Beam(A,B,.098f,BodyLight);
                    m.Beam(V.Lerp(A,D,.071f),V.Lerp(B,C,.068f),.046f,Bone);
                    m.Beam(B,C,.058f,Chrome);
                    m.Beam(C,D,.081f,Bone);
                    m.Beam(C+At(0,-.016f,-.034f),D+At(0,-.016f,-.034f),.038f,Black);
                    m.Beam(D,A,.052f,Chrome);
                    m.Beam(V.Lerp(A,D,.48f),V.Lerp(B,C,.51f),.068f,Black);
                    m.Beam(V.Lerp(A,D,.85f),V.Lerp(B,C,.977f),.034f,Chrome);
                    m.Face(V.Lerp(A,D,.25f),V.Lerp(B,C,.34f),V.Lerp(B,C,.419f),V.Lerp(A,D,.36f),
                        0x709393,Grain,.12f);
                    // The vent louvres on the C-pillar.
                    for(int j=1;j<=4;j++)
                    {
                        V u=V.Lerp(A,B,j*.14f)+side*.052f;
                        m.Beam(u,u+V.forward*.107f,.023f,Steel);
                    }
                }
                else
                {
                    m.Beam(top,front,.075f,Chrome);
                    m.Beam(rear,front,.047f,Chrome);
                    m.Beam(top-V.up*.031f,front-V.forward*.036f,.029f,Black);
                }
                m.Beam(At(.74f*s,.941f,.736f),At(.93f*s,1.011f,.736f),.043f,Steel);
                m.Box(At(.98f*s,1.031f,.746f),At(.185f,.136f,.074f),Chrome);
                m.Box(At(.98f*s,1.035f,.698f),At(.148f,.102f,.025f),0x648c97);
                m.Beam(At(s*.13f,.943f,1.015f),At(.57f*s,.991f,.977f),.024f,Black);
            }
            return panes;
        }

        void Nose()
        {
            m.Box(At(0,.65f,2.009f),At(1.575f,.336f,.064f),Chrome);
            m.Box(At(0,.65f,2.051f),At(1.52f,.282f,.045f),Rubber);
            for(int j=-3;j<=3;j++)
                m.Box(At(0,.65f+.036f*j,2.082f),At(.774f,.011f,.029f),Chrome);
            m.Box(At(0,.67f,2.103f),At(.091f,.128f,.043f),Red,Grain,.48f);
            m.Box(At(0,.378f,2.045f),At(1.716f,.105f,.127f),Chrome);
            m.Box(At(0,.38f,2.12f),At(1.601f,.051f,.034f),Black);
            for(int s=-1;s<=1;s+=2)
            {
                if(lights==0)for(int j=0;j<2;j++)
                {
                    V p=At(s*(.477f+.182f*j),.656f,2.078f);
                    kit.Round(p,p+V.forward*.035f,.099f,.093f,Chrome,12);
                    kit.Round(p+V.forward*.036f,p+V.forward*.063f,.077f,.066f,j==1?Glow:Orange,12,1);
                    m.Box(p+V.forward*.066f,At(.018f,.114f,.012f),Bone,Grain,.59f);
                }
                else Headlamps(s);
                m.Box(At(.677f*s,.484f,2.032f),At(.19f,.064f,.084f),Orange,Grain,1);
                m.Box(At(.487f*s,.401f,2.109f),At(.109f,.166f,.097f),Rubber);
            }
        }

        void Rear()
        {
            m.Box(At(0,.679f,-2.011f),At(1.578f,.277f,.046f),Body);
            m.Box(At(0,.837f,-2.028f),At(1.55f,.034f,.062f),Chrome);
            m.Box(At(0,.554f,-2.04f),At(1.533f,.022f,.044f),Chrome);
            for(int s=-1;s<=1;s+=2)
            {
                V p=At(.558f*s,.69f,-2.044f);
                m.Box(p,At(.433f,.201f,.069f),Chrome);
                m.Box(p+V.back*.027f,At(.407f,.173f,.061f),Black);
                m.Box(p+At(.142f*s,0,-.055f),At(.096f,.141f,.044f),Orange,Zinc,.90f);
                m.Box(p+At(.006f*s,0,-.055f),At(.163f,.141f,.044f),Red,Zinc,.91f);
                m.Box(p+At(-.139f*s,.039f,-.055f),At(.099f,.063f,.044f),Bone,Grain,.77f);
                m.Box(p+At(-.139f*s,-.04f,-.055f),At(.099f,.063f,.044f),0xbf2a1b,Zinc,.79f);
                m.Box(At(s*.28f,.765f,-2.054f),At(.064f,.109f,.065f),Glow,Grain,.60f);
            }
            m.Box(At(0,.676f,-2.066f),At(.492f,.166f,.042f),Black);
            m.Box(At(0,.676f,-2.091f),At(.465f,.145f,.016f),Bone,Grain,.46f);
            string[] plate={"111101101101111","010110010010111","111001010010010"};
            for(int i=0;i<3;i++) for(int row=0;row<5;row++) for(int col=0;col<3;col++)
                if(plate[i][row*3+col]=='1')
                    m.Box(At((i-1)*.107f+(col-1)*.023f,.676f+(2-row)*.023f,-2.104f),At(.024f,.024f,.012f),Black);
            m.Box(At(-.191f,.675f,-2.103f),At(.033f,.036f,.014f),Rust);
            m.Box(At(.191f,.675f,-2.103f),At(.033f,.036f,.014f),Rust);
            // A pair of low turbine exhausts, cold cores and warm collars.
            for(int s=-1;s<=1;s+=2)
            {
                V p=At(.493f*s,.244f,-1.74f);
                kit.Round(p,p+V.back*.42f,.15f,.105f,Steel,10,0,true,Rough);
                kit.Round(p+V.back*.31f,p+V.back*.41f,.132f,.143f,Old);
                kit.Round(p+V.back*.41f,p+V.back*.441f,.145f,.14f,Chrome);
                kit.Round(p+V.back*.441f,p+V.back*.46f,.116f,.109f,Black);
                kit.Round(p+V.back*.46f,p+V.back*.465f,.077f,.077f,Cool,10,.9f);
            }
        }

        void HangingBumper()
        {
            m.Box(At(-.63f,0,0),At(1.689f,.128f,.115f),Chrome);
            m.Box(At(-.63f,0,-.064f),At(1.698f,.053f,.042f),Rubber);
            m.Box(At(-1.32f,.012f,-.076f),At(.227f,.085f,.025f),Old,Rough);
            for(int j=0;j<2;j++)
            {
                float x=j==0?-.124f:-1.143f;
                m.Box(At(x,.015f,-.044f),At(.085f,.196f,.154f),Rubber);
                m.Box(At(x,.026f,-.13f),At(.042f,.136f,.021f),Chrome);
            }
            for(int i=0;i<3;i++)
                m.Box(At(-1.217f-.04f*i,.012f,-.011f),At(.016f,.144f,.168f),Bone);
        }
        public void Dispose()
        {
            if(glowMesh)UnityEngine.Object.Destroy(glowMesh);
            if(glowMaterial)UnityEngine.Object.Destroy(glowMaterial);
            kit.Dispose();
        }
    }
}
