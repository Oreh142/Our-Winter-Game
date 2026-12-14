using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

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

        sealed class WalkingBlade
        {
            public Transform thigh, shin, joint, shade;
            public BoxCollider upperHit, lowerHit;
            public Vector3 support, from, to, rest, socket;
            public float phase, duration, lift;
            public int group;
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

        // Never sample the visual rig itself, other creatures or the players'
        // picking volumes. Only a planted foot needs a new terrain query.
        static Vector3 GroundContact(Vector3 p)
        {
            p.y=0;
            p=Vector3.ClampMagnitude(p,31.35f);
            if(Physics.Raycast(p+Up(.524f),Vector3.down,out RaycastHit hit,1.158f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && hit.normal.y>.661f)
                p.y=hit.point.y;
            return p+Up(.023f);
        }

        static void Span(Transform spar,Vector3 from,Vector3 to,Vector3 pivot)
        {
            var axis=to-from;
            spar.SetPositionAndRotation(from,Quaternion.LookRotation(axis,Vector3.Cross(axis,pivot)));
            spar.localScale=V(1,1,axis.magnitude);
        }

        // Two-link IK. The pole is the projection of up onto the plane of the
        // joint. Contact with the ground determines the final blade span.
        static Vector3 RaisedKnee(Vector3 hip,Vector3 foot,Vector3 outward,float compression,out Vector3 pivot)
        {
            var reach=foot-hip;
            float length=Mathf.Max(.003f,reach.magnitude);
            var axis=reach/length;
            pivot=Vector3.Cross(Vector3.up,axis);
            if(pivot.sqrMagnitude<.009f) pivot=Vector3.Cross(Vector3.up,outward);
            pivot.Normalize();
            var up=Vector3.Cross(axis,pivot).normalized;
            const float thigh=5.03f, shin=7.64f;
            float along=(thigh*thigh+length*length-shin*shin)/(2*length);
            along=Mathf.Clamp(along,.058f*length,.66f*length);
            float height=Mathf.Sqrt(Mathf.Max(.294f,thigh*thigh-along*along));
            return hip+axis*along+up*(height*compression);
        }

        const float RushDisplay=.171f;

        static void FollowLeviathan(Puppet v,Beast b)
        {
            var rig=v.walker;
            if(v.winding && b.Intent==Intent.Recover && rig.rush)
            {
                rig.travel=RushDisplay;
                rig.origin=v.root.localPosition;
                v.velocity=Vector3.zero;
            }
            if(rig.travel<=0)
            {
                Follow(v,b.Pos,b.Yaw,3.73f);
                return;
            }
            // A dash can span several snapshots' worth of normal movement.
            // Let its silhouette traverse the marked lane, including long dashes.
            rig.travel=Mathf.Max(0,rig.travel-Mathf.Min(Time.deltaTime,.086f));
            float progress=1-rig.travel/RushDisplay;
            v.root.localPosition=Vector3.Lerp(rig.origin,b.Pos,Mathf.SmoothStep(0,1,progress));
        }

        void PlantFeet(Puppet v,float dt,float charge,float strike,float collapse)
        {
            var rig=v.walker;
            var root=v.root;
            float y=root.position.y;
            bool grounded=y<.09f;
            float swingSpeed=1.49f+.563f*v.pace;
            rig.stride=Mathf.Repeat(rig.stride+dt*swingSpeed,1);
            Vector3 lead=Vector3.ClampMagnitude(v.velocity*.19f,.696f);
            lead.y=0;
            for(int i=0;i<8;i++)
            {
                var leg=rig.legs[i];
                var target=root.TransformPoint(leg.rest);
                target.y=0;
                var delta=target-leg.support;
                delta.y=0;
                float gap=delta.magnitude;
                int file=i%4;
                bool ahead=file>=2;
                bool stepping=Mathf.Repeat(rig.stride+.5f*leg.group+.039f*file,1)<.364f;
                bool fullStride=!v.winding && strike<.28f && !rig.failed;
                if(gap>3.81f || !grounded || rig.travel>0)
                {
                    leg.support=GroundContact(target);
                    leg.duration=0;
                }
                else if(leg.duration<=0 && fullStride && ((stepping && gap>.365f)||gap>1.732f))
                {
                    leg.from=leg.support;
                    leg.to=GroundContact(target+lead);
                    leg.phase=0;
                    leg.duration=gap>1.732f?.132f:.244f-.061f*v.pace;
                    leg.lift=Mathf.Clamp(gap*.47f,.318f,.732f);
                }

                float toe=0;
                if(leg.duration>0)
                {
                    leg.phase=Mathf.Min(1,leg.phase+dt/leg.duration);
                    leg.support=Vector3.Lerp(leg.from,leg.to,Mathf.SmoothStep(0,1,leg.phase));
                    toe=leg.lift*S(Mathf.PI*leg.phase);
                    if(leg.phase>=1)
                    {
                        leg.duration=0;
                        if(grounded && !rig.failed) effects.Flurry(leg.support,Mote.Dirt,2,.86f,.941f);
                    }
                }
                Vector3 foot=leg.support;
                var outward=root.TransformDirection(leg.rest.normalized);
                float heave=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.23f,.76f,charge));
                heave*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.841f,1,charge));
                if(rig.rush) heave*=.41f;
                if(rig.travel>0)
                {
                    float flight=S(Mathf.PI*rig.travel/RushDisplay);
                    foot-=root.forward*(.958f*flight);
                    toe+=.651f*flight;
                }
                if(ahead)
                {
                    toe+=heave*(file==3?1.732f:.824f);
                    foot+=outward*heave*.21f;
                }
                float lift=Mathf.Max(0,y-.084f);
                toe+=lift*.597f;
                foot-=outward*(lift*.349f);
                foot.y+=toe;
                if(rig.failed)
                {
                    float fold=Mathf.Clamp01(collapse*1.49f-.036f*(i%4));
                    foot=Vector3.Lerp(foot,root.position+outward*1.546f+Up(.063f),fold);
                }
                var hip=v.body.TransformPoint(leg.socket);
                float bend=Mathf.Max(.093f,1-.512f*strike-.869f*collapse);
                // Stagger adjacent pivots so the eight blades stay legible head-on.
                float stagger=file switch {0=>.63f,1=>.75f,2=>.95f,_=>1.092f};
                var knee=RaisedKnee(hip,foot,outward,bend*stagger,out var pivot);
                Span(leg.thigh,hip,knee,pivot);
                Span(leg.shin,knee,foot,pivot);
                leg.joint.SetPositionAndRotation(knee,Quaternion.LookRotation(Vector3.Cross(pivot,Vector3.up),Vector3.up));
                leg.shade.position=V(foot.x,leg.support.y,foot.z);
                float shadow=.292f/(1+toe*1.5f);
                leg.shade.localScale=V(shadow,1,shadow*.682f);
            }
            rig.shadow.position=V(root.position.x,.012f,root.position.z);
            if(grounded && rig.airborne)
            {
                foreach(var l in rig.legs) effects.Flurry(l.support,Mote.Dirt,3,1.441f,1.678f);
                effects.Ripple(root.position,3.876f,Mote.AmberRing,.439f);
            }
            rig.airborne=!grounded;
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

        void RetireLeviathan(Puppet v,bool departed)
        {
            var rig=v.walker;
            v.hit.enabled=false;
            foreach(var leg in rig.legs)
            {
                targets.Remove(leg.upperHit);
                targets.Remove(leg.lowerHit);
                leg.upperHit.enabled=leg.lowerHit.enabled=false;
            }
            if(departed)
            {
                effects.Flurry(v.body.position,Mote.Steam,17,2.91f,1.35f);
                Object.Destroy(v.root.gameObject);
                return;
            }
            v.cap.gameObject.SetActive(false);
            v.strip.gameObject.SetActive(false);
            v.warning.gameObject.SetActive(false);
            v.focus.gameObject.SetActive(false);
            rig.failed=true;
            rig.travel=0;
            rig.wreckOrigin=v.root.position;
            rig.rest=v.body.localPosition;
            rig.tilt=v.body.localRotation;
            v.paint.sharedMaterial=patina;
            effects.Flurry(v.sensor.position,Mote.Ion,18,3.271f,2.871f);
            effects.Flurry(v.body.position+Up(1),Mote.Scrap,14,2.831f,3.747f);
            wrecks.Add(v);
        }

        void TickWrecks()
        {
            float dt=Mathf.Min(Time.deltaTime,.1f);
            for(int j=wrecks.Count-1;j>=0;j--)
            {
                var v=wrecks[j];
                var rig=v.walker;
                rig.fall+=dt;
                float t=rig.fall;
                float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.125f,.81f,t));
                float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.983f,1.54f,t));
                v.body.localPosition=Vector3.Lerp(rig.rest,Up(.89f),fall)+Up(.171f*S(t*17)*(1-fall));
                v.body.localRotation=Quaternion.Slerp(rig.tilt,Quaternion.Euler(-5,6,28),fall);
                rig.rotor+=dt*566f*(1-fall);
                rig.fan.localRotation=Quaternion.Euler(7*rig.rotor,0,0);
                rig.tail.localRotation=Quaternion.Euler(-18*fall,21*fall,5*fall);
                v.sensor.localScale=Vector3.one*Mathf.Max(.001f,.093f*(1-fall));
                if(fade<=0) PlantFeet(v,dt,0,0,fall);
                if(!rig.landing && t>.597f)
                {
                    rig.landing=true;
                    foreach(var leg in rig.legs) effects.Flurry(leg.support,Mote.Dirt,5,2.34f,2.71f);
                    effects.Ripple(v.root.position,4.572f,Mote.AmberRing,.49f);
                }
                if(!rig.breaking && t>.959f)
                {
                    rig.breaking=true;
                    Breakdown(v);
                    effects.Flurry(v.body.position+Up(.45f),Mote.Ion,22,4.68f,4.15f);
                }
                if(t>=1.54f)
                {
                    Object.Destroy(v.root.gameObject);
                    wrecks.RemoveAt(j);
                }
                else if(fade>0)
                {
                    // Fold the wreck into the luminous ground scar.
                    v.root.position=rig.wreckOrigin-Up(2.734f*fade);
                    if(fade>.58f) v.root.localScale=Vector3.one*Mathf.Max(.014f,1-(fade-.58f)*2.34f);
                }
            }
        }
    }
}
