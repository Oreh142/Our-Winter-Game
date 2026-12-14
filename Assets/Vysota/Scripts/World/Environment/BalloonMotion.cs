using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class BalloonMotion : SceneryMotion
    {
        public float Phase;
        Vector3 mooring;
        Vector3 Offset(float seconds)
        {
            float t=seconds*PI/30+Phase;
            return new Vector3(Sin(t)*3.2f,Sin(2*t)*1.45f,Cos(t)*2.3f);
        }
        internal override void Collect(FarmLayout layout) => mooring=transform.localPosition-Offset(Daylight.Postcard);
        public override void Sample(float seconds)
        {
            float t=seconds*PI/30+Phase;
            transform.localPosition=mooring+Offset(seconds);
            transform.localRotation=Quaternion.Euler(0,seconds*1.5f,Sin(t*2)*4.2f);
        }
    }
}
