using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class WorksView
    {
        sealed class School
        {
            public Transform anchor,lantern;
            public Transform[] bodies,tails;
            public int frame;
            public V center,heading=V.forward;
        }
        readonly Dictionary<int,School> shoals=new();
        readonly List<(Transform pad,MountKind kind)> fishPads=new();
        Transform ring,ringLights;
        void MakeIncubator(Model v)
        {
            Art("Brood hatchery",v.root,V.zero,()=>
            {
                m.Box(V.up*.154f,At(3.94f,.3f,2.55f),Bark,Timber);
                m.Box(V.up*.434f,At(3.72f,.286f,2.29f),Pine,Timber);
                m.Box(V.up*.638f,At(3.67f,.136f,2.23f),Pond,Grain,.37f);
                m.Box(V.up*2.057f,At(3.95f,.139f,2.59f),Pine,Zinc);
                Roof(2.03f,2.15f,1.34f,.63f,0x397c70);
                for(int s=-1;s<=1;s+=2)
                {
                    for(int j=-1;j<=1;j+=2)
                    {
                        Post(At(s*1.819f,0,j*1.095f),2.19f,.154f,Brass);
                        m.Box(At(s*1.816f,.58f,j*1.093f),At(.24f,.257f,.23f),Oak);
                    }
                    m.Box(At(0,1.973f,s*1.04f),At(3.69f,.055f,.09f),Warm,Grain,.93f);
                    m.Box(At(0,.63f,s*1.138f),At(3.82f,.118f,.14f),Wheat,Timber);
                }
                m.Box(At(0,.402f,-1.192f),At(2.74f,.224f,.097f),Ink);
                for(int i=0;i<3;i++)
                {
                    var a=At((i-1)*1.033f,1.87f,0);
                    m.Ring(a,a+V.up*.18f,.286f,.17f,10,Brass,Zinc);
                    Bar(a,a+V.down*.107f,.16f,Ice,9,1.26f);
                }
            });
            var glass=new Weave();
            glass.Box(At(0,1.33f,0),At(3.57f,1.28f,2.18f),0x4bcbc6,34);
            kit.Windows(v.root,glass);
            v.lit=Art("Eggs",v.root,At(0,1.1f,0),()=>
            {
                for(int i=0;i<12;i++)
                {
                    var a=At(Sin(i*4.67f)*1.33f,Sin(i*2.61f)*.23f,Cos(i*3.76f)*.64f);
                    m.Bulb(a,At(.122f,.169f,.126f),i%3==0?Sun:Wheat,7,Grain,0);
                    Bar(a+V.back*.088f,a+V.back*.137f,.054f,Ice,7,1.21f);
                }
            });
            v.indicator=Art("Brood level",v.root,At(-1.29f,.4f,-1.25f),()=>m.Box(V.right*1.29f,At(2.58f,.114f,.045f),Ice,Grain,.98f));
        }
        void MakeCage(Model v)
        {
            Art("Winch deck",v.root,V.zero,()=>
            {
                for(int i=-4;i<=4;i++)m.Box(At(.451f*i,.136f,0),At(.437f,.272f,2.582f),i%2==0?Larch:Oak,Timber);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(At(s*1.82f,.29f,0),At(.135f,.133f,2.63f),Iron,Zinc);
                    m.Box(At(0,.296f,s*1.13f),At(3.76f,.081f,.157f),Wheat);
                    Bar(At(s*1.7f,0,-.91f),At(s*1.7f,1.22f,-.91f),.117f,Pine);
                    Bar(At(s*1.7f,1.19f,-.91f),At(s*1.7f,1.53f,-.91f),.105f,Warm,8,1.14f);
                }
                m.Ring(V.up*.27f,V.up*.483f,.814f,.821f,12,Ink,Zinc);
                m.Ring(V.up*.474f,V.up*.627f,.736f,.7f,12,Brass,Zinc);
            });
            v.hook=Art("Swing crane",v.root,V.zero,()=>
            {
                Bar(V.up*.55f,V.up*3.56f,.189f,Pine);
                Bar(V.up*3.46f,V.up*3.78f,.224f,Brass);
                for(int j=-1;j<=1;j+=2)
                {
                    Beam(At(0,2.33f,0),At(j*.667f,.39f,0),.136f,Iron);
                    m.Box(At(j*.45f,1.07f,-.36f),At(.157f,.84f,.79f),Pine,Zinc);
                }
                Bar(At(-.59f,1.21f,-.51f),At(.59f,1.21f,-.51f),.097f,Iron);
            });
            v.rotor=Art("Cable drum",v.hook,At(0,1.23f,-.51f),()=>
            {
                Bar(V.left*.382f,V.right*.382f,.358f,Wheat,13);
                for(int i=-4;i<=4;i++)Bar(V.right*(i*.087f-.027f),V.right*(i*.087f+.027f),.376f,Larch,13);
                Bar(V.right*.53f,V.right*.59f,.47f,Paint,10);
                Beam(V.right*.645f,V.right*.645f+V.up*.43f,.068f,Brass);
            });
            v.water=Art("Lattice boom",v.hook,At(0,2.82f,0),()=>
            {
                for(int s=-1;s<=1;s+=2)
                {
                    float x=s*.183f;
                    m.Box(At(x,0,.5f),At(.104f,.134f,1),Brass,Zinc);
                    m.Box(At(x,.46f,.5f),At(.101f,.115f,1),Pine,Zinc);
                    for(int j=0;j<12;j++)
                    {
                        V p=At(x,j%2==0?0:.46f,j/12f),q=At(x,j%2==1?0:.46f,(j+1)/12f);
                        m.Block((p+q)*.5f,V.right*.035f,(p-q)*.5f,At(0,.043f,.0026f),Iron,Zinc);
                    }
                }
                m.Box(At(0,.3f,.983f),At(.57f,.64f,.037f),Paint,Zinc);
            });
            v.rope=Art("Winch cable",v.root,V.zero,()=>m.Box(V.up*.5f,At(.066f,1,.066f),Wheat));
            v.net=Art("Nursery net",v.root,V.zero,()=>
            {
                for(int i=0;i<16;i++)
                {
                    V A(int k,float y,float r)=>Circle(k*PI/8)*r+V.up*y;
                    var p=A(i,.799f,1.72f);
                    Bar(p,A(i+1,.799f,1.72f),.098f,i%2==0?Paint:Cream);
                    Bar(A(i,-1,1.346f),A(i+1,-1,1.346f),.058f,Iron,5);
                    for(int j=-1;j<=1;j+=2)Beam(p,A(i+j*3,-1,1.346f),.037f,Pond);
                    if(i%4==0)Beam(p,V.up*1.28f,.062f,Wheat);
                    Bar(A(i,-1,1.346f),V.down*1.075f,.029f,Pine,4);
                }
            });
            v.feeder=Art("Automatic feeder",v.root,At(1.18f,.28f,.45f),()=>
            {
                m.Box(At(0,.26f,0),At(.62f,.49f,.65f),Pine,Zinc);
                m.Ring(V.up*.49f,V.up*.97f,.236f,.473f,8,Brass,Zinc);
                m.Ring(V.up*.97f,V.up*1.065f,.481f,.446f,8,Paint);
                m.Box(At(0,.33f,-.345f),At(.32f,.124f,.059f),Ice,Grain,.62f);
            });
            v.spool=Art("Deep cage drive",v.hook,At(-.99f,1.21f,-.5f),()=>
            {
                Bar(V.left*.323f,V.right*.5f,.208f,Iron,10);
                for(int i=-1;i<=1;i+=2)Bar(V.right*(i*.265f),V.right*(i*.307f),.413f,Paint,12);
                for(int i=-3;i<=3;i++)Bar(V.right*(i*.076f-.034f),V.right*(i*.076f+.034f),.345f,Sun,12);
                Beam(At(-.23f,0,0),At(-.23f,-.88f,0),.12f,Pine);
            });
            v.lit=Art("Winch ready",v.hook,V.up*3.91f,()=>Bar(V.zero,V.up*.373f,.164f,Ice,9,1.71f));
        }
        void DrawFacility(Model v,Worksite b,WorldState w)
        {
            var lot=w.Fishery.Find(b.Batch);
            if(b.Kind==BuildingKind.Incubator)
            {
                Show(v.lit,lot?.Stage==LifeStage.Eggs);
                v.lit.localPosition=At(0,1.157f+Sin(time*1.8f)*.09f,0);
                Show(v.indicator,lot!=null);
                v.indicator.localScale=At(Max(.008f,lot?.Progress??0),1,1);
                return;
            }
            Show(v.feeder,w.Works.Installed(Kit.AutoFeed));
            Show(v.spool,w.Works.Installed(Kit.Deep));
            float depth=lot?.Winch??0;
            V hookPoint=SchoolFlight.Hook(b,depth);
            var radial=b.Pos.normalized;
            v.hook.rotation=Quaternion.LookRotation(radial);
            v.water.localScale=At(1,1,IslandPlots.Radius+4.1f-b.Pos.magnitude);
            v.rotor.localRotation=Quaternion.Euler(depth*113,0,0);
            v.net.position=hookPoint;
            v.net.rotation=Quaternion.Euler(0,time*3.4f,Sin(time*2.22f+b.Id)*2.4f);
            Connect(v.rope,hookPoint+V.up*1.28f,SchoolFlight.Hook(b,-1.47f));
            Show(v.lit,lot!=null&&lot.Stage is LifeStage.Waiting or LifeStage.Mature);
        }
    }
}
