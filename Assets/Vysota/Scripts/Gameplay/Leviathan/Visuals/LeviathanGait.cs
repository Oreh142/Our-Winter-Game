using UnityEngine;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        sealed class WalkingBlade
        {
            public Transform thigh, shin, joint, shade;
            public BoxCollider upperHit, lowerHit;
            public Vector3 support, from, to, rest, socket;
            public float phase, duration, lift;
            public int group;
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
                if(v.boarding)
                {
                    var tucked=Vector3.Scale(leg.rest,V(.34f,0,.54f));
                    foot=root.TransformPoint(tucked);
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
    }
}
