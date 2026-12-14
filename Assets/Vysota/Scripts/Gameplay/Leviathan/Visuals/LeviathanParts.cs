using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        static void TailBoom(Weave m)
        {
            // Tail coordinates are relative to the rear bulkhead.
            Vector3 At(float f)=>V(0,f*.74f,-f*3.809f);
            float Width(float t)=>Mathf.Lerp(.439f,.149f,t);
            m.Rod(At(0),At(1),.439f,.149f,Primer,10);
            for(int j=0;j<5;j++)
            {
                float t=.125f+j*.178f;
                m.Rod(At(t),At(t+.044f),Width(t)+.019f,Width(t+.044f)+.019f,j%2==1?Weathered:BoneSteel,10);
            }
            m.Rod(At(.029f)+Up(.437f),At(.914f)+Up(.176f),.038f,.031f,Oxide,5);
            m.Box(At(.786f),V(2.19f,.089f,.432f),Curry);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(At(.786f)+V(1.041f*s,0,0),V(.144f,.102f,.451f),Chalk);
                m.Box(At(.786f)+V(1.133f*s,0,0),V(.052f,.067f,.152f),s==1?Chalk:Oxide,52);
            }
            Vector3 baseFin=At(.902f);
            m.Box(At(.952f),V(.266f,.252f,.689f),Slate);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 F(float h,float z)=>baseFin+V(s*.099f,h,z-.32f*h);
                m.Quad(F(0,.29f),F(1.18f,.087f),F(1.18f,-.299f),F(0,-.49f),Curry,0,true);
                m.Quad(F(1.18f,.087f),F(1.39f,.063f),F(1.39f,-.271f),F(1.18f,-.299f),Chalk,0,true);
            }
            m.Rod(baseFin+V(0,0,.132f),baseFin+V(0,1.307f,-.534f),.158f,.109f,Oxide);
            m.Rod(V(-.214f,1.908f,-3.984f),V(.236f,1.908f,-3.984f),.186f,.159f,Iron,8);
        }

        static void TailFan(Weave m)
        {
            // Turn about the local X axis. Painted tips leave a three-beat trace.
            for(int j=0;j<3;j++)
            {
                Vector3 P(float r,float width)
                {
                    float a=j*Mathf.PI*2/3;
                    return V(.018f*width,r*S(a)+width*Mathf.Cos(a),r*Mathf.Cos(a)-width*S(a));
                }
                m.Quad(P(0,-.071f),P(0,.071f),P(.812f,.053f),P(.812f,-.081f),Ink,0,true);
                m.Quad(P(.812f,-.081f),P(.812f,.053f),P(.974f,.053f),P(.974f,-.081f),Oxide,0,true);
                m.Quad(P(.974f,-.081f),P(.974f,.053f),P(1.061f,.053f),P(1.061f,-.081f),Chalk,12,true);
            }
            m.Rod(V(-.056f,0,0),V(.134f,0,0),.136f,.117f,Ink,9);
            m.Rod(V(.134f,0,0),V(.185f,0,0),.087f,.073f,Lip,8);
        }

        static void RotorCrown(Weave m)
        {
            // The eight blade roots pivot around one central swashplate.
            m.Rim(0,.064f,.432f,.42f,BoneSteel,12);
            m.Rim(.064f,.226f,.317f,.29f,Oxide,10);
            m.Rim(.226f,.279f,.364f,.35f,BoneSteel,12);
            m.Rim(.279f,.478f,.165f,.176f,BoneSteel,10);
            m.Rim(.478f,.539f,.174f,.142f,Velvet,10);
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<4;j++)
            {
                var stem=Socket(j,s)-Up(HubBase);
                m.Rod(Up(.165f),stem,.09f,.077f,Oxide,7);
                m.Rod(stem,stem*.56f+Up(.185f),.019f,.028f,Lip,5);
            }
        }

        static void WingBone(Weave m,bool shin)
        {
            // A flattened spar, with a rolled leading edge, a slight bend past
            // the knee and long tapers. Local +Z follows the IK segment.
            Vector3 Edge(float z,float x,float y)
            {
                float curl=shin?.28f*Mathf.Sin(z*3.14159f)+.048f*Mathf.Sin(z*9.42f):-.106f*Mathf.Sin(z*6.28318f);
                float width=shin?Mathf.Lerp(.129f,.024f,z):Mathf.Lerp(.041f,.118f,Mathf.Min(1,z*2.3f));
                float depth=shin?.061f-.036f*z:.054f;
                return V(x*width,y*depth+curl,z);
            }
            void Section(float a,float b,int paint)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    m.Quad(Edge(a,-1,s),Edge(a,1,s),Edge(b,1,s),Edge(b,-1,s),paint,0,true);
                    m.Quad(Edge(a,s,-1),Edge(a,s,1),Edge(b,s,1),Edge(b,s,-1),s>0?0x43363a:Velvet,0,true);
                }
                m.Rod(Edge(a,1,1),Edge(b,1,1),.012f,.009f,Weathered,4,0,false);
            }
            Section(0,.106f,BoneSteel);
            Section(.106f,.17f,0x241f27);
            Section(.17f,.191f,0x483538);
            Section(.191f,.347f,0x2c2429);
            Section(.347f,.54f,0x2a2125);
            Section(.54f,.721f,0x281e24);
            Section(.721f,.857f,BoneSteel);
            Section(.857f,.958f,0x241e22);
            Section(.958f,1,shin?0x161217:BoneSteel);
            if(!shin)
            {
                m.Rod(Vector3.zero,V(0,.018f,.14f),.066f,.052f,Velvet,7);
                m.Rod(Edge(.026f,0,1),Edge(.241f,1,1),.024f,.016f,Weathered,5);
            }
            else m.Rod(Edge(.916f,0,0),V(0,0,1),.049f,.016f,BoneSteel,6);
        }

        static void Bearing(Weave m)
        {
            m.Oval(Vector3.zero,V(.142f,.137f,.147f),BoneSteel,8,5);
            m.Rod(V(-.169f,0,0),V(.169f,0,0),.096f,.096f,Weathered,8);
            m.Rod(V(-.177f,0,0),V(.177f,0,0),.064f,.064f,Velvet,7);
        }
    }
}
