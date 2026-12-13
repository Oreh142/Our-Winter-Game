using UnityEngine;

namespace Vysota
{
    using static Dye;
    public sealed partial class FarmArt
    {
        // The same concentric aperture recurs at the scale of a beetle and an island.
        static void Aperture(Weave m,Vector3 a,Vector3 axis,float r,int tint=Vermilion)
        {
            var d=axis.normalized*r;
            m.Rod(a-d*.16f,a+d*.1f,r,r*.86f,Ink,12);
            m.Rod(a+d*.1f,a+d*.19f,r*.82f,r*.71f,tint,12,247);
            m.Rod(a+d*.19f,a+d*.25f,r*.52f,r*.44f,Tar,10);
            m.Rod(a+d*.25f,a+d*.29f,r*.174f,r*.173f,Lamp,8,248);
        }

        static void Larva(Weave m)
        {
            m.Oval(V(0,.054f,-.155f),V(.364f,.287f,.428f),Plum,9,6);
            m.Oval(V(0,.03f,.165f),V(.329f,.263f,.246f),Tar,8,6);
            for(int i=0;i<3;i++)
            {
                var p=V(0,.17f,-.442f+i*.126f);
                m.Rod(p,p+V(0,.26f,-.151f),.109f,.004f,Root,6,48);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var p=V(s*.201f,-.069f,.244f);
                m.Rod(p,p+V(s*.053f,-.05f,.214f),.061f,.042f,Sand);
                m.Rod(p+V(s*.053f,-.05f,.214f),p+V(-s*.095f,-.143f,.344f),.042f,.001f,Wax);
                m.Oval(V(.235f*s,.143f,.304f),V(.057f,.046f,.053f),Ember,6,4,215);
            }
            Aperture(m,V(0,.07f,.413f),Vector3.forward,.177f);
        }

        static void Legs(Weave m,bool large,int phase)
        {
            int count=large?2:3;
            float width=large?.87f:.48f, height=large?1.54f:.374f;
            for(int i=0;i<count;i++)
            {
                float s=i%2==0?phase:-phase;
                float z=(i-(count-1)*.5f)*(large?.86f:.308f);
                var hip=V(s*width*.39f,height*.83f,z*.55f);
                var knee=V(s*width,height*(large?.72f:1.24f),z);
                var foot=V(s*width*1.14f,.029f,z*1.352f);
                var shin=Vector3.Lerp(knee,foot,.74f);
                m.Rod(hip,knee,width*.196f,width*.126f,large?Cord:Tar,6);
                m.Rod(knee,shin,width*.105f,width*.062f,Ink,6);
                m.Rod(shin,foot,width*.082f,width*.011f,Sand,5);
                m.Oval(knee,V(.141f,.131f,.146f)*width,large?Rust:Root,6,4,67);
                if(large)
                {
                    m.Rod(knee+Up(.134f),knee+Up(.433f),.099f,.01f,Tin);
                    m.Rod(shin,foot,.095f,.135f,Rust);
                    m.Box(foot+Up(.062f),V(.37f,.151f,.432f),Cord);
                }
            }
        }

        static void Bulb(Weave m)
        {
            m.Oval(Vector3.zero,V(.371f,.381f,.361f),Enamel,10,6,45);
            for(int j=0;j<7;j++)
            {
                float a=j*.898f;
                var start=Turn(a,.179f,.14f);
                var mid=Turn(a,.309f,.398f);
                var tip=Turn(a+.65f,.241f,.686f+.108f*Mathf.Sin(j*4));
                m.Rod(start,mid,.101f,.056f,Sea,5);
                m.Rod(mid,tip,.056f,.006f,Pool,5,89);
            }
            Aperture(m,V(0,0,.335f),Vector3.forward,.229f,Ember);
        }

        static void Veil(Weave m, bool longRoots)
        {
            for(int i=0;i<(longRoots?15:7);i++)
            {
                float a=i*2.4f;
                float r=longRoots?.3f+.343f*Mathf.Sin(i*6.71f):.22f;
                var p=Turn(a,r,-.159f);
                float len=(longRoots?2.94f:.758f)*(1+.344f*Mathf.Cos(3.4f*i));
                for(int j=1;j<=5;j++)
                {
                    float f=j*.2f;
                    var next=Turn(a+.81f*f,r*(1-f*.47f)+.105f*Mathf.Sin(i+j),-.146f-len*f);
                    float w=(longRoots?.029f:.028f)*(1.15f-f);
                    m.Rod(p,next,w+.006f,w,i%3==1?Enamel:Sea,4,0,false);
                    p=next;
                }
                if(!longRoots) m.Oval(p,V(.027f,.061f,.027f),Pool,5,3,180);
            }
        }

