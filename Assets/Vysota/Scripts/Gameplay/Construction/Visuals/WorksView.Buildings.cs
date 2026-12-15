using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class WorksView
    {
        Model MakeBuilding(Worksite b,bool preview=false)
        {
            var v=new Model{root=Node(root,"Works "+b.Kind+" "+b.Id),kind=b.Kind};
            switch(b.Kind)
            {
                case BuildingKind.Cage:MakeCage(v);break;
                case BuildingKind.Incubator:MakeIncubator(v);break;
                case BuildingKind.Fence:Art("Farm fence",v.root,V.zero,MakeFence);break;
                case BuildingKind.Barn:
                    Art("Barn",v.root,V.zero,()=>Barn(false));
                    v.door=Art("Barn shutter",v.root,At(0,2.49f,-1.92f),Shutter);
                    break;
                case BuildingKind.Shed:
                    Art("Tool shed",v.root,V.zero,()=>Barn(true));
                    v.rack=Node(v.root,"Seed drill in bay",Machinery.Rack);
                    v.rack.localRotation=Quaternion.Euler(0,180,0);
                    Art("Seed hopper",v.rack,default,Drill);
                    Art("Implement yoke",v.rack,default,DrawYoke);
                    break;
                case BuildingKind.Mill:
                    Art("Grain mill",v.root,V.zero,Mill);
                    v.rotor=Art("Mill sails",v.root,At(0,4.82f,-2.4f),Sails);
                    v.lit=Art("Grinding",v.root,At(0,1.7f,-2.34f),()=>Bar(V.zero,V.back*.16f,.17f,Ice,8,.88f));
                    break;
            }
            if(preview){Show(v.rack,false);Show(v.lit,false);return v;}
            var area=IslandPlan.Half(b.Kind);
            float height=b.Kind switch{BuildingKind.Fence=>.93f,
                BuildingKind.Cage=>1.8f,BuildingKind.Incubator=>2.18f,BuildingKind.Mill=>5.1f,_=>3.31f};
            float k=b.Kind switch{BuildingKind.Mill=>.72f,BuildingKind.Fence=>.97f,_=>.88f};
            v.hit=Box(v.root,V.up*(height*.5f),At(area.x*2*k,height,area.y*2*k));
            level.Register<Worksite>(v.hit,b.Id);
            return v;
        }
        void AnimateBuilding(Model v,Worksite b,WorldState w)
        {
            switch(b.Kind)
            {
                case BuildingKind.Incubator:case BuildingKind.Cage:DrawFacility(v,b,w);break;
                case BuildingKind.Barn:
                    bool open=w.Works.HasTractor&&IslandPlan.Distance(b,w.Tractor.Pos)<5||
                        w.Works.HasCart&&IslandPlan.Distance(b,w.Works.CartAt)<5;
                    v.door.localScale=At(1,MoveTowards(v.door.localScale.y,open?.1f:1,delta*1.65f),1);
                    break;
                case BuildingKind.Mill:
                    bool running=b.Mill.Job!=MillJob.None&&!b.Mill.Blocked;
                    v.rotor.Rotate(0,0,delta*(running?74:11),Space.Self);
                    Show(v.lit,running);break;
                case BuildingKind.Shed:
                    Show(v.rack,w.Works.Owns(Implement.Drill)&&w.Works.Tool!=Implement.Drill);
                    break;
            }
        }
        void SetUpGarage()
        {
            var pad=Node(root,"Garage",TractorActions.TractorHome);
            Art("Service markings",pad,V.zero,()=>
            {
                for(int side=-1;side<=1;side+=2)
                {
                    m.Box(At(side*1.68f,.025f,0),At(.089f,.033f,4.35f),Wheat);
                    for(int j=-4;j<=4;j++)
                        Beam(At(side*1.91f,.04f,.45f*j-.1f),At(side*2.14f,.04f,.45f*j+.1f),.055f,Sun);
                    m.Box(At(side*.75f,.016f,0),At(.52f,.025f,4.32f),Iron,Zinc);
                    for(int j=-7;j<=7;j++)
                        m.Box(At(side*.75f,.043f,.277f*j),At(.455f,.025f,.072f),Ink,Zinc);
                }
            });
            var tools=Art("Garage tools",pad,At(1.97f,0,1.44f),()=>
            {
                m.Box(V.up*.52f,At(.68f,1.04f,1.16f),Paint,Zinc);
                m.Box(V.up*1.08f,At(.79f,.13f,1.27f),Ink,Zinc);
                for(int i=0;i<3;i++)
                {
                    m.Box(At(-.345f,.26f+i*.267f,0),At(.042f,.217f,1.06f),Clay);
                    m.Box(At(-.389f,.29f+i*.267f,0),At(.072f,.057f,.52f),Brass);
                }
                Post(At(.216f,1.12f,0),1.26f,.119f,Oak);
                m.Box(At(.16f,1.98f,0),At(.14f,.93f,1.18f),Wheat,Timber);
                m.Box(At(.16f,1.98f,0),At(.17f,.82f,1.066f),Pine);
                for(int side=-1;side<2;side+=2)
                {
                    V P(float y,float z)=>At(.16f+.111f*side,1.98f+y,z);
                    Bar(P(-.25f,-.25f),P(.17f,.17f),.064f,Cream,6,.44f);
                    Bar(P(.13f,.12f),P(.295f,.09f),.063f,Cream);
                    Bar(P(.12f,.13f),P(.09f,.295f),.063f,Cream);
                }
                m.Box(At(.16f,2.5f,0),At(.63f,.11f,1.37f),Oak,Timber);
                m.Box(At(.055f,2.389f,0),At(.116f,.079f,.89f),Warm,Grain,1.1f);
            });
            var hit=Box(tools,V.up*1.24f,At(.76f,2.48f,1.22f));
            level.Register<FarmWorks>(hit,2);
            fixedHits.Add(hit);
        }

        void MakeFence()
        {
            for(int i=-1;i<=1;i+=2)
            {
                Post(At(i*1.398f,0,0),1.14f,.156f,Oak);
                m.Box(At(i*1.398f,1.14f,0),At(.214f,.113f,.213f),Pine,Zinc);
                m.Box(At(0,i==1?.82f:.41f,0),At(2.96f,.176f,.117f),Larch,Timber);
            }
            Beam(At(-1.32f,.31f,.061f),At(1.32f,.94f,.061f),.085f,Oak);
        }
        void Roof(float width,float height,float depth,float rise,int paint)
        {
            for(int s=-1;s<=1;s+=2)
            {
                V a=At(0,height+rise,0),e=At(s*width,height,0);
                var across=e-a;
                m.Block((a+e)*.5f,across*.5f,At(s*.045f,.095f,0),V.forward*depth,paint,Shingle);
                for(int i=0;i<8;i++)
                {
                    V cross=V.forward*(depth*(-1+2f*i/7))+.09f*V.up;
                    Beam(a+cross,e+cross,.062f,Ink);
                }
                for(int j=-1;j<2;j+=2)
                {
                    V cross=V.forward*(depth*j);
                    Beam(a+cross,e+cross,.144f,Wheat);
                }
                V offset=V.forward*(depth-.13f)*s;
                m.Triangle(At(-width,height,0)+offset,a+offset,At(width,height,0)+offset,Larch,Timber);
            }
            Bar(At(0,height+rise+.105f,-depth),At(0,height+rise+.105f,depth),.123f,Pine);
        }
        void Shutter()
        {
            for(int i=0;i<10;i++)m.Box(At(0,-.115f-.219f*i,0),At(2.23f,.203f,.14f),i%2==0?Pine:0x296259,Timber);
            for(int i=-1;i<=1;i+=2)Beam(At(-1.055f,-1.11f-i*.95f,-.089f),At(1.055f,-1.11f+i*.95f,-.089f),.126f,Wheat);
        }
        void Barn(bool shed)
        {
            int wall=shed?Pine:Clay;
            m.Box(At(0,.12f,0),At(5.65f,.24f,4.12f),0x66554c,Rock);
            m.Box(At(0,1.54f,1.87f),At(5.3f,2.76f,.24f),wall,Timber);
            for(int s=-1;s<2;s+=2)
            {
                m.Box(At(s*2.53f,1.51f,0),At(.26f,2.84f,3.93f),wall,Timber);
                m.Box(At(s*1.92f,1.51f,-1.79f),At(1.46f,2.78f,.21f),wall,Timber);
                for(int j=0;j<8;j++)m.Box(At(s*2.69f,1.56f,-1.82f+j*.514f),At(.1f,2.63f,.1f),Bark,Timber);
                for(int j=0;j<3;j++)Post(At(s*(j==0?1.16f:2.59f),0,j==2?1.92f:-1.92f),3,.169f,Wheat);
                m.Box(At(s*1.86f,1.79f,-1.91f),At(1.04f,1.02f,.15f),Bark,Timber);
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
                    m.Box(At(s*1.86f+i*.232f,1.79f+j*.225f,-2),At(.405f,.38f,.09f),Warm,Grain,.48f);
                m.Box(At(s*1.86f,1.24f,-2),At(1.14f,.1f,.32f),Wheat,Timber);
            }
            m.Box(At(0,2.72f,-1.91f),At(5.3f,.52f,.24f),Oak,Timber);
            m.Box(At(0,2.84f,-2.1f),At(2.38f,.3f,.15f),Pine,Zinc);
            for(int j=-4;j<=4;j++)m.Box(At(j*.245f,2.84f,-2.19f),At(.121f,.18f,.07f),Sun,Grain,.25f);
            if(shed)
            {
                for(int i=0;i<3;i++)
                {
                    V a=At(.93f,.49f+i*.55f,-1.21f);
                    Bar(a,a+V.up*.46f,.477f,Ink,12);
                    Bar(a+V.up*.44f,a+V.up*.48f,.23f,Brass);
                }
                MakeHopper();
            }
            else for(int j=-1;j<=1;j++)Crate(At(j,.245f,0));
            Roof(2.89f,3,2.167f,1.19f,shed?Paint:Pine);
        }
        void Mill()
        {
            m.Ring(V.up*.08f,V.up*4.97f,2.11f,1.33f,12,Oak,Timber);
            for(int i=0;i<12;i++)
            {
                var a=Circle(i*PI/6);
                Beam(a*2.1f,a*1.35f+V.up*5,.166f,Larch);
                if(i%2==0)m.Box(a*1.49f+V.up*3.85f,At(.49f,.78f,.49f),Warm,Grain,.63f);
            }
            for(int i=0;i<3;i++)
            {
                float y=i*1.82f+.35f;
                m.Ring(V.up*y,V.up*(y+.166f),2.16f-i*.29f,2.143f-i*.29f,12,Pine,Zinc,false);
            }
            m.Ring(V.up*4.78f,V.up*6.8f,1.89f,.26f,12,Paint,Shingle);
            m.Box(At(0,1.24f,-1.82f),At(1.8f,2.45f,.46f),Pine,Timber);
            m.Box(At(0,1.99f,-2.087f),At(2.12f,.147f,.43f),Wheat,Timber);
            Bar(At(0,4.82f,-1.27f),At(0,4.82f,-2.57f),.221f,Brass);
            MakeHopper();
        }
        void Sails()
        {
            for(int j=0;j<4;j++)
            {
                var axis=Quaternion.Euler(0,0,90*j);
                V P(float x,float y)=>axis*At(x,y,0);
                Beam(V.zero,P(0,2.73f),.124f,Bark);
                m.Face(P(.03f,.5f),P(.44f,.75f),P(.87f,2.65f),P(.03f,2.65f),Cream);
                for(int i=0;i<6;i++)Beam(P(0,.75f+i*.38f),P(.44f+.084f*i,.75f+i*.38f),.06f,Larch);
                Beam(P(.44f,.75f),P(.869f,2.66f),.052f,Bark);
            }
            Bar(V.zero,V.back*.27f,.32f,Pine);
            Bar(V.back*.27f,V.back*.36f,.175f,Sun);
        }
    }
}
