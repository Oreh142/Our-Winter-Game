using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.Dye;

namespace Vysota
{
    // Close-up version of the cream and red dawn bus. The front is +Z,
    // the sliding leaves open along the right side, level with the centre aisle.
    internal static class BusCabin
    {
        const int Paint=0xe1cc9f,Red=0xa63222,White=0xefdcb8,Dark=0x272832,
            Trim=0x77827b,Steel=0xb6b7a3,Seat=0x397572,Piping=0x7fb1a0,Leather=0x21504e;

        public static void Build(Weave m)
        {
            void Box(float x,float y,float z,float w,float h,float d,int c,byte light=0) =>
                m.Box(V(x,y,z),V(w,h,d),c,light);
            void Rail(Vector3 a,Vector3 b,float r=.024f) => m.Rod(a,b,r,r,Steel,7,12);

            Box(0,.48f,0,2.38f,.56f,8.64f,0x514745);
            Box(0,.796f,0,2.84f,.145f,8.94f,Dark);
            for(int i=-5;i<=5;i++)Box(i*.24f,.871f,0,.222f,.018f,8.7f,i%2==0?0x604a3c:0x725949);
            for(int i=-3;i<=3;i++)Box(i*.103f,.884f,0,.023f,.012f,7.74f,Trim);
            Box(0,3.09f,0,2.87f,.21f,8.88f,Paint);
            Box(0,3.25f,0,2.53f,.17f,8.57f,White);
            Box(0,3.38f,0,2,.115f,8.3f,Paint);
            for(int i=-1;i<=1;i++)
            {
                float z=i*2.48f;
                Box(0,3.475f,z,1.36f,.15f,1.13f,Trim);
                Box(0,2.963f,z,.32f,.08f,1.2f,Dark);
                Box(0,2.914f,z,.215f,.05f,1.125f,Lamp,212);
            }
            for(int s=-1;s<=1;s+=2)
            {
                // Omit the complete centre panel on the door side. Windows are actual openings.
                for(int i=-3;i<=3;i++)
                {
                    float z=i*1.24f;
                    if(i!=0||s==-1)
                    {
                        Box(s*1.375f,1.204f,z,.142f,1.33f,1.24f,Paint);
                        Box(s*1.453f,1.576f,z,.021f,.394f,1.24f,Red);
                        Box(s*1.453f,.877f,z,.026f,.103f,1.24f,Red);
                        Box(s*1.294f,1.347f,z,.028f,.85f,1.24f,0x567573);
                        Box(s*1.364f,1.861f,z,.194f,.075f,1.235f,Dark);
                        Box(s*1.39f,2.78f,z,.111f,.041f,1.23f,Trim);
                        Box(s*1.39f,2.956f,z,.117f,.074f,1.23f,Dark);
                        Box(s*1.28f,1.879f,z,.066f,.025f,1.225f,Steel);
                        for(int k=-1;k<=1;k+=2)
                        {
                            Box(s*1.39f,2.42f,z+k*.552f,.121f,1.11f,.061f,Dark);
                            Box(s*1.381f,2.42f,z+k*.597f,.129f,1.11f,.078f,Paint);
                            Box(s*1.298f,2.61f,z+k*.593f,.045f,.46f,.045f,Trim);
                        }
                    }
                    if(i==0||i==3)continue;
                    Bench(m,s*.966f,z,i%2==0);
                }
                // Rubber tyres, inset rims and nuts.
                for(int k=-1;k<=1;k+=2)
                {
                    float z=k*2.77f;
                    Vector3 Axle(float x)=>V(s*x,.54f,z);
                    m.Rod(Axle(1.14f),Axle(1.58f),.54f,.54f,Dark,16);
                    m.Rod(Axle(1.58f),Axle(1.60f),.376f,.32f,Trim,14);
                    m.Rod(Axle(1.6f),Axle(1.641f),.157f,.136f,Dark,10);
                    for(int n=0;n<6;n++)
                    {
                        var offset=V(0,.236f*Sin(n*PI/3),.236f*Cos(n*PI/3));
                        m.Rod(Axle(1.60f)+offset,Axle(1.63f)+offset,.036f,.032f,Steel,6);
                    }
                }
                // Luggage racks, stanchions and leather loops.
                for(int k=-1;k<=1;k+=2)
                {
                    Rail(V(s*.552f,2.665f,.71f*k),V(s*.552f,2.665f,3.91f*k));
                    Rail(V(s*.552f,.89f,.71f*k),V(s*.552f,2.98f,.71f*k));
                    Box(s*.96f,2.781f,2.219f*k,.77f,.046f,3.016f,Trim);
                    Rail(V(s*.585f,2.855f,.71f*k),V(s*.585f,2.855f,3.73f*k));
                    for(int i=0;i<3;i++)
                    {
                        var a=V(s*.552f,2.665f,k*(1.06f+i*.98f));
                        var b=a+V(0,-.232f,-.095f);
                        var c=b+V(0,0,.19f);
                        m.Rod(a,b,.014f,.014f,Cord);
                        m.Rod(a,c,.014f,.014f,Cord);
                        m.Rod(b,c,.027f,.027f,Brass);
                    }
                }
                Box(0,1.19f,s*4.39f,2.83f,1.31f,.15f,Paint);
                Box(0,1.58f,s*4.478f,2.86f,.39f,.031f,Red);
                Box(0,.86f,s*4.478f,2.86f,.099f,.031f,Red);
                Box(0,.57f,s*4.48f,2.92f,.24f,.32f,Trim);
                Box(0,2.43f,s*4.39f,.08f,1.23f,.108f,Dark);
                Box(0,1.869f,s*4.39f,2.85f,.074f,.195f,Dark);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(k*1.352f,2.38f,s*4.372f,.18f,1.26f,.18f,Paint);
                    Box(k*1.07f,1.204f,s*4.492f,.454f,.41f,.106f,Dark);
                    Box(k*1.07f,1.205f,s*4.56f,.331f,.29f,.08f,s>0?Lamp:Vermilion,186);
                }
                Rail(V(s*1.37f,2.937f,4.219f),V(s*1.75f,2.9f,4.63f),.038f);
                Box(s*1.75f,2.627f,4.63f,.29f,.59f,.105f,Dark);
                Box(s*1.75f,2.627f,4.568f,.235f,.54f,.044f,Steel);
                Rail(V(1.381f,1.03f,.618f*s),V(1.381f,2.98f,.618f*s));
            }
            m.Box(V(-.965f,1.21f,0),V(.60f,.224f,.73f),Leather);
            m.Box(V(-.965f,1.348f,0),V(.61f,.061f,.74f),Seat);
            // Destination plates, ribbed radiator, front console and steering wheel.
            Box(0,1.18f,4.498f,1.22f,.59f,.096f,Dark);
            for(int i=0;i<=6;i++)Box(0,.97f+i*.072f,4.554f,1.14f,.032f,.043f,Trim);
            Box(0,3.057f,4.47f,.87f,.501f,.11f,Dark);
            for(int s=-1;s<=1;s+=2)
            {
                float z=s>0?4.538f:3.926f;
                if(s==-1)Box(0,2.76f,3.99f,.85f,.491f,.11f,Dark);
                float y=s>0?3.06f:2.76f;
                Box(-.171f*s,y,z,.068f,.319f,.024f,Lamp,209);
                Box(-.223f*s,y+.121f,z,.115f,.066f,.024f,Lamp,209);
                Box(.127f*s,y+.137f,z,.246f,.066f,.024f,Lamp,209);
                m.Box(V(.17f*s,y-.011f,z),V(.066f,.31f,.022f),Lamp,209,0,-22*s);
            }
            Bench(m,-.76f,3.19f,false);
            Box(0,1.49f,4.1f,2.57f,.72f,.39f,Leather);
            Box(0,1.837f,4.1f,2.64f,.109f,.46f,Dark);
            m.Rod(V(-.75f,1.22f,3.968f),V(-.75f,1.906f,3.762f),.051f,.042f,Trim);
            Vector3 Wheel(float t)=>V(-.75f+.243f*Cos(t),1.9f+.206f*Sin(t),3.762f+.115f*Sin(t));
            for(int i=0;i<16;i++)
            {
                var a=Wheel(i*PI/8);
                m.Rod(a,Wheel((i+1)*PI/8),.025f,.025f,Dark);
                if(i%4==0)m.Rod(V(-.75f,1.9f,3.762f),a,.016f,.016f,Trim);
            }
            for(int i=0;i<5;i++)Box(-.42f+i*.106f,1.744f,3.89f,.065f,.04f,.07f,i==1?Red:Lamp,131);
            // A route card on the front side window.
            Box(1.476f,2.106f,1.24f,.049f,.483f,.71f,Dark);
            Box(1.502f,2.106f,1.24f,.028f,.421f,.644f,White);
            Box(1.521f,2.106f,1.1f,.021f,.304f,.062f,Red);
            Box(1.52f,2.223f,1.057f,.02f,.061f,.132f,Red);
            Box(1.52f,2.232f,1.356f,.02f,.063f,.232f,Red);
            m.Rod(V(1.52f,2.22f,1.436f),V(1.52f,1.952f,1.32f),.034f,.034f,Red,6);
            // Small suitcases above the rear rows.
            for(int i=0;i<3;i++)
            {
                float x=i==2?-.98f:.98f,z=-1.45f-i*.77f;
                Box(x,2.886f,z,.43f,.16f,.67f,i%2==0?Cord:Rust);
                for(int k=-1;k<=1;k+=2)Box(x,2.89f,z+k*.191f,.443f,.177f,.043f,Brass);
            }
        }

