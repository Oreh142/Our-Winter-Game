using UnityEngine;
using Object = UnityEngine.Object;

namespace Vysota
{
    using static Dye;

    public sealed partial class FarmArt
    {
        void RetireLeviathan(Puppet v,bool departed)
        {
            var rig=v.walker;
            v.hit.enabled=false;
            foreach(var leg in rig.legs)
            {
                level.Unregister(leg.upperHit);
                level.Unregister(leg.lowerHit);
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
