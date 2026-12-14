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
            level.Register<FarmArt>(box,id,type:typeof(Site));
            return box;
        }

        Puppet MakeLeviathan(Beast b)
        {
            var v=Entity("Leviathan",b.Id,b.Pos,V(2.334f,2.596f,5.14f),Hang-1.298f);
            v.kind=b.Kind;
            v.lastHp=b.Hp;
            v.root.localRotation=Quaternion.Euler(0,b.Yaw,0);
            var rig=v.walker=new SpiderRig{airborne=b.Pos.y>.2f};
            v.body=Part("Aircraft 08",v.root,Shape(400,"Cockpit and Cabin",LeviathanHull),Up(Hang),patina);
            v.paint=v.body.GetComponent<MeshRenderer>();
            rig.tail=Part("Tail Boom",v.body,Shape(401,"Beam",TailBoom),V(0,.271f,-2.772f),patina);
            rig.fan=Part("Propeller",rig.tail,Shape(402,"Propeller",TailFan),V(.24f,1.908f,-3.984f));
            Part("Hub",v.body,Shape(403,"Hub",RotorCrown),Up(HubBase),patina);
            // A failing pilot light far back behind the smashed windshield.
            v.sensor=Part("Cockpit",v.body,Shape(406,"Interior Light",m=>
                m.Oval(Vector3.zero,V(1,.394f,.472f),Ember,7,4,212)),V(-.24f,-.338f,2.152f));
            Mesh shade=Shape(242,"Shadow",Disc);
            rig.shadow=Part("Hull Shadow",v.root,shade,default,contact);
            rig.shadow.localScale=V(1.667f,1,2.684f);
            var upper=Shape(408,"Blade Root",m=>WingBone(m,false));
            var lower=Shape(409,"Blade Tip",m=>WingBone(m,true));
            var bearing=Shape(410,"Hinge",Bearing);
            for(int i=0;i<8;i++)
            {
                int side=i<4?-1:1;
                var leg=rig.legs[i]=new WalkingBlade{
                    rest=Stance(i%4,side),
                    socket=Socket(i%4,side),
                    group=(i+i/4)%2,
                    thigh=Part("Flapping Blade",v.root,upper,default,patina),
                    shin=Part("Support Blade",v.root,lower,default,patina),
                    joint=Part("Bearing",v.root,bearing,default,patina),
                    shade=Part("Support Shadow",v.root,shade,default,contact)
                };
                leg.upperHit=BindBlade(leg.thigh,b.Id,false);
                leg.lowerHit=BindBlade(leg.shin,b.Id,true);
                leg.support=GroundContact(v.root.TransformPoint(leg.rest));
            }
            v.strip=Part("Corridor",v.root,Shape(121,"Dash",m=>DangerArea(m,true)));
            v.cap=Part("Start",v.root,Shape(120,"Impact",m=>DangerArea(m,false)));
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
