using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;

namespace Vysota
{
    public sealed class FreightTrainView : MonoBehaviour
    {
        static readonly V Exhaust=At(.22f,3.752f,0);

        public Transform Fan,Beacon,Warning,Siren;
        public Transform[] Smoke;

        internal void Validate()
        {
            void Check(Transform part,string field)
            {
                if(!part || !part.IsChildOf(transform))throw new System.InvalidOperationException(name+" · "+field);
            }
            Check(Fan,nameof(Fan));
            Check(Beacon,nameof(Beacon));
            Check(Warning,nameof(Warning));
            Check(Siren,nameof(Siren));
            if(Smoke?.Length!=6)throw new System.InvalidOperationException(name+" · Smoke");
            foreach(var puff in Smoke)Check(puff,nameof(Smoke));
        }

        internal void FreightDetails(float seconds,float signedSpeed,bool alarm)
        {
            float throttle=Clamp01(Abs(signedSpeed)/17f);
            Fan.localRotation=Quaternion.Euler(0,seconds*421f,0);
            Beacon.localRotation=Quaternion.Euler(0,seconds*274f,0);
            bool flash=alarm && Repeat(seconds,.87f)<.47f;
            if(Warning.gameObject.activeSelf!=flash) Warning.gameObject.SetActive(flash);
            if(Siren.gameObject.activeSelf!=alarm) Siren.gameObject.SetActive(alarm);
            if(alarm)
            {
                Siren.localRotation=Quaternion.Euler(0,seconds*233f,0);
                Siren.localScale=V.one*(flash?1f:.67f);
            }
            float drift=Clamp(-signedSpeed*.53f-1.32f,-11f,3.64f);
            for(int i=0;i<Smoke.Length;i++)
            {
                float age=Repeat(seconds*.58f+i/(float)Smoke.Length,1);
                float radius=(.138f+.609f*age)*(.72f+.438f*throttle)
                    *SmoothStep(0,1,Clamp01((1-age)*3.55f));
                Transform puff=Smoke[i];
                puff.localPosition=Exhaust+At(drift*age*age,
                    age*(2.856f+throttle*.55f),.275f*age*Sin(seconds*1.34f+i*1.23f));
                puff.localScale=At(radius*(1+throttle*.63f),radius,radius);
                puff.localRotation=Quaternion.Euler(0,i*60+seconds*29f,0);
            }
        }
    }
}
