using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed class BusMotion : SceneryMotion
    {
        Vector3 origin;
        int runId;
        public float Clock { get; private set; }

        internal override void Tick(WorldState world,float seconds,float dt,bool host)
        {
            var run=BusTrip.Active(world);
            if(run==null)
            {
                runId=0;
                Sample(seconds);
                return;
            }
            // The old single-mesh postcard and the detailed cabin never draw together.
            if(gameObject.activeSelf)gameObject.SetActive(false);
            if(host||runId!=run.Id||Abs(run.Elapsed-Clock)>.38f)Clock=run.Elapsed;
            else Clock=Clamp(Lerp(Clock+dt,run.Elapsed,dt*5),run.Elapsed-.14f,run.Elapsed+.13f);
            runId=run.Id;
        }
        internal override void Dispose() => runId=0;
        static V Route(float s) => At(17-.59f*s,8.4f+Sin(s*.23f)*.39f-.010f*s*s,44-.13f*s+Sin(s*.082f)*2.3f);
        internal override void Collect(FarmLayout layout) => origin=transform.localPosition-Route(Daylight.Postcard-22);
        public override void Sample(float time)
        {
            float t=Repeat(time+64,WorldQuery.DayLength)-64;
            bool show=t>=-46&&t<=89;
            if(transform.gameObject.activeSelf!=show)transform.gameObject.SetActive(show);
            if(!show)return;
            float s=t-22;
            transform.localPosition=origin+Route(s);
            transform.localRotation=Quaternion.Euler(-4+Sin(s*.21f)*3,43+22*Sin(s*.06f),.9f+2.23f*Cos(s*.21f));
        }
    }
}
