using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    internal sealed class WellWinder
    {
        readonly WellRigView view;
        internal WellWinder(WellRigView view) => this.view=view;
        float travel;
        public static V CrankPin(FarmAnchor at)=>at.World(At(1.26f,1.57f,0));
        public static V Handle(FarmAnchor at,float degrees)=>CrankPin(at)+at.Rotation*Quaternion.AngleAxis(145+degrees,V.right)*V.up*.396f;


        internal void Draw(Worker p,float dt)
        {
            travel=p?.Depth??MoveTowards(travel,0,dt*550);
            view.Crank.localRotation=Quaternion.AngleAxis(145+travel,V.right);
            float offset=travel/WellWinch.WellTurns;
            view.Pail.localPosition=At(-.15f,1.033f-.87f*offset,-.13f);
            view.Cord.localScale=At(1,.126f+.87f*offset,1);
            view.Water.gameObject.SetActive(p?.FullBucket==true);
        }

    }
}
