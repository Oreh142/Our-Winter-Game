using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    internal sealed partial class FishPens : System.IDisposable
    {
        readonly FarmLevel level;
        readonly PenGroupView view;
        readonly Transform root;
        readonly FishYardView[] yards;
        readonly SkyFish[][] residents;
        float swimClock=-1;

        internal FishPens(PenGroupView view,FarmLevel level)
        {
            this.view=view;this.level=level;
            root=level.Root;
            yards=level.All<FishYardView>();
            residents=new SkyFish[yards.Length][];
            for(int i=0;i<yards.Length;i++)
            {
                var yard=yards[i];
                residents[i]=new SkyFish[yard.Places.Length];
                yard.Lamps.gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            DisposeBuiltPens();
            foreach(var group in residents)foreach(var fish in group)fish?.Dispose();
        }

        internal void Tick(WorldState w,float dt)
        {
            int sparks=FishBreeding.AtHome(w,MountKind.Spark);
            int whales=FishBreeding.AtHome(w,MountKind.Whale);
            if(swimClock<0)swimClock=w.Time;
            swimClock+=Clamp(dt,0,.12f);
            for(int i=0;i<yards.Length;i++)
            {
                var yard=yards[i];
                bool big=yard.Kind==MountKind.Whale;
                int present=big?whales:sparks;
                if(yard.Lamps.gameObject.activeSelf!=(present>0))yard.Lamps.gameObject.SetActive(present>0);
                for(int j=0;j<yard.Places.Length;j++)
                    SwimInPen(ref residents[i][j],big,j<present,yard.Places[j],j,yard);
                if(big)whales-=yard.Places.Length;
                else sparks-=yard.Places.Length;
            }
            TickBuiltPens(w,sparks,whales);
        }

        void SwimInPen(ref SkyFish fish,bool big,bool show,Transform place,int index,FishYardView yard)
        {
            if(!show)
            {
                if(fish!=null && fish.Root.gameObject.activeSelf) fish.Root.gameObject.SetActive(false);
                return;
            }
            if(fish==null)
            {
                fish=new SkyFish(root,big,big?0:1);
                fish.Root.name=big?"Whale in Pen":"Spark in Pen";
                fish.Root.localScale=V.one*(big?.66f:1.64f);
                var body=fish.Root.gameObject.AddComponent<BoxCollider>();
                body.isTrigger=true;
                body.center=big?At(0,0,.41f):At(0,0,.082f);
                body.size=big?At(3.33f,3.02f,8.77f):At(.59f,.58f,1.758f);
                level.RegisterResident(body,yard.Zones[0]);
            }
            Transform tr=fish.Root;
            if(!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            float phase=swimClock*(big?.293f:.533f)+(big?PI:0)+index*PI;
            float radius=big?1.17f:1.54f;
            float y=big?2.49f+.241f*Cos(phase*2):1.64f+.18f*Sin(phase*2);
            tr.position=place.TransformPoint(At(Cos(phase)*radius,y,Sin(phase)*radius));
            tr.rotation=place.rotation*Quaternion.Euler(Sin(phase*2)*4,-phase*Rad2Deg,big?4:8);
            fish.Tick(swimClock,false);
        }
    }
}
