using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        static readonly V Exhaust=At(.22f,3.752f,0);

        // Motion along the railway is owned by FarmLevel.Tick. This updates only local joints.
        void FreightDetails(float seconds,float signedSpeed,bool alarm)
        {
            if(!train || !train.gameObject.activeSelf) return;
            float throttle=Clamp01(Abs(signedSpeed)/17f);
            view.Fan.localRotation=Quaternion.Euler(0,seconds*421f,0);
            view.Beacon.localRotation=Quaternion.Euler(0,seconds*274f,0);
            bool flash=alarm && Repeat(seconds,.87f)<.47f;
            if(view.Warning.gameObject.activeSelf!=flash) view.Warning.gameObject.SetActive(flash);
            if(view.Siren.gameObject.activeSelf!=alarm) view.Siren.gameObject.SetActive(alarm);
            if(alarm)
            {
                view.Siren.localRotation=Quaternion.Euler(0,seconds*233f,0);
                view.Siren.localScale=V.one*(flash?1f:.67f);
            }
            float drift=Clamp(-signedSpeed*.53f-1.32f,-11f,3.64f);
            for(int i=0;i<view.Smoke.Length;i++)
            {
                float age=Repeat(seconds*.58f+i/(float)view.Smoke.Length,1);
                float radius=(.138f+.609f*age)*(.72f+.438f*throttle)
                    *SmoothStep(0,1,Clamp01((1-age)*3.55f));
                Transform puff=view.Smoke[i];
                puff.localPosition=Exhaust+At(drift*age*age,
                    age*(2.856f+throttle*.55f),.275f*age*Sin(seconds*1.34f+i*1.23f));
                puff.localScale=At(radius*(1+throttle*.63f),radius,radius);
                puff.localRotation=Quaternion.Euler(0,i*60+seconds*29f,0);
            }
        }
    }
}
