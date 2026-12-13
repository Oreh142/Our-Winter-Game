using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        const int LocoTeal=0x327764, LocoShadow=0x285245, LocoBlue=0x35666a;
        static readonly V Exhaust=At(.22f,3.752f,0);
        static readonly V Beacon=At(2.72f,4.182f,-.741f);
        static readonly V FanHub=At(-4.17f,3.315f,0);

        void FreightDiesel()
        {
            FreightFrame(-.1f,12.30f,FreightRed,true);
            m.Box(At(-.07f,.65f,0),At(2.94f,.505f,1.783f),Steelwork,Zinc);
            m.Box(At(-.07f,.386f,0),At(2.85f,.089f,1.81f),Chassis);
            m.Box(At(-.1f,1.229f,0),At(12.27f,.067f,2.70f),Alloy);
            // Long hood, top louvres, brass band, running boards and fuel tanks.
            m.Box(At(-2.136f,2.136f,0),At(7.228f,1.819f,1.83f),LocoTeal);
            m.Box(At(-2.142f,3.079f,0),At(7.256f,.136f,1.869f),LocoShadow);
            m.Box(At(-2.14f,3.178f,0),At(7.16f,.105f,1.606f),0x435853,Zinc);
            m.Box(At(-2.14f,1.818f,0),At(7.233f,.306f,1.875f),FreightYellow);
            m.Box(At(-2.14f,1.59f,0),At(7.233f,.113f,1.881f),FreightRed);
            for(int s=-1;s<=1;s+=2)
            {
                float zs=.934f*s;
                V outwards=V.forward*s;
                V right=V.left*s;
                for(int j=0;j<2;j++)
                {
                    float x=-4.86f+1.45f*j;
                    m.Box(At(x,2.525f,zs),At(1.326f,.954f,.077f),Chassis);
                    for(int k=0;k<9;k++)
                        m.Box(At(x,2.122f+k*.104f,zs+s*.050f),At(1.194f,.053f,.056f),Tin);
                    m.Box(At(x,2.54f,zs+s*.083f),At(.053f,.896f,.041f),Steelwork);
                }
                for(int j=0;j<5;j++)
                {
                    float x=-2.30f+j*.772f;
                    m.Box(At(x,2.473f,zs),At(.709f,.964f,.059f),LocoShadow);
                    m.Box(At(x,2.470f,zs+.033f*s),At(.657f,.903f,.023f),j==1?0x476c5e:LocoTeal);
                    m.Box(At(x-.243f,2.324f,zs+.071f*s),At(.04f,.208f,.078f),Ivory);
                    if(j!=3)
                    {
                        for(int k=0;k<5;k++)
                            m.Box(At(x+.031f,2.576f+k*.066f,zs+.06f*s),At(.441f,.031f,.047f),LocoShadow);
                    }
                    else FreightStar(At(x+.025f,2.576f,zs+.064f*s),right,.276f);
                    FreightScuffs(At(x,2.128f,zs+.063f*s),.539f,.17f,5,s);
                }
                FreightScuffs(At(-2.22f,1.45f,zs),6.28f,.212f,14,s);
                FreightScuffs(At(-1.22f,1.85f,zs+.012f*s),4.22f,.173f,8,s);
                // Air reservoir, valve handles, plumbing visible below the walkway.
                V tank=At(-.10f,.695f,1.047f*s);
                FreightLathe(tank+V.left*1.22f,tank+V.right*1.22f,.159f,.159f,Chassis,8);
                for(int j=-1;j<=1;j+=2)
                    m.Box(tank+V.right*(.832f*j),At(.087f,.312f,.324f),Steelwork);
                m.Box(tank+outwards*.169f,At(2.33f,.036f,.042f),Tin);
                m.Box(At(-.436f,.514f,s*1.14f),At(.27f,.06f,.037f),Oxide);
                FreightRails(-6.048f,1.164f,s);
                FreightRails(4.37f,5.915f,s);
                FreightSteps(1.48f,s);
                FreightSteps(-5.84f,s);
                FreightSteps(5.613f,s);
            }
            FreightCab();
            FreightNose();
            m.Ring(FanHub-V.up*.116f,FanHub-V.up*.048f,.724f,.724f,14,Steelwork);
            m.Ring(FanHub-V.up*.047f,FanHub-V.up*.036f,.651f,.651f,14,Chassis);
            for(int k=-3;k<=3;k++)
            {
                float z=k*.167f;
                float span=Sqrt(.648f*.648f-z*z);
                m.Beam(FanHub+At(-span,.050f,z),FanHub+At(span,.050f,z),.026f,Tin);
            }
            m.Ring(Exhaust-V.up*.531f,Exhaust-V.up*.359f,.353f,.336f,8,Steelwork);
            m.Ring(Exhaust-V.up*.359f,Exhaust-V.up*.056f,.175f,.215f,8,Chassis);
            m.Ring(Exhaust-V.up*.061f,Exhaust,.286f,.287f,8,Grime);
            m.Ring(Exhaust,Exhaust+V.up*.017f,.205f,.205f,8,Chassis);
            m.Box(At(-1.65f,3.31f,0),At(1.665f,.158f,1.34f),Steelwork,Zinc);
            for(int j=0;j<9;j++)
                m.Box(At(-2.35f+j*.174f,3.4f,0),At(.055f,.030f,1.21f),Tin);
        }

        void FreightCab()
        {
            V cab=At(2.757f,0,0);
            m.Box(cab+V.up*2.012f,At(2.76f,1.494f,2.465f),LocoTeal);
            m.Box(cab+V.up*1.815f,At(2.787f,.306f,2.489f),FreightYellow);
            m.Box(cab+V.up*1.59f,At(2.789f,.113f,2.497f),FreightRed);
            m.Box(cab+V.up*3.214f,At(2.694f,1.11f,2.371f),0xcbc09a);
            m.Box(cab+V.up*2.719f,At(2.801f,.146f,2.515f),Ivory);
            m.Box(cab+V.up*3.809f,At(3.008f,.147f,2.661f),LocoShadow);
            m.Box(cab+V.up*3.915f,At(3.15f,.12f,2.796f),Steelwork);
            m.Box(cab+V.up*4.012f,At(2.955f,.118f,2.404f),Tin,Zinc);
            m.Box(cab+V.up*4.097f,At(2.826f,.071f,1.596f),Steelwork);
            m.Ring(Beacon-V.up*.105f,Beacon,.158f,.143f,8,Chassis);
            m.Ring(Beacon,Beacon+V.up*.166f,.114f,.106f,8,FreightYellow,Grain,true,0,.84f);
            for(int s=-1;s<=1;s+=2)
            {
                V outwards=V.forward*s;
                V right=V.left*s;
                V door=At(1.839f,2.439f,s*1.254f);
                m.Box(door,At(.821f,2.398f,.088f),LocoShadow);
                m.Box(door+outwards*.057f,At(.706f,2.316f,.039f),LocoTeal);
                m.Box(door+outwards*.083f+V.up*.726f,At(.584f,.726f,.039f),Chassis);
                m.Box(door+outwards*.109f+V.up*.726f,At(.479f,.64f,.024f),0x6c8a86);
                m.Beam(door+At(.181f,.023f,s*.125f),door+At(.347f,.023f,s*.125f),.056f,Alloy);
                FreightScuffs(door+At(0,-.869f,s*.087f),.568f,.397f,8,s);
                V pane=At(3.092f,3.226f,1.204f*s);
                m.Box(pane,At(1.619f,.84f,.077f),Chassis);
                m.Box(pane+outwards*.043f,At(1.477f,.714f,.03f),0xf4b758,Grain,.902f);
                // A driver's silhouette inside the lit cab.
                m.Box(pane+At(.189f,-.245f,.067f*s),At(.368f,.227f,.036f),0x524033);
                m.Box(pane+At(.235f,-.058f,.071f*s),At(.217f,.217f,.038f),0x5b4936);
                m.Box(pane+At(.269f,.056f,.079f*s),At(.322f,.074f,.035f),0x453631);
                m.Box(pane+At(-.199f,0,.082f*s),At(.052f,.816f,.036f),Steelwork);
                m.Box(pane+At(0,.242f,.084f*s),At(1.495f,.044f,.044f),Steelwork);
                m.Box(pane+At(0,-.451f,.073f*s),At(1.73f,.065f,.191f),Tin);

                V plaque=At(3.172f,2.362f,s*1.249f);
                m.Box(plaque,At(1.712f,.476f,.070f),Ivory);
                m.Box(plaque+outwards*.039f,At(1.654f,.406f,.042f),0x8d2f21);
                FreightInk(plaque+outwards*.067f,right,"ТЭМ2-017",1.481f,Ivory,.64f);
                for(int i=-1;i<=1;i+=2)
                {
                    V mirror=At(4.035f,3.34f,1.361f*s);
                    m.Beam(mirror+At(-.175f,i*.111f,-.163f*s),mirror+V.up*(i*.073f),.032f,Steelwork);
                    m.Box(At(1.355f+i*.395f,2.03f,s*1.31f),At(.051f,1.508f,.052f),FreightYellow);
                }
                m.Box(At(4.035f,3.34f,1.379f*s),At(.089f,.284f,.131f),Steelwork);
                m.Box(At(4.087f,3.34f,1.379f*s),At(.025f,.238f,.11f),Alloy);
                V front=At(4.112f,3.208f,.575f*s);
                m.Box(front,At(.075f,.868f,1.071f),Chassis);
                m.Box(front+V.right*.047f,At(.039f,.758f,.948f),s==1?0xe6a05a:0xf6c171,Grain,.83f);
                m.Beam(front+At(.085f,-.28f,-.355f),front+At(.085f,.034f,.324f),.034f,Chassis);
                // Paired horn bells.
                V horn=At(3.196f,4.196f,.474f*s);
                FreightLathe(horn,horn+V.right*.307f,.046f,.076f,Tin,7);
                FreightLathe(horn+V.right*.31f,horn+V.right*.422f,.074f,.121f,Alloy,8);
                FreightLathe(horn+V.right*.423f,horn+V.right*.437f,.093f,.093f,Chassis,8);
            }
            FreightLathe(At(4.124f,3.923f,0),At(4.351f,3.923f,0),.222f,.215f,Steelwork);
            FreightLathe(At(4.349f,3.923f,0),At(4.394f,3.923f,0),.187f,.168f,Reflector,12,Grain,1);
        }

        void FreightNose()
        {
            m.Box(At(4.887f,1.942f,0),At(1.599f,1.357f,1.863f),LocoTeal);
            m.Box(At(4.887f,2.632f,0),At(1.637f,.11f,1.938f),LocoShadow);
            m.Box(At(4.887f,2.705f,0),At(1.547f,.059f,1.813f),LocoTeal);
            m.Box(At(4.89f,1.801f,0),At(1.612f,.271f,1.896f),FreightYellow);
            m.Box(At(4.891f,1.584f,0),At(1.614f,.1f,1.895f),FreightRed);
            FreightStar(At(5.721f,2.282f,0),V.forward,.344f);
            m.Box(At(5.711f,1.759f,0),At(.094f,.373f,.888f),Ivory);
            m.Box(At(5.764f,1.759f,0),At(.038f,.316f,.834f),FreightRed);
            FreightInk(At(5.792f,1.759f,0),V.forward,"017",.554f,Ivory,.72f);
            for(int s=-1;s<=1;s+=2)
            {
                V right=V.left*s;
                V side=At(4.911f,2.275f,.968f*s);
                FreightStar(side,right,.291f);
                FreightScuffs(side+At(0,-.859f,0),1.151f,.216f,6,s);
                V lamp=At(5.754f,1.626f,.899f*s);
                m.Box(lamp+V.down*.06f,At(.336f,.604f,.394f),FreightRed);
                FreightLathe(lamp+V.right*.12f,lamp+V.right*.206f,.166f,.164f,Chassis);
                FreightLathe(lamp+V.right*.201f,lamp+V.right*.24f,.128f,.117f,Reflector,12,Grain,1);
                m.Box(lamp+At(.177f,-.227f,0),At(.057f,.089f,.197f),Red,Grain,.82f);
                m.Box(At(6.057f,.665f,s*.714f),At(.106f,.335f,.97f),FreightRed);
                for(int j=0;j<3;j++)
                    m.Beam(At(6.13f,.523f,(.305f+j*.294f)*s),At(6.13f,.784f,(.499f+j*.294f)*s),.093f,Ivory);
                m.Box(At(-5.79f,2.44f,.634f*s),At(.173f,.449f,.286f),LocoShadow);
                FreightLathe(At(-5.856f,2.448f,.634f*s),At(-5.911f,2.448f,.634f*s),.093f,.089f,Red,8,Grain,.77f);
            }
        }

        void FreightSteps(float x,int s)
        {
            for(int k=0;k<3;k++)
                m.Box(At(x,.534f+.248f*k,1.303f*s),At(.476f,.052f,.238f),k==2?FreightYellow:Steelwork,Zinc);
            for(int j=-1;j<=1;j+=2)
                m.Box(At(x+.241f*j,.849f,1.302f*s),At(.053f,.652f,.158f),Grime);
        }

        void FreightRails(float a,float b,int s)
        {
            int n=CeilToInt((b-a)/1.23f);
            for(int i=0;i<=n;i++)
            {
                V q=At(Lerp(a,b,(float)i/n),1.258f,s*1.291f);
                m.Beam(q,q+V.up*1.012f,.048f,FreightYellow);
                m.Box(q+V.up*.072f,At(.091f,.163f,.074f),Steelwork);
            }
            m.Beam(At(a,2.271f,1.291f*s),At(b,2.271f,1.291f*s),.057f,FreightYellow);
            m.Beam(At(a,1.739f,1.291f*s),At(b,1.739f,1.291f*s),.039f,Steelwork);
        }
    }
}
