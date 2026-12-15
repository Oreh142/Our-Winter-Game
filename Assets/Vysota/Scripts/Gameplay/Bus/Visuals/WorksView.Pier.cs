using UnityEngine;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class WorksView
    {
        void SetUpPier()
        {
            var pier=Art("Route 17 pier",root,BusPier.Rim,MakePier);
            pier.localRotation=BusPier.Rotation;
            float depth=BusPier.Inner+BusPier.Outer;
            float middle=(BusPier.Inner-BusPier.Outer)*.5f;
            Box(pier,At(0,-.142f,middle),At(2*BusPier.HalfWidth,.32f,depth));
            for(int side=-1;side<=1;side+=2)
            {
                Box(pier,At(side*6.08f,.54f,-3),At(.25f,1.08f,6.44f));
                Box(pier,At(side*5.47f,.58f,-.18f),At(1.49f,1.16f,.24f));
            }
        }

        void MakePier()
        {
            const float width=BusPier.HalfWidth;
            float depth=BusPier.Inner+BusPier.Outer;
            for(int i=0;i<28;i++)
            {
                float z=BusPier.Inner-depth*(i+.5f)/28;
                int wood=(i%4) switch {0=>0x9e6142,1=>0xb4784f,2=>0xad724d,_=>0xbe8459};
                m.Box(At(0,-.068f,z),At(width*2,.172f,depth/28-.009f),wood,Timber);
                for(int j=-2;j<=2;j++)m.Box(At(j*2.82f,.023f,z),At(.039f,.012f,.039f),Ink,Zinc);
            }
            m.Box(At(0,-.26f,-2.52f),At(width*2-.14f,.34f,7.89f),Bark,Timber);
            m.Box(At(0,-.18f,-6.45f),At(width*2,.4f,.13f),Pine,Timber);
            for(int j=-13;j<=13;j++)
            {
                m.Box(At(j*.46f,.023f,-6.26f),At(.28f,.014f,.24f),j%2==0?Sun:Ink);
                m.Box(At(j*.46f,-.19f,-6.53f),At(.32f,.17f,.036f),j%2==0?Sun:Ink);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*6.08f;
                for(int j=0;j<=3;j++)
                {
                    float z=-.18f-2*j;
                    V at=At(x,0,z);
                    Post(at-V.up*.54f,1.68f,.21f,Pine);
                    m.Box(at+V.up*.81f,At(.224f,.13f,.224f),Cream);
                    m.Box(at+V.up*1.16f,At(.267f,.099f,.267f),Iron,Zinc);
                    if(j==0||j==3)
                    {
                        m.Box(at+V.up*1.32f,At(.193f,.24f,.193f),Warm,Grain,1);
                        m.Box(at+V.up*1.47f,At(.256f,.07f,.256f),Ink);
                    }
                }
                foreach(float y in new[]{.49f,.99f})
                {
                    Beam(At(x,y,-.18f),At(x,y,-6.18f),.095f,y>.8f?Cream:Pine);
                    Beam(At(x,y,-.18f),At(4.76f*s,y,-.18f),.095f,Pine);
                }
                for(int j=0;j<3;j++)
                {
                    float dx=(1.24f+1.68f*j)*s;
                    Beam(At(dx,-.32f,-5.92f),At(dx,-3.64f,.44f),.37f,Bark);
                    Beam(At(dx,-.32f,-3.4f),At(dx,-2.57f,-.98f),.17f,Iron);
                    m.Box(At(dx,-.48f,-2.65f),At(.27f,.32f,7.56f),Iron,Zinc);
                }
                // Exit markings and two matching enamel route boards, readable from both sides.
                m.Box(At(s*4.32f,.025f,-2.84f),At(.084f,.016f,5.5f),Cream);
                V pole=At(s*4.89f,0,-.18f);
                Post(pole,2.9f,.155f,Iron);
                m.Box(pole+V.up*.27f,At(.26f,.54f,.26f),Pine);
                var board=pole+V.up*2.46f;
                m.Box(board,At(1.36f,1.07f,.17f),Cream);
                for(int face=-1;face<=1;face+=2)
                {
                    V at=board+V.forward*(face*.1f);
                    m.Box(at,At(1.28f,.99f,.049f),Pine);
                    V P(float x,float y)=>at+At(-face*x,y,.042f*face);
                    Beam(P(-.42f,.17f),P(-.25f,.32f),.117f,Cream);
                    Beam(P(-.25f,.32f),P(-.25f,-.31f),.124f,Cream);
                    Beam(P(-.43f,-.31f),P(-.08f,-.31f),.112f,Cream);
                    Beam(P(.02f,.31f),P(.43f,.31f),.122f,Sun);
                    Beam(P(.43f,.31f),P(.13f,-.33f),.122f,Sun);
                }
            }
            for(int i=0;i<3;i++)
                for(int s=-1;s<=1;s+=2)
                    Beam(At(.46f*s,.027f,-3.95f+i*1.26f),At(0,.027f,-3.54f+i*1.26f),.084f,Wheat);
        }
    }
}
