using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        sealed class VacuumRig
        {
            public Transform head,fan,nozzle,field,ring,stream,spin;
            public readonly Transform[] wheels=new Transform[6],fluff=new Transform[36];
            public readonly Mesh[] faces=new Mesh[4];
            public MeshFilter eyes;
            public bool working;
        }

        Puppet MakeVacuum(Beast b)
        {
            var v=Entity("Vacuum",b.Id,b.Pos,V(2.92f,2.76f,2.4f));
            var a=v.vacuum=new VacuumRig();
            v.kind=b.Kind;
            v.lastHp=b.Hp;
            v.root.localRotation=Quaternion.Euler(0,b.Yaw,0);
            Footprint(v.root,1.94f);
            v.body=Part("Enamel",v.root,Shape(2300,"Cotton express",VacuumShell));
            v.paint=v.body.GetComponent<MeshRenderer>();
            a.nozzle=Part("Brush",v.root,Shape(2301,"Intake",VacuumNozzle),V(0,.74f,1.14f));
            a.fan=Part("Turbine",v.body,Shape(2302,"Fan",VacuumFan),Up(2.872f));
            for(int j=0;j<6;j++)
                a.wheels[j]=Part("Wheel",v.root,Shape(2303,"Wheel",VacuumWheel),V(j<3?-1.26f:1.26f,.467f,(j%3-1)*.91f));
            for(int i=0;i<4;i++)
            {
                int state=i+1;
                a.faces[i]=Shape(2304+i,"Screen",m=>VacuumFace(m,state));
            }
            a.head=Part("Eyes",v.body,a.faces[0],V(0,1.85f,1.236f));
            a.eyes=a.head.GetComponent<MeshFilter>();
            AddTelegraph(v);
            // Keep these under the puppet for automatic cleanup on death or boarding.
            a.field=Node("Airflow",v.root);
            var rules=GameRules.Current.Combat;
            a.stream=Part("Intake lane",a.field,Shape(2308,"Inflow",m=>AirSector(m,rules.VacuumCone,false)));
            a.spin=Part("Opposed jets",a.field,Shape(2309,"Outflow",m=>AirSector(m,rules.VacuumJet,true)));
            a.ring=Part("Pressure front",a.field,Shape(2310,"Wave",m=>
            {
                m.Band(Vector3.zero,1,.045f,Vermilion,242,64);
                m.Band(Up(.012f),.95f,.055f,Lamp,236,48,true);
            }));
            var puff=Shape(2311,"Tuft",m=>
            {
                m.Oval(Vector3.zero,V(.91f,.92f,.89f),Wax,6,4,115);
                m.Oval(V(.64f,-.28f,0),V(.63f,.56f,.61f),Mist,5,3,100);
                m.Oval(V(-.61f,-.17f,.16f),V(.71f,.66f,.62f),0xfdfcff,5,3,119);
            });
            for(int j=0;j<a.fluff.Length;j++)a.fluff[j]=Part("Cotton",a.field,puff);
            a.field.gameObject.SetActive(false);
            return v;
        }

        static void AirSector(Weave m,float spread,bool spin)
        {
            for(int i=0;i<(spin?2:1);i++)
            {
                Vector3 At(float yaw,float r)=>Turn((90-yaw+180*i)*Deg2Rad,r);
                for(int side=-1;side<=1;side+=2)
                {
                    var edge=At(side*spread,1);
                    m.Rod(Vector3.zero,edge,.012f,.012f,Vermilion,5,232);
                    for(int j=1;j<5;j++)
                    {
                        float r=j*.193f;
                        m.Rod(At(side*spread*.73f,r),At(0,r+(spin?.073f:-.073f)),.0065f,.0065f,Ember,4,219);
                    }
                }
                for(int j=-6;j<6;j++)
                    m.Rod(At(j*spread/6,1),At((j+1)*spread/6,1),.013f,.013f,Vermilion,4,245);

                // Mint diamonds mark safe ground on either side of the fan.
                for(int side=-1;side<=1;side+=2)
                    for(int j=0;j<3;j++)
                    {
                        float yaw=side*(spread+16+j*5);
                        float r=.42f+j*.187f;
                        m.Quad(At(yaw,r-.047f),At(yaw+4,r),At(yaw,r+.047f),At(yaw-4,r),Pool,238,true);
                    }
            }
        }

        void AnimateVacuum(Puppet v,Beast b)
        {
            var a=v.vacuum;
            float dt=Min(.1f,Time.deltaTime);
            int phase=VacuumCombat.Phase(b);
            bool attack=b.Intent==Intent.Windup;
            bool open=VacuumCombat.Overheated(b);
            float rev=attack?VacuumCombat.Charge(b):0;
            if(v.lastHp>b.Hp)
            {
                effects.Flurry(a.head.position,Mote.Spark,10,2.6f,2.4f);
                v.impulse=1;
            }
            v.lastHp=b.Hp;
            v.impulse=MoveTowards(v.impulse,0,dt*6);
            v.paint.sharedMaterial=v.impulse>.54f?hitFlash:fabric;
            a.eyes.sharedMesh=a.faces[open?3:phase-1];
            float blink=1-.92f*Clamp01(1-Abs(Repeat(clock+.3f,3.9f)-.16f)*8);
            a.head.localScale=V(1,open?1:blink,1);
            float rattle=Sin(clock*34)*rev;
            float tilt=2.9f*rev+1.22f*rattle-6*v.impulse;
            v.body.localRotation=Quaternion.Euler(open?5:tilt,0,rattle+v.pace*Sin(v.phase));
            v.body.localPosition=Up(.018f*Sin(clock*4)+.022f*rattle-(open?.1f:0));
            a.nozzle.localRotation=Quaternion.Euler(-9+rev*10+Sin(clock*5)*1.6f,Sin(clock*4)*5*(1-rev),0);
            v.angular=Repeat(v.angular+dt*(open?32:164+rev*912),360);
            a.fan.localRotation=Quaternion.Euler(0,v.angular,0);
            foreach(var wheel in a.wheels)wheel.localRotation=Quaternion.Euler(v.phase*32,0,0);

            if(a.working&&!attack&&b.Intent==Intent.Recover)
            {
                effects.Flurry(a.fan.position,Mote.Steam,14,1.5f,2.4f);
                if(phase==1)effects.Flurry(a.nozzle.position,Mote.Spark,13,2,3);
            }
            v.adjust-=dt;
            if(open&&v.adjust<=0)
            {
                v.adjust=.115f;
                effects.Flurry(a.fan.position,Mote.Steam,3,.92f,1.88f);
            }
            a.working=attack;
            a.field.gameObject.SetActive(attack);
            if(!attack)return;
            float heading=phase==3?VacuumCombat.JetYaw(b):b.Yaw;
            v.root.localRotation=Quaternion.Euler(0,heading,0);
            a.field.position=b.Pos+Up(.163f);
            a.stream.gameObject.SetActive(phase==1);
            a.spin.gameObject.SetActive(phase==3);
            a.ring.gameObject.SetActive(phase==2);
            float wave=VacuumCombat.WaveRadius(b);
            bool live=VacuumCombat.Warning(b)<=0;
            if(phase==2)
            {
                float radius=live?wave+GameRules.Current.Combat.VacuumBand:b.Radius;
                a.ring.localScale=V(radius,1,radius);
            }
            else (phase==1?a.stream:a.spin).localScale=V(b.Radius,1,b.Radius);

            // Converging cotton, a low circular wave, then two outward spirals.
            for(int i=0;i<a.fluff.Length;i++)
            {
                float t=Repeat(i*.381966f-b.Timer*(.59f+.13f*phase),1);
                float angle,r,y;
                if(phase==2)
                {
                    angle=i*2*PI/a.fluff.Length;
                    r=live?wave:1.63f+.18f*Sin(5*angle+b.Timer*9);
                    y=.1f+.08f*Sin(angle*6+b.Timer*12);
                }
                else
                {
                    float fan=Sin(i*7.79f+b.Timer*2)*VacuumCombat.Spread(b);
                    angle=(90+fan+(phase==3&&i%2==0?180:0))*Deg2Rad;
                    r=Lerp(1.76f,b.Radius,phase==1?1-t:t);
                    y=.11f+(.36f+.35f*Sin(i*31))*Sin(PI*t);
                }
                var tuft=a.fluff[i];
                tuft.localPosition=Turn(angle,r,y);
                tuft.localScale=Vector3.one*(phase==2?.133f+.055f*rev:.035f+Sin(PI*t)*(.055f+.071f*rev));
                tuft.localRotation=Quaternion.Euler(0,360*t,180*t);
            }
        }
    }
}
