using UnityEngine;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class WorksView
    {
        // Each body is staggered along a diagonal beam. The bright cutting edge
        // faces the tractor and the curved mouldboards roll the soil to the right.
        void Plough()
        {
            const int red=0xca4221,light=0xf36b28;
            V nose=At(-.59f,.62f,.29f),tail=At(.62f,.62f,-.83f);
            m.Beam(nose,tail,.144f,red,Zinc);
            m.Beam(nose+V.up*.077f,tail+V.up*.077f,.032f,light);
            m.Box(At(0,.4f,.045f),At(1.31f,.13f,.14f),Paint,Zinc);
            for(int i=-1;i<=1;i+=2)
            {
                V pin=At(i*.54f,.39f,.04f);
                m.Beam(pin,At(0,.99f,.209f),.089f,red,Zinc);
                Bar(pin-V.right*.084f,pin+V.right*.084f,.061f,Brass);
                Bar(pin+V.right*.087f,pin+V.right*.112f,.045f,Cream);
            }
            Bar(At(0,.958f,.19f),At(0,.68f,.852f),.049f,Iron);
            Bar(At(0,.958f,.19f),At(0,.925f,.27f),.067f,Sun);
            m.Beam(At(.548f,.433f,.044f),At(.537f,.6f,-.73f),.084f,red);
            m.Beam(At(-.55f,.398f,.04f),nose,.113f,red);
            m.Beam(At(.029f,.611f,-.286f),At(0,.982f,.19f),.075f,Iron,Zinc);

            for(int i=0;i<3;i++)
            {
                var basePoint=V.Lerp(nose,tail,.125f+i*.364f);
                var ankle=basePoint+At(-.026f,-.46f,-.071f);
                m.Beam(basePoint+V.up*.061f,ankle,.085f,Ink,Zinc,.109f);
                m.Box(basePoint,At(.211f,.209f,.171f),light,Zinc);
                Bar(basePoint-V.right*.136f,basePoint+V.right*.136f,.049f,Iron,6);
                Bar(basePoint-V.right*.142f,basePoint+V.right*.142f,.031f,Wheat,6);
                Mouldboard(ankle+At(.026f,-.167f,.113f));
            }

            var wheel=At(-.605f,.221f,-.413f);
            m.Beam(wheel,At(-.449f,.641f,.146f),.081f,Iron);
            Bar(wheel-V.right*.078f,wheel+V.right*.078f,.218f,Ink,14);
            Bar(wheel-V.right*.089f,wheel+V.right*.089f,.141f,Sun,12);
            Bar(wheel-V.right*.106f,wheel+V.right*.106f,.063f,Paint);
            m.Box(tail+At(-.03f,.087f,-.047f),At(.243f,.17f,.076f),Ink);
            m.Box(tail+At(-.03f,.09f,-.09f),At(.192f,.112f,.036f),0xff6037,Grain,.63f);
        }

        void Mouldboard(V p)
        {
            V edge=p+At(-.172f,.014f,.231f),heel=p+At(.234f,.018f,-.17f);
            V left=edge,right=heel;
            for(int j=1;j<=5;j++)
            {
                float t=j*.2f;
                var bend=At(.123f*t*t,.363f*t,.305f*t*t-.445f*t);
                var a=edge+bend+At(.085f*t,0,-.244f*t);
                var b=heel+bend+At(.071f*t,.042f*t,-.08f*t);
                int color=j==1?0xe2efdc:j<=3?0x9fbab9:0x73959f;
                m.Face(left,a,b,right,color,Zinc);
                m.Face(right,b,a,left,j==1?0xd8e6d6:0x73949d,Zinc);
                m.Beam(right,b,.029f,0xc1d5c8);
                left=a;right=b;
            }
            m.Beam(left,right,.029f,0xe5f2df);
            var tip=edge+At(-.045f,-.022f,.111f);
            m.Triangle(edge,heel,tip,0xe2efdc);
            m.Triangle(tip,heel,edge,Iron);
        }
    }
}
