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

        // Contrasting enamel, hot slots and dull, jointed steel identify machines
        // in the mist. Each subassembly below pivots about its own bearing.
        static void Actuator(Weave m,Vector3 start,Vector3 end,float r,int housing)
        {
            Vector3 T(float f) => Vector3.LerpUnclamped(start,end,f);
            m.Rod(start,T(.61f),r,r,housing,7);
            m.Rod(T(.07f),T(.19f),1.11f*r,1.11f*r,Ink,7);
            m.Rod(T(.49f),T(.57f),1.12f*r,1.12f*r,Brass,7);
            m.Rod(T(.6f),end,.56f*r,.56f*r,Tin,6,18);
        }

        static void Manifold(Weave m,Vector3 p,float scale,int hue)
        {
            m.Rod(p,p+Up(.55f*scale),.101f*scale,.091f*scale,Slate,8);
            m.Rod(p+Up(.425f*scale),p+Up(.581f*scale),.127f*scale,.127f*scale,hue,8);
            m.Rod(p+Up(.58f*scale),p+Up(.598f*scale),.092f*scale,.092f*scale,Ink,8);
            for(int j=0;j<3;j++)
                m.Box(p+V(0,(.16f+j*.071f)*scale,.088f*scale),
                    V(.105f,.027f,.034f)*scale,Ember,201);
        }

        static void Crawler(Weave m)
        {
            m.Box(V(0,.017f,-.076f),V(.627f,.25f,.802f),Ink);
            m.Box(V(0,.161f,-.143f),V(.536f,.151f,.631f),Rust);
            m.Box(V(0,.152f,.219f),V(.525f,.149f,.262f),Ochre);
            m.Box(V(0,-.104f,.295f),V(.546f,.091f,.182f),Iron);
            for(int i=-2;i<=2;i++)
                m.Box(V(0,.244f,-.156f+i*.079f),V(.363f,.034f,.044f),Slate);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(V(.306f*s,.11f,-.132f),V(.134f,.19f,.63f),Brass,0,0,-s*18);
                Manifold(m,V(.225f*s,.204f,-.381f),.441f,Rust);
                m.Rod(V(.21f*s,.157f,.351f),V(.21f*s,.157f,.389f),.04f,.037f,Lamp,6,250);
                m.Box(V(.297f*s,.021f,-.489f),V(.08f,.079f,.039f),Vermilion,240);
            }
            Aperture(m,V(0,.078f,.367f),Vector3.forward,.154f);
        }

        static void ClampJaw(Weave m,int s)
        {
            var hinge=V(.136f*s,-.045f,.211f);
            m.Rod(Vector3.zero,hinge,.06f,.049f,Rust,6);
            m.Rod(hinge-Up(.057f),hinge+Up(.057f),.076f,.076f,Iron);
            m.Rod(hinge+Up(.057f),hinge+Up(.07f),.041f,.041f,Ink);
            m.Box(hinge+V(-s*.053f,.006f,.099f),V(.078f,.111f,.269f),Ochre,0,-s*37);
            for(int j=0;j<3;j++)
            {
                var p=hinge+V(-s*(.061f+.048f*j),0,.031f+.065f*j);
                m.Rod(p,p+V(-s*.097f,0,-.016f),.04f,0,Tin,4);
            }
        }

        static void Legs(Weave m,bool large,int phase)
        {
            int count=large?2:3;
            float width=large?.916f:.493f, height=large?1.54f:.374f;
            for(int i=0;i<count;i++)
            {
                float s=i%2==0?phase:-phase;
                float z=(i-(count-1)*.5f)*(large?.86f:.308f);
                var hip=V(s*width*.39f,height*.83f,z*.55f);
                var knee=V(s*width,height*(large?.72f:1.24f),z);
                var foot=V(s*width*1.14f,.04f,z*1.352f);
                var shin=Vector3.Lerp(knee,foot,.74f);
                m.Rod(hip,knee,width*.186f,width*.122f,Slate,6);
                Actuator(m,knee,shin,width*.134f,large?Rust:Iron);
                m.Rod(shin,foot,width*.079f,width*.05f,Ink,6);
                var axis=V(s*width*.175f,0,0);
                m.Rod(knee-axis,knee+axis,width*.177f,width*.177f,Ink,8);
                m.Rod(knee+axis,knee+axis*1.2f,width*.112f,width*.107f,Ochre);
                m.Box(foot+Up(width*.035f),V(.274f,.159f,.327f)*width,Slate);
                if(!large) continue;
                m.Rod(knee+Up(.134f),knee+Up(.319f),.115f,.103f,Iron);
                m.Rod(shin,foot,.116f,.15f,Rust);
                m.Box(foot+Up(.103f),V(.37f,.151f,.432f),Brass);
                m.Box(foot,V(.426f,.112f,.52f),Ink);
                m.Box(foot+Up(.065f),V(.391f,.059f,.464f),Ember,218);
            }
        }

        static void Induction(Weave m)
        {
            m.Rim(-.278f,-.095f,.166f,.367f,Sea,10);
            m.Rim(-.139f,.145f,.341f,.341f,Enamel,10);
            m.Rim(.14f,.253f,.381f,.222f,Iron,10);
            m.Rim(.223f,.389f,.131f,.103f,Sea,8);
            m.Rim(-.273f,-.218f,.224f,.245f,Pool,10,204);
            m.Rim(.302f,.361f,.151f,.15f,Brass);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                var p=Turn(a,.41f,.303f);
                var q=Turn(a+Mathf.PI/6,.41f,.303f);
                m.Rod(p,q,.025f,.025f,Ink,4);
                if(i%3==0)m.Rod(Up(.161f),p,.034f,.025f,Tin,5);
                if(i%2==0)m.Box(Turn(a,.343f,.033f),V(.062f,.104f,.062f),Pool,221);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var pivot=V(.33f*s,0,-.08f);
                var p=pivot+V(.111f*s,.021f,-.081f);
                m.Rod(pivot,p,.072f,.061f,Rust);
                m.Rod(p,p+V(.045f*s,.692f,0),.021f,.01f,Iron,4);
                m.Oval(p+V(.045f*s,.692f,0),V(.033f,.041f,.033f),Vermilion,6,3,243);
            }
            Aperture(m,V(0,.006f,.358f),Vector3.forward,.198f,Ember);
        }

        static void Impeller(Weave m)
        {
            m.Rim(-.061f,.041f,.102f,.084f,Ink);
            m.Rim(.039f,.089f,.079f,.054f,Vermilion,8,206);
            for(int i=0;i<4;i++)
            {
                float a=i*Mathf.PI*.5f;
                float rot=-i*90;
                m.Box(Turn(a,.341f),V(.584f,.035f,.107f),Iron,0,rot,-2.2f);
                m.Box(Turn(a,.631f,-.011f),V(.094f,.038f,.117f),Ochre,93,rot);
                m.Box(Turn(a,.706f,-.011f),V(.051f,.038f,.114f),Ink,0,rot);
            }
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
            // A ram suspended between four telescopic columns, crowned with two tannoys.
            m.Rim(-.193f,-.036f,.947f,.946f,Ink,12);
            m.Rim(-.036f,.188f,.925f,.671f,Rust,12);
            m.Rim(.168f,1.051f,.703f,.523f,Slate,12);
            m.Rim(.854f,.911f,.582f,.581f,Brass,12);
            m.Rim(.663f,.719f,.638f,.631f,Brass,12);
            m.Rim(1.043f,1.23f,.557f,.337f,Rust,12);
            m.Rim(-.124f,-.061f,.958f,.966f,Ember,12,176);
            m.Rim(1.221f,1.38f,.36f,.341f,Ink,12);
            m.Rim(1.361f,1.496f,.283f,.244f,Iron,12);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                m.Rod(Turn(a,.693f,.202f),Turn(a,.526f,1.012f),.052f,.046f,Tin,5);
                m.Rod(Turn(a,.78f,-.16f),Turn(a,.742f,-.332f),.082f,.056f,Iron,5);
                m.Box(Turn(a,.87f,.065f),V(.12f,.112f,.138f),i%2==0?Ochre:Tar,0,-i*30);
            }
            for(int i=-1;i<=1;i+=2)
            {
                var outlet=V(i*1.053f,1.194f,.137f);
                var mouth=V(i*1.22f,1.419f,.561f);
                m.Rod(V(i*.376f,.618f,0),outlet,.088f,.109f,Ink,6);
                m.Rod(outlet,mouth,.081f,.308f,Rust,10);
                m.Rod(mouth,Vector3.LerpUnclamped(outlet,mouth,1.08f),.324f,.324f,Brass,10);
                m.Rod(Vector3.LerpUnclamped(outlet,mouth,1.08f),Vector3.LerpUnclamped(outlet,mouth,1.1f),.268f,.268f,Ink,10);
                m.Rod(mouth,Vector3.LerpUnclamped(outlet,mouth,1.28f),.12f,.084f,Slate,8);
                Manifold(m,V(.291f*i,1.056f,-.25f),i<0?1.43f:1.07f,Brass);
                Actuator(m,V(.645f*i,.168f,.105f),V(.659f*i,-.848f,.09f),.092f,Slate);
                m.Box(V(.695f*i,.484f,.241f),V(.182f,.342f,.327f),Rust);
                for(int j=0;j<3;j++)
                    m.Box(V(.691f*i,.391f+j*.091f,.414f),V(.115f,.035f,.041f),Lamp,223);
            }
            m.Rim(-.613f,-.134f,.171f,.123f,Tin,8);
            m.Rim(-.757f,-.551f,.36f,.221f,Iron,8);
            m.Rim(-.847f,-.754f,.378f,.376f,Ember,8,207);
            Aperture(m,V(0,.486f,.665f),Vector3.forward,.396f);
        }

        static void FlyWheel(Weave m)
        {
            m.Rim(-.038f,.036f,.67f,.67f,Ink,16);
            m.Rim(.036f,.066f,.612f,.612f,Iron,16);
            m.Rim(.066f,.082f,.194f,.192f,Tar,10);
            m.Band(Up(.068f),.529f,.05f,Ember,233,24,true);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8;
                m.Box(Turn(a,.694f),V(.189f,.096f,.123f),i%2==0?Brass:Tin,0,-i*22.5f,0);
                if(i%2==0)m.Box(Turn(a,.337f,.083f),V(.25f,.066f,.061f),Ink,0,-i*22.5f);
            }
            m.Rim(.08f,.129f,.129f,.119f,Ochre,6,86);
        }

        static void Harvester(Weave m)
        {
            m.Box(Up(.199f),V(.699f,.728f,.456f),Ink);
            m.Box(Up(.393f),V(1.151f,.292f,.626f),Rust);
            m.Rim(-.848f,.259f,.193f,.308f,Slate,7);
            m.Rim(-.827f,-.701f,.244f,.244f,Vermilion,7,180);
            for(int i=0;i<10;i++)
            {
                float a=i*.628319f;
                var start=Turn(a,.379f,.217f);
                var end=Turn(a+.141f,.47f,-1.13f-.368f*Mathf.Cos(i*3.1f));
                m.Rod(start,end,.085f,.039f,i%2==1?Ink:Iron,4);
                m.Rod(end,end+Up(-.115f),.051f,.041f,i%2==1?Vermilion:Brass,5,176);
            }
            m.Rim(.412f,.918f,.194f,.13f,Tar,7);
            m.Box(V(0,1.036f,.063f),V(.65f,.627f,.488f),Slate);
            m.Box(V(0,1.363f,.111f),V(.774f,.095f,.586f),Rust);
            for(int s=-1;s<=1;s+=2)
            {
                Manifold(m,V(s*.433f,.508f,-.247f),1.392f,Iron);
                m.Box(V(.352f*s,1.124f,.359f),V(.261f,.081f,.106f),Vermilion,224,0,18*s);
                m.Box(V(.414f*s,.415f,.341f),V(.227f,.164f,.067f),Ink);
                for(int i=0;i<3;i++)
                    m.Box(V((.347f+i*.067f)*s,.415f,.39f),V(.034f,.11f,.03f),Ochre,182,0,-19);
            }
            Crescent(m,V(0,1.59f,.219f),1.19f,.83f,147,393,.235f,Iron,Lamp,156);
            Aperture(m,V(0,1.011f,.367f),Vector3.forward,.254f);
            for(int i=-2;i<=2;i++)
            {
                float x=i*.073f;
                m.Rod(V(x,.821f,.349f),V(x*.72f,.586f+Mathf.Abs(x)*.361f,.35f),.035f,.024f,Tin,5);
            }
        }

        static Vector3 Elbow(int side) => V(side*.608f,-.471f,-.46f);
        static Vector3 Arbor(int side) => V(side*.239f,-.743f,.868f);
        static void UpperArm(Weave m,int side)
        {
            var e=Elbow(side);
            Actuator(m,Vector3.zero,e,.165f,Brass);
            m.Rod(e-V(.181f,0,0),e+V(.181f,0,0),.212f,.212f,Slate,9);
            m.Rod(e+V(side*.182f,0,0),e+V(side*.209f,0,0),.146f,.146f,Rust,8);
            m.Rod(e+V(side*.209f,0,0),e+V(side*.224f,0,0),.072f,.072f,Ember,6,212);
        }

        static void Forearm(Weave m,int side)
        {
            var h=Arbor(side);
            Actuator(m,Vector3.zero,h,.109f,Iron);
            Actuator(m,V(side*.109f,.122f,0),h+V(side*.098f,.096f,.05f),.061f,Rust);
            m.Box(h,V(.31f,.257f,.362f),Ochre);
            m.Rod(h,h+Up(-.197f),.146f,.115f,Slate,8);
        }

        static void AirShepherd(Weave m)
        {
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
                m.Box(Turn(a,.956f,.12f),V(.094f,.126f,.076f),Ink,0,-i*360f/14);
                m.Box(Turn(a,.995f,.12f),V(.038f,.076f,.051f),Lamp,224, -i*360f/14);
            }
            m.Rim(.94f,1.014f,.387f,.34f,Slate,14);
            m.Rim(1.011f,1.058f,.301f,.286f,Brass,14);
            m.Rim(1.041f,1.646f,.044f,.01f,Iron,5);
            m.Rim(1.616f,1.675f,.033f,.033f,Vermilion,6,238);
            m.Rim(.051f,.075f,.992f,.992f,Ink,16);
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
