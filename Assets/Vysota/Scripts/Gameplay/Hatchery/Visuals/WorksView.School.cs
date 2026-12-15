using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class WorksView
    {
        void SetUpNursery()
        {
            foreach(var yard in level.All<FishYardView>())
            {
                var pad=Art("Fish perch",root,yard.transform.position,()=>
                {
                    for(int i=0;i<16;i++)
                    {
                        V p=Circle(i*PI/8)*1.89f,q=Circle((i+1)*PI/8)*1.89f;
                        Beam(p+V.up*.06f,q+V.up*.06f,.114f,i%2==0?Wheat:Pine);
                        if(i%4==0)
                        {
                            Post(p,.51f,.144f,Pine);
                            Bar(p+V.up*.47f,p+V.up*.61f,.114f,Ice,8,.95f);
                        }
                    }
                });
                pad.localScale=V.one*(yard.Kind==MountKind.Whale?1.62f:1);
                fishPads.Add((pad,yard.Kind));
            }
            ring=Art("School receiving ring",root,default,()=>
            {
                for(int i=0;i<32;i++)
                {
                    V A(int j)=>At(Cos(j*PI/16),Sin(j*PI/16),0)*4.5f;
                    Bar(A(i),A(i+1),.185f,i%2==0?Cream:Pine,9,.44f);
                    Bar(A(i)*.95f,A(i+1)*.95f,.069f,Ice,6,1.55f);
                }
                for(int i=-1;i<=1;i+=2)
                {
                    var q=At(i*4.47f,.03f,0);
                    m.Box(q,At(.71f,1.6f,.85f),Pine,Zinc);
                    m.Box(q+V.up*.73f,At(.8f,.25f,.94f),Sun,Grain,1.4f);
                    m.Box(q+V.down*.67f,At(.8f,.25f,.94f),Sun,Grain,1.4f);
                    Bar(q-V.up*.8f,q-V.up*1.15f,.43f,Ink);
                    Bar(q-V.up*1.14f,q-V.up*1.29f,.29f,Ice,9,1.47f);
                }
            });
            ringLights=Art("Signal chase",ring,V.zero,()=>
            {
                for(int i=0;i<6;i++)
                {
                    var q=At(Cos(i*PI/3),Sin(i*PI/3),0)*4.27f;
                    Bar(q-V.forward*.263f,q+V.forward*.263f,.147f,Warm,6,1.42f);
                }
            });
        }
        static (int main,int light,int patch) ColorLine(FishLine line)=>line switch
        {
            FishLine.Glow=>(Pond,Ice,Wheat),FishLine.Gold=>(Sun,Cream,Paint),
            FishLine.Frost=>(0x78b8cf,0xabe8ff,0x514781),FishLine.Whale=>(0x415e7a,Ice,Pond),
            FishLine.Ironback=>(Iron,Sun,Paint),_=>(0xe27531,Warm,0x9d3444)
        };
        void Body(FishLine line)
        {
            var color=ColorLine(line);
            m.Bulb(V.zero,At(.235f,.255f,.522f),color.main,8,Grain,0);
            m.Bulb(At(0,-.084f,.055f),At(.21f,.184f,.413f),Wheat,7,Grain,0);
            m.Triangle(At(0,.14f,.17f),At(0,.383f,-.18f),At(0,.129f,-.35f),color.patch);
            for(int j=-1;j<=1;j+=2)
            {
                Bar(At(.098f*j,.067f,.293f),At(.193f*j,.067f,.293f),.068f,Ink,8);
                Bar(At(.191f*j,.067f,.3f),At(.203f*j,.067f,.3f),.043f,color.light,6,1.1f);
                m.Triangle(At(.167f*j,0,.113f),At(.474f*j,-.046f,-.26f),At(.199f*j,-.096f,-.143f),color.patch);
                for(int i=0;i<4;i++)
                    m.Box(At(j*(.234f-.01f*i),.021f,.098f-i*.11f),At(.033f,.054f,.071f),color.light,Grain,1.33f);
            }
        }
        School SpawnSchool(Brood lot)
        {
            var s=new School{anchor=Node(root,"Farm school"),center=lot.Center,bodies=new Transform[lot.Count],tails=new Transform[lot.Count]};
            var line=lot.Line;
            for(int i=0;i<lot.Count;i++)
            {
                s.bodies[i]=Art("Fry "+line,s.anchor,default,()=>Body(line));
                s.tails[i]=Art("Caudal fin "+line,s.bodies[i],V.back*.372f,()=>
                {
                    var color=ColorLine(line);
                    for(int j=-1;j<=1;j+=2)
                    {
                        m.Triangle(V.zero,At(0,j*.253f,-.39f),V.back*.268f,color.patch,Leaf,0,.38f);
                        Bar(V.zero,At(0,j*.25f,-.39f),.024f,color.light,5,.93f);
                    }
                });
            }
            s.lantern=Art("Moon lantern",s.anchor,default,()=>
            {
                m.Ring(V.down*.286f,V.up*.313f,.226f,.226f,8,Ice,Grain,true,0,1.52f);
                for(int j=-1;j<=1;j+=2)Bar(V.up*j*.26f,V.up*j*.353f,.284f,Brass);
                for(int j=0;j<4;j++)Bar(Circle(j*PI*.5f)*.229f-V.up*.274f,Circle(j*PI*.5f)*.229f+V.up*.325f,.023f,Pine);
                Beam(V.zero,V.forward*2.5f,.042f,Wheat);
            });
            return s;
        }
        void DrawNursery(WorldState w,Worker viewer)
        {
            foreach(var pad in fishPads)Show(pad.pad,FishBreeding.CountPets(w,pad.kind)>0);
            bool guide=false;
            foreach(var lot in w.Fishery.Batches)
            {
                if(lot.Stage==LifeStage.Eggs)continue;
                if(lot.Winch>2&&viewer!=null&&(viewer.Pos-lot.Center).sqrMagnitude<28*28)
                    Shader.SetGlobalFloat("_ChaseCloud",1);
                if(!shoals.TryGetValue(lot.Id,out var s))shoals.Add(lot.Id,s=SpawnSchool(lot));
                s.frame=frame;
                var home=w.Works.Find(lot.Facility);
                var pilot=WorldQuery.Player(w,lot.Pilot);
                bool flying=lot.InFlight,small=lot.Stage==LifeStage.Fry;
                guide|=pilot!=null;
                if(viewer!=null&&viewer.Flying&&lot.Stage==LifeStage.Mature)guide=true;
                Show(s.lantern,pilot!=null);
                if(pilot!=null)s.lantern.SetPositionAndRotation(SchoolFlight.Lamp(pilot),Quaternion.Euler(0,pilot.Yaw,0));
                V center=small?home.Pos+V.up*1.28f:lot.Center;
                var motion=center-s.center;
                if(motion.sqrMagnitude>32*32)s.center=center;
                else s.center=V.Lerp(s.center,center,1-Exp(-delta*12));
                if(motion.sqrMagnitude>.0025f)s.heading=V.Slerp(s.heading,motion.normalized,1-Exp(-delta*8));
                float size=small?.43f:lot.Stage==LifeStage.Waiting?.56f:.51f+.49f*lot.Progress;
                if(lot.Species==MountKind.Whale)size*=1.49f;
                var tangent=V.Cross(s.heading,V.up).normalized;
                for(int i=0;i<lot.Count;i++)
                {
                    float phase=time*(flying?3.77f:1.02f)+i*2*PI/lot.Count;
                    V dir,point;
                    if(!flying)
                    {
                        dir=Circle(phase+PI*.5f);
                        point=s.center+V.Scale(Circle(phase),small?At(1.32f,1,.644f):V.one*(.99f+.19f*Sin(i*1.47f)));
                        point.y+=Sin(time*2.13f+i*1.347f)*(small?.193f:.441f);
                        if(small)dir.y=Cos(phase)*.13f;
                    }
                    else
                    {
                        dir=s.heading+tangent*(.29f*Sin(phase));
                        point=s.center+tangent*((i%3-1)*1.15f+.174f*Sin(phase))+V.up*(.61f*Sin(phase*.74f+i));
                        point-=s.heading*(.71f*i+(i<lot.Followers?0:5.14f));
                    }
                    var body=s.bodies[i];
                    body.SetPositionAndRotation(point,Quaternion.LookRotation(dir));
                    body.localScale=V.one*size*(.85f+.15f*Cos(i));
                    s.tails[i].localRotation=Quaternion.Euler(0,Sin(phase*5.7f)*32,0);
                }
            }
            gone.Clear();
            foreach(var row in shoals)if(row.Value.frame!=frame)gone.Add(row.Key);
            foreach(int id in gone){Object.Destroy(shoals[id].anchor.gameObject);shoals.Remove(id);}
            Show(ring,guide);
            if(guide)
            {
                ring.position=SchoolFlight.Ring(w);
                ringLights.localRotation=Quaternion.Euler(0,0,time*48);
            }
        }
    }
}
