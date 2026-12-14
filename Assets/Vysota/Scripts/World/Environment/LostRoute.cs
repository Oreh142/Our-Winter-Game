using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.CountryMesh;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        void DriftRoute(float time)
        {
            float t=Repeat(time+64,WorldQuery.DayLength)-64;
            bool show=t>=-46&&t<=89;
            if(view.Bus.gameObject.activeSelf!=show)view.Bus.gameObject.SetActive(show);
            if(!show)return;
            float s=t-22;
            view.Bus.localPosition=At(17-.59f*s,8.4f+Sin(s*.23f)*.39f-.010f*s*s,44-.13f*s+Sin(s*.082f)*2.3f);
            view.Bus.localRotation=Quaternion.Euler(-4+Sin(s*.21f)*3,43+22*Sin(s*.06f),.9f+2.23f*Cos(s*.21f));
        }
    }
}
