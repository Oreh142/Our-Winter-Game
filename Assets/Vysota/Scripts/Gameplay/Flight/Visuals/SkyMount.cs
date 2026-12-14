using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // Riders keep the actual farm crew's oilskin, respirator, headlamp and pack.
        internal static void FlightCoat(Weave mesh)=>Coat(mesh);
        internal static void FlightHood(Weave mesh)=>Hood(mesh);
    }

    /// <summary>Ridden sky fish. The root is at the animal's centre and faces local +Z.
    /// Only the fish is scaled. The passenger and harness fittings are in world metres.</summary>
    public sealed class SkyMount : IDisposable
    {
        readonly SkyFish fish;
        readonly bool big;
        readonly float scale;
        readonly int trim;
        readonly Vector3 pelvis;
        readonly Transform harness, torso, hood, ribbonL, ribbonR;
        readonly Material fabric;
        readonly CrewHead headgear;
        readonly List<Mesh> meshes=new List<Mesh>();
        float previous=-1, swim, drive;
        bool disposed;

        public Transform Root=>fish.Root;

        public SkyMount(Transform parent,bool big)
        {
            this.big=big;
            scale=big?5f:1.85f;
            trim=big?Pool:Lamp;
            fish=new SkyFish(parent,big,big?0:1,true);
            Root.name=big?"Китолёт":"Искра";
            fish.MountBody.localScale=Vector3.one*scale;
            harness=new GameObject("Сбруя").transform;
            harness.SetParent(fish.MountBody,false);
            harness.localScale=Vector3.one/scale;
            fabric=new Material(GameConfig.Active.Shaders.FarmWeave) {name="Седельная кожа и брезент"};
            pelvis=fish.HarnessPoint(5,0,0)*scale+Up(big?.659f:.253f);
            Joint(harness,"Седло и стремена",Vector3.zero,Saddle);
            Joint(harness,"Сапоги",pelvis,RidingLegs);
            torso=Joint(harness,"Наездник",pelvis,Rider);
            hood=Joint(torso,"Капюшон",Up(.548f),FarmArt.FlightHood);
            headgear=new CrewHead(hood,Joint);
            ribbonL=Joint(torso,"Левый конец шарфа",V(-.145f,.52f,-.244f),Strip);
            ribbonR=Joint(torso,"Правый конец шарфа",V(.147f,.52f,-.244f),Strip);
            Tick(0,0);
            previous=-1;
        }

        Transform Joint(Transform parent,string name,Vector3 p,Action<Weave> build)
        {
            var shape=new Weave();
            build(shape);
            var mesh=shape.Finish(name);
            meshes.Add(mesh);
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=p;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=t.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=fabric;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return t;
        }

        void Saddle(Weave m)
        {
            // Straps seat exactly against the faceted cross-sections used by SkyFish.
            float belt=big?.104f:.059f;
            for(int ring=4;ring<=6;ring+=2)
            for(int i=0;i<12;i++)
            {
                float a=PI*i/6,b=PI*(i+1)/6;
                Vector3 start=fish.HarnessPoint(ring,a,.009f)*scale;
                Vector3 end=fish.HarnessPoint(ring,b,.009f)*scale;
                Vector3 offset=Vector3.forward*belt;
                m.Quad(start-offset,start+offset,end+offset,end-offset,Cord,0,true);
                var u=fish.HarnessPoint(ring,a,.013f)*scale;
                var v=fish.HarnessPoint(ring,b,.013f)*scale;
                m.Quad(u-offset*.67f,u-offset*.33f,v-offset*.33f,v-offset*.67f,Brass,77,true);
            }

            var seat=pelvis-Up(.14f);
            float legX=big?.377f:.495f;
            if(!big)
            {
                // The saddle's lower skirt wraps the curved back between the two belts.
                for(int ring=4;ring<6;ring++)
                for(int j=-2;j<2;j++)
                {
                    float a=j*PI/6,b=(j+1)*PI/6;
                    Vector3 p=fish.HarnessPoint(ring,a,.006f)*scale;
                    Vector3 q=fish.HarnessPoint(ring,b,.006f)*scale;
                    Vector3 r=fish.HarnessPoint(ring+1,b,.006f)*scale;
                    Vector3 u=fish.HarnessPoint(ring+1,a,.006f)*scale;
                    m.Quad(p,q,r,u,Sea,0,true);
                }
                m.Box(seat-Up(.109f),V(.474f,.137f,.527f),Tar);
                m.Box(seat-Up(.089f),V(.589f,.041f,.596f),Vermilion,64);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 front=fish.HarnessPoint(4,s*PI/6,.017f)*scale;
                Vector3 back=fish.HarnessPoint(6,s*PI/6,.017f)*scale;
                Vector3 anchor=seat+V(s*.278f,-.043f,.207f);
                Vector3 brace=seat+V(s*.278f,-.043f,-.236f);
                m.Rod(front,anchor,big?.079f:.036f,.049f,Iron,7);
                m.Rod(back,brace,big?.081f:.047f,.047f,Wood,7);
                m.Rod(front,back,big?.047f:.029f,big?.047f:.029f,Brass,6);
                if(big)
                {
                    // The broad back needs a raised wooden howdah to clear the rider's boots.
                    Vector3 foot=fish.HarnessPoint(5,.203f*s,.003f)*scale;
                    m.Rod(foot,anchor,.068f,.048f,Wood,7);
                    m.Rod(foot,brace,.068f,.048f,Wood,7);
                    m.Box(foot+Up(.084f),V(.183f,.11f,.538f),Sea);
                    m.Rod(foot+Up(.048f),foot+Up(.168f),.122f,.084f,Brass,8);
                    m.Rod(front,brace,.031f,.031f,Tin);
                    m.Rod(back,anchor,.031f,.031f,Tin);
                }
                Vector3 stirrup=pelvis+V(s*legX,-.562f,.179f);
                m.Rod(seat+V(.289f*s,-.019f,.095f),stirrup+V(.112f*s,0,0),.025f,.029f,Cord,6);
                m.Box(stirrup,V(.284f,.047f,.174f),Iron);
                m.Box(stirrup+V(.118f*s,.086f,0),V(.043f,.187f,.165f),Brass);
                // Brass medallions identify the bonded animal from the side and from above.
                Vector3 n=V(.85f*s,.526f,0);
                Vector3 p=fish.HarnessPoint(4,s*PI/3,.014f)*scale;
                float radius=big?.235f:.117f;
                m.Rod(p-n*.029f,p+n*.035f,radius,radius,Brass,10);
                m.Rod(p+n*.036f,p+n*.061f,radius*.806f,radius*.769f,Sea,10);
                Star(m,p+n*.066f,Vector3.forward,V(-.526f*s,.85f,0),radius*.681f);
                Vector3 reins=pelvis+V(.19f*s,.227f,.448f);
                Vector3 loop=(front+reins)*.5f+V(.037f*s,.044f,-.025f);
                m.Rod(front,loop,.019f,.016f,Cord);
                m.Rod(loop,reins,.016f,.016f,Cord);
                // Saddle bags are behind the knees, with contrasting straps and a buckle.
                Vector3 bag=back+V(s*.099f,.082f,-.149f);
                m.Rod(back,bag+Up(.042f),.047f,.042f,Wood,6);
                m.Rod(bag+Up(.117f),back+Up(.061f),.021f,.023f,Brass,6);
                m.Box(bag,V(.225f,.286f,.216f),Cord);
                m.Box(bag+Up(.109f),V(.231f,.098f,.232f),Wood);
                m.Box(bag+V(0,0,-.121f),V(.045f,.273f,.023f),Tar);
                m.Box(bag+V(0,.012f,-.138f),V(.076f,.061f,.017f),Brass,107);
            }
            m.Box(seat-Up(.037f),V(.632f,.104f,.653f),Wood);
            m.Box(seat+Up(.009f),V(.569f,.093f,.575f),Cord);
            m.Box(seat+V(0,.08f,-.282f),V(.585f,.214f,.094f),Tar);
            m.Rod(seat+V(-.324f,.174f,-.276f),seat+V(.324f,.174f,-.276f),.04f,.04f,Brass,8);
            m.Rod(seat+V(0,.06f,.269f),pelvis+V(0,.205f,.421f),.042f,.031f,Wood);
            m.Rod(pelvis+V(-.296f,.222f,.45f),pelvis+V(.296f,.222f,.45f),.031f,.031f,Iron,8);
        }

        void Star(Weave m,Vector3 p,Vector3 x,Vector3 y,float radius)
        {
            for(int i=0;i<8;i++)
            {
                float a=i*PI/4,b=(i+1)*PI/4;
                Vector3 tip=(x*Sin(a)+y*Cos(a))*(radius*(i%2==0?1:.34f));
                Vector3 v=(x*Sin(b)+y*Cos(b))*(radius*(i%2==0?.34f:1));
                m.Face(p,p+tip,p+v,trim,245,true);
            }
        }

        void RidingLegs(Weave m)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var hip=V(.149f*s,-.042f,0);
                var knee=V((big?.316f:.414f)*s,-.157f,.277f);
                var boot=V((big?.377f:.495f)*s,-.458f,.158f);
                m.Rod(hip,knee,.124f,.104f,Sea,8);
                m.Oval(knee,V(.106f,.109f,.103f),Sea);
                m.Rod(knee,boot,.096f,.078f,Ink,7);
                m.Rod(Vector3.Lerp(knee,boot,.219f),Vector3.Lerp(knee,boot,.342f),.109f,.11f,Tar,8);
                m.Box(boot+V(0,-.008f,.064f),V(.174f,.126f,.288f),Ink);
                m.Box(boot+V(0,-.064f,.064f),V(.181f,.032f,.299f),Tar);
            }
        }

        void Rider(Weave m)
        {
            FarmArt.FlightCoat(m);
            for(int s=-1;s<=1;s+=2)
            {
                var shoulder=V(.248f*s,.427f,0);
                var elbow=V(.348f*s,.193f,.174f);
                var palm=V(.202f*s,.223f,.441f);
                m.Oval(shoulder,V(.122f,.125f,.117f),Ochre);
                m.Rod(shoulder,elbow,.108f,.089f,Ochre,8);
                m.Rod(Vector3.Lerp(shoulder,elbow,.21f),Vector3.Lerp(shoulder,elbow,.4f),.113f,.11f,Sand,8);
                m.Oval(elbow,V(.094f,.091f,.096f),Brass);
                m.Rod(elbow,palm,.094f,.078f,Brass,8);
                m.Rod(Vector3.Lerp(elbow,palm,.712f),Vector3.Lerp(elbow,palm,.88f),.087f,.083f,Sea,8);
                m.Oval(palm,V(.081f,.081f,.086f),Cord,7,4);
                m.Box(palm+V(0,.028f,.072f),V(.107f,.068f,.034f),Wood);
            }
            m.Rim(.51f,.559f,.216f,.209f,Vermilion);
            m.Rod(V(0,.289f,-.354f),V(0,.289f,-.374f),.108f,.108f,Brass,9);
            m.Rod(V(0,.289f,-.375f),V(0,.289f,-.385f),.092f,.092f,Sea,9);
            Star(m,V(0,.289f,-.393f),Vector3.right,Vector3.up,.079f);
        }

        void Strip(Weave m)
        {
            Vector3 at=Vector3.zero;
            for(int i=0;i<7;i++)
            {
                float t=(i+1)/7f;
                Vector3 end=V(.035f*Sin(t*6.9f),.041f*Sin(8.4f*t)-t*.047f,-.759f*t);
                var width=V(.044f,.017f*Cos(7.4f*t),0);
                m.Quad(at-width,at+width,end+width,end-width,i==5?trim:Vermilion,
                    i==5?(byte)234:(byte)55,true);
                at=end;
            }
            m.Face(at+Vector3.right*.043f,at+Vector3.back*.144f,at-Vector3.right*.044f,Vermilion,51,true);
        }

        public void SetFan(bool fan,bool speaking)
        {
            if(!disposed) headgear.SetFan(fan,speaking);
        }

        public void Tick(float time,float speed)
        {
            if(disposed || !Root) return;
            float dt=previous<0?0:Clamp(time-previous,0,.15f);
            previous=time;
            drive=MoveTowards(drive,Clamp01(Abs(speed)/15),dt*3f);
            swim+=dt*(1+.73f*drive);
            fish.Tick(swim,false);
            float wave=swim*(big?1.86f:3.91f);
            torso.localRotation=Quaternion.Euler(3+5*drive+Sin(wave)*1.82f,Sin(wave*.68f)*2.6f,Sin(wave)*2.1f);
            hood.localRotation=Quaternion.Euler(-drive*6+Sin(wave*.76f)*3,Sin(time*1.34f)*14,Sin(wave*.72f)*3.2f);
            headgear.Tick(time);
            float drop=-32+36*drive;
            ribbonL.localRotation=Quaternion.Euler(drop+9*Sin(time*7.45f),21+6*Sin(time*5.21f),13*Cos(wave));
            ribbonR.localRotation=Quaternion.Euler(drop+11*Sin(time*7.45f+.8f),-18+7*Sin(time*5.68f),-17*Cos(wave));
        }

        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            fish.Dispose();
            foreach(var mesh in meshes) if(mesh) Object.Destroy(mesh);
            meshes.Clear();
            if(fabric) Object.Destroy(fabric);
        }
    }
}
