using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        // Poses and planted feet are presentation-only. The host supplies the same
        // centre, yaw and intent as for the smaller machines.
        sealed class SpiderRig
        {
            public readonly WalkingBlade[] legs=new WalkingBlade[8];
            public Transform tail, fan, shadow;
            public float rotor, elapsed, stride, fall, travel;
            public int bossCount;
            public Vector3 origin, wreckOrigin;
            public bool airborne, rush, landing, failed, breaking, sawBreach;
            public Vector3 rest;
            public Quaternion tilt;
        }

        readonly List<Puppet> wrecks = new List<Puppet>(2);

        const float HubBase=1.594f, Hang=3.19f;

        // Staggered rows fan out from the head. Near and far knees must read
        // separately when viewed from the ground in front of the cockpit.
        static Vector3 Stance(int index,int sign)
        {
            float x=index switch { 0=>3.64f,1=>5.76f,2=>6.15f,_=>4.19f };
            float z=index switch { 0=>-5.28f,1=>-2.16f,2=>1.56f,_=>4.94f };
            return V(sign*x,0,z);
        }
        static Vector3 Socket(int index,int sign) =>
            Stance(index,sign).normalized*.396f+Up(HubBase+.131f+.024f*(index%2));

        BoxCollider BindBlade(Transform part,int id,bool shin)
        {
            var box=part.gameObject.AddComponent<BoxCollider>();
            box.isTrigger=true;
            box.center=V(0,shin?.136f:0,.506f);
            box.size=V(.423f,shin?.552f:.413f,.999f);
            targets.Add(box,id);
            return box;
        }

        Puppet MakeLeviathan(Beast b)
        {
            var v=Entity("Левиафан",b.Id,b.Pos,V(2.334f,2.596f,5.14f),Hang-1.298f);
            v.kind=b.Kind;
            v.lastHp=b.Hp;
            v.root.localRotation=Quaternion.Euler(0,b.Yaw,0);
            var rig=v.walker=new SpiderRig{airborne=b.Pos.y>.2f};
            v.body=Part("Борт 08",v.root,Shape(400,"Кабина и салон",LeviathanHull),Up(Hang),patina);
            v.paint=v.body.GetComponent<MeshRenderer>();
            rig.tail=Part("Хвостовая балка",v.body,Shape(401,"Балка",TailBoom),V(0,.271f,-2.772f),patina);
            rig.fan=Part("Винт",rig.tail,Shape(402,"Винт",TailFan),V(.24f,1.908f,-3.984f));
            Part("Втулка",v.body,Shape(403,"Втулка",RotorCrown),Up(HubBase),patina);
            // A failing pilot light far back behind the smashed windshield.
            v.sensor=Part("Кабина",v.body,Shape(406,"Внутренний свет",m=>
                m.Oval(Vector3.zero,V(1,.394f,.472f),Ember,7,4,212)),V(-.24f,-.338f,2.152f));
            Mesh shade=Shape(242,"Тень",Disc);
            rig.shadow=Part("Тень борта",v.root,shade,default,contact);
            rig.shadow.localScale=V(1.667f,1,2.684f);
            var upper=Shape(408,"Корень лопасти",m=>WingBone(m,false));
            var lower=Shape(409,"Перо лопасти",m=>WingBone(m,true));
            var bearing=Shape(410,"Шарнир",Bearing);
            for(int i=0;i<8;i++)
            {
                int side=i<4?-1:1;
                var leg=rig.legs[i]=new WalkingBlade{
                    rest=Stance(i%4,side),
                    socket=Socket(i%4,side),
                    group=(i+i/4)%2,
                    thigh=Part("Маховая лопасть",v.root,upper,default,patina),
                    shin=Part("Опорная лопасть",v.root,lower,default,patina),
                    joint=Part("Подшипник",v.root,bearing,default,patina),
                    shade=Part("Тень опоры",v.root,shade,default,contact)
                };
                leg.upperHit=BindBlade(leg.thigh,b.Id,false);
                leg.lowerHit=BindBlade(leg.shin,b.Id,true);
                leg.support=GroundContact(v.root.TransformPoint(leg.rest));
            }
            v.strip=Part("Коридор",v.root,Shape(121,"Рывок",m=>DangerArea(m,true)));
            v.cap=Part("Старт",v.root,Shape(120,"Удар",m=>DangerArea(m,false)));
            return v;
        }

        void AnimateLeviathan(Puppet v,Beast b)
        {
            var rig=v.walker;
            float dt=Mathf.Min(Time.deltaTime,.1f);
            rig.elapsed+=dt;
            float t=rig.elapsed;
            float charge=v.winding ? 1-Mathf.Clamp01(b.Timer/Mathf.Max(.05f,v.wait)) : 0;
            if(v.winding)rig.rush=(b.Aim-b.Pos).sqrMagnitude>.1f;
            float angry=b.Hp*2<=b.MaxHp?1:0;
            float pulse=S(t*3.03f+charge*charge*12);
            if(b.Hp<v.lastHp)
            {
                v.impulse=1;
                effects.Flurry(v.sensor.position,Mote.Spark,11,3.5f,2.91f);
                effects.Flurry(v.sensor.position,Mote.Scrap,4,1.78f,2.24f);
            }
            v.lastHp=b.Hp;
            v.impulse=Mathf.MoveTowards(v.impulse,0,dt*5.91f);
            v.paint.sharedMaterial=v.impulse>.638f?hitFlash:patina;
            v.recovery=Mathf.MoveTowards(v.recovery,0,dt*1.968f);
            float strike=v.recovery*v.recovery;
            float anticip=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.167f,.844f,charge));
            float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.877f,1,charge));
            float lift=anticip*(1-release);
            float cadence=rig.stride*2*Mathf.PI;
            float heave=(rig.rush?-.432f:1.065f)*lift-1.283f*strike;
            float nose=rig.rush?7f:-9f;
            float roll=3.718f*v.pace*S(cadence)+1.72f*S(2.339f*t);
            var center=Up(Hang+.117f*pulse+.114f*S(2*cadence)*v.pace+heave);
            v.body.localRotation=Quaternion.Euler(2.8f+2*S(t*1.79f)+nose*lift+8*strike-5*v.impulse,
                2.97f*S(1.54f*t)+4.41f*v.impulse,roll+1.33f*lift*S(t*46));
            // Let the cabin swing under the rotor shaft without dragging the gait.
            var hub=Up(HubBase+.14f);
            v.body.localPosition=center+hub-v.body.localRotation*hub+V(.069f*S(cadence),0,-.176f*lift);
            v.hit.center=v.body.localPosition;
            float intensity=1+charge*2+angry*.74f+v.pace*.32f;
            rig.rotor=Mathf.Repeat(rig.rotor+dt*intensity*78,360);
            rig.fan.localRotation=Quaternion.Euler(rig.rotor*5,0,0);
            v.sensor.localScale=Vector3.one*(.004f+charge*charge*(.037f+.023f*pulse));
            PlantFeet(v,dt,charge,strike,0);
            v.adjust-=dt;
            if(v.adjust<=0)
            {
                v.adjust=.211f/intensity;
                effects.Flurry(v.body.TransformPoint(V(S(t*8)>0?.84f:-.84f,1.13f,-1.54f)),
                    Mote.Steam,2,.318f,1.232f);
                if(charge>.62f) effects.Flurry(v.body.position-Up(1.06f),Mote.Dirt,2,1.2f,1.007f);
            }
        }

        void LeviathanImpact(Puppet v,Beast b)
        {
            var rig=v.walker;
            if(rig.rush)
            {
                for(int j=0;j<=9;j++)
                {
                    var pos=Vector3.Lerp(v.windStart,b.Aim,j/9f);
                    effects.Flurry(pos+Up(.21f),Mote.Dirt,4,2.638f,2.13f);
                    effects.Flurry(pos+Up(.28f),Mote.Spark,4,3.938f,3.41f);
                }
            }
            else
            {
                foreach(var leg in rig.legs)
                {
                    effects.Flurry(leg.support,Mote.Spark,5,2.54f,3.06f);
                    effects.Flurry(leg.support,Mote.Dirt,5,2.77f,2.61f);
                    effects.Ripple(leg.support,.842f,Mote.AmberRing,.274f);
                }
            }
            effects.Flurry(b.Aim+Up(.28f),Mote.Ion,20,5.72f,4.61f);
            effects.Ripple(b.Aim,b.Radius,Mote.RedRing,.498f);
            effects.Ripple(b.Aim,b.Radius*.936f,Mote.BlueRing,.696f);
        }
    }
}