        static void Bench(Weave m,float x,float z,bool blue)
        {
            int cover=blue?Seat:0x945344;
            int seam=blue?Piping:0xd39667;
            m.Box(V(x,1.085f,z),V(.14f,.43f,.216f),Dark);
            m.Box(V(x,1.237f,z),V(.638f,.164f,.591f),Leather);
            m.Box(V(x,1.312f,z),V(.649f,.083f,.604f),cover);
            m.Box(V(x,1.601f,z-.337f),V(.672f,.778f,.135f),cover);
            m.Box(V(x,1.99f,z-.337f),V(.668f,.043f,.149f),seam);
            for(int k=-1;k<=1;k+=2)
                m.Rod(V(x+k*.229f,1.916f,z-.34f),V(x+k*.229f,2.076f,z-.34f),.021f,.021f,Steel);
            m.Rod(V(x-.25f,2.07f,z-.34f),V(x+.25f,2.07f,z-.34f),.027f,.027f,Steel);
            m.Box(V(x,1.777f,z-.411f),V(.54f,.11f,.02f),seam);
        }

        public static void Door(Weave m)
        {
            m.Box(V(0,1.195f,0),V(.086f,1.342f,.62f),Paint);
            m.Box(V(.048f,1.58f,0),V(.018f,.39f,.62f),Red);
            for(int s=-1;s<=1;s+=2)m.Box(V(0,2.402f,s*.279f),V(.093f,1.147f,.069f),Dark);
            m.Box(V(0,2.943f,0),V(.087f,.086f,.59f),Dark);
            m.Box(V(-.072f,1.57f,0),V(.071f,.263f,.044f),Brass);
        }
        public static void Steps(Weave m)
        {
            for(int i=0;i<2;i++)
            {
                m.Box(V(.194f+i*.35f,.534f-i*.29f,0),V(.407f,.104f,1.136f),Dark);
                m.Box(V(.39f+i*.35f,.557f-i*.29f,0),V(.039f,.062f,1.14f),Lamp,45);
            }
        }
    }
}