        static void Belfry(Weave m)
        {
            m.Rim(-.193f,-.036f,.918f,.913f,Rust,12);
            m.Rim(-.031f,.188f,.91f,.671f,Brass,12);
            m.Rim(.17f,1.051f,.681f,.471f,Cord,12);
            m.Rim(.854f,.911f,.522f,.52f,Brass,12);
            m.Rim(.663f,.719f,.57f,.567f,Brass,12);
            m.Rim(1.043f,1.23f,.512f,.185f,Rust,12);
            m.Rim(-.124f,-.061f,.93f,.939f,Ember,12,176);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                m.Rod(Turn(a,.64f,.26f),Turn(a,.49f,.92f),.043f,.036f,Brass,5);
                m.Rod(Turn(a,.78f,-.16f),Turn(a,.732f,-.392f),.066f,.01f,Tin,4);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var ear=V(i*.354f,1.316f,0);
                m.Rod(Up(1.143f),ear,.121f,.082f,Tar);
                m.Rod(ear,Up(1.803f),.086f,.089f,Tar);
                m.Rod(V(i*.376f,.618f,0),V(i*.93f,1.296f,0),.076f,.099f,Ink,6);
                m.Rod(V(i*.93f,1.296f,0),V(i*1.19f,1.631f,.172f),.074f,.211f,Rust,8);
                m.Rod(V(i*1.19f,1.631f,.172f),V(i*1.2f,1.641f,.178f),.166f,.166f,Ink,8);
            }
            m.Rim(-.64f,-.134f,.08f,.061f,Ink,6);
            m.Oval(Up(-.704f),V(.176f,.218f,.176f),Vermilion,8,5,189);
            Aperture(m,V(0,.486f,.594f),Vector3.forward,.396f);
        }

        static void Sheaf(Weave m)
        {
            m.Rim(-.848f,.259f,.193f,.308f,Tar,7);
            m.Rim(.113f,.562f,.364f,.58f,Plum,8);
            for(int i=0;i<12;i++)
            {
                float a=i*.524f;
                var shoulder=Turn(a,.52f,.498f);
                var side=Turn(a+1.571f,.163f);
                var tail=Turn(a+.38f,.612f,-1.1f-.531f*Mathf.Cos(i*3.1f));
                m.Face(shoulder-side,shoulder+side,tail,i%2==1?Ink:Plum,0,true);
                m.Rod(shoulder,shoulder+Turn(a,.197f,.481f),.061f,.001f,Sand,5);
            }
            m.Rim(.412f,.918f,.194f,.13f,Tar,7);
            m.Oval(V(0,1.03f,.084f),V(.401f,.441f,.301f),Ink,9,7);
            Crescent(m,V(0,1.59f,.219f),1.19f,.83f,147,393,.235f,Sand,Lamp,156);
            Aperture(m,V(0,1.011f,.383f),Vector3.forward,.254f);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.073f;
                m.Rod(V(x,.943f,.349f),V(x*.59f,.642f+Mathf.Abs(x)*.939f,.354f),.035f,.006f,Tin,5);
            }
        }

        static void ScytheArm(Weave m,int side)
        {
            var e=V(side*.608f,-.471f,-.46f);
            var h=V(side*.813f,-1.311f,.368f);
            m.Rod(Vector3.zero,e,.148f,.087f,Ink);
            m.Rod(e,h,.083f,.058f,Tar);
            m.Oval(e,V(.146f,.146f,.146f),Root,6,5,51);
            for(int j=0;j<3;j++)
            {
                var joint=h+V(-side*(.197f+j*.071f),-.075f+j*.076f,.35f);
                m.Rod(h,joint,.054f,.036f,Sand,5);
                m.Rod(joint,joint+V(-side*.373f,.471f,.306f),.039f,.001f,Lamp,5,85);
            }
        }

        static void AirShepherd(Weave m)
        {
            // A seed sac, with a cage of longitudinal ribs and filament roots.
            m.Oval(Up(.137f),V(.974f,.886f,.917f),Tin,16,12,29);
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI/7f;
                var last=Turn(a,.281f,.968f);
                for(int j=1;j<=9;j++)
                {
                    float f=j*.292f+.251f;
                    var p=Turn(a,Mathf.Sin(f)*.971f,.134f+.871f*Mathf.Cos(f));
                    p.z*=.948f;
                    m.Rod(last,p,.019f,.016f,i%2==0?Sea:Iron,5,0,false);
                    last=p;
                }
            }
            m.Rim(-.805f,-.601f,.259f,.551f,Sea,14);
            m.Rim(-.84f,-.734f,.296f,.321f,Slate,14);
            Aperture(m,V(0,-.21f,.846f),V(0,-.29f,1),.383f,Lamp);
            Veil(m,true);
        }

        static void DangerArea(Weave m,bool rush)
        {
            if(rush)
            {
                for(int side=-1;side<=1;side+=2)
                    m.Box(V(side*.956f,0,.5f),V(.087f,.02f,1),Vermilion,252);
                for(int i=0;i<8;i++)
                {
                    float f=i*.125f;
                    m.Quad(V(-.87f,0,f),V(-.87f,0,f+.044f),
                           V(.87f,0,f+.109f),V(.87f,0,f+.065f),Root,181);
                }
            }
            else
            {
                m.Band(Vector3.zero,1,.047f,Vermilion,246);
                m.Band(Vector3.zero,.923f,.094f,Ember,242,32,true);
                m.Band(Vector3.zero,.566f,.037f,Root,194,24,true);
                m.Band(Vector3.zero,.217f,.043f,Vermilion,238);
                for(int i=0;i<16;i++)
                {
                    float a=i*.392699f;
                    m.Face(Turn(a-.087f,.816f),Turn(a,.628f),Turn(a+.087f,.816f),Vermilion,244);
                }
            }
        }
    }
}
