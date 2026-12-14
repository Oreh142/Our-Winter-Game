using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmLevel
    {
        readonly Dictionary<Collider,MountKind> penHits=new Dictionary<Collider,MountKind>();
        SkyFish spark,whale;
        int paintedSlots=-1;
        float swimClock=-1;

        public int Bench(Collider c)=>!c?0:c==view.LookoutBench?1:c==view.StationBench?2:0;

        public MountKind Pen(Collider hit)=>
            hit && penHits.TryGetValue(hit,out var species)?species:MountKind.Car;

        void BindPens()
        {
            foreach(var hit in view.SparkYard.GetComponentsInChildren<Collider>())penHits.Add(hit,MountKind.Spark);
            foreach(var hit in view.WhaleYard.GetComponentsInChildren<Collider>())penHits.Add(hit,MountKind.Whale);
            view.SparkLamp.gameObject.SetActive(false);
            view.WhaleLamp.gameObject.SetActive(false);
            for(int i=0;i<view.Parking.Length;i++)view.Parking[i].gameObject.SetActive(i==0);
        }

        void DisposePens()
        {
            DisposeBuiltPens();
            spark?.Dispose();
            whale?.Dispose();
            spark=whale=null;
            penHits.Clear();
        }

        // Fill the two original homes first, then the satellite pens in build order.
        // Each mount in flight removes exactly one visual on every peer.
        public void Pens(WorldState w,float dt)
        {
            if(!root || w==null) return;
            int sparks=FishBreeding.AtHome(w,MountKind.Spark);
            int whales=FishBreeding.AtHome(w,MountKind.Whale);
            if(swimClock<0) swimClock=w.Time;
            swimClock+=Clamp(dt,0,.12f);
            SwimInPen(ref spark,false,sparks>0,view.SparkLamp);
            SwimInPen(ref whale,true,whales>0,view.WhaleLamp);
            TickBuiltPens(w,sparks-1,whales-1);
            int count=Clamp(w.Cars?.Count??0,0,view.Parking.Length);
            if(paintedSlots==count) return;
            paintedSlots=count;
            for(int i=0;i<view.Parking.Length;i++) view.Parking[i].gameObject.SetActive(i<count);
        }

        void SwimInPen(ref SkyFish fish,bool big,bool show,Transform lamps)
        {
            if(lamps.gameObject.activeSelf!=show) lamps.gameObject.SetActive(show);
            if(!show)
            {
                if(fish!=null && fish.Root.gameObject.activeSelf) fish.Root.gameObject.SetActive(false);
                return;
            }
            if(fish==null)
            {
                fish=new SkyFish(root,big,big?0:1);
                fish.Root.name=big?"Китолёт • загон":"Искра • загон";
                fish.Root.localScale=V.one*(big?.66f:1.64f);
                var body=fish.Root.gameObject.AddComponent<BoxCollider>();
                body.isTrigger=true;
                body.center=big?At(0,0,.41f):At(0,0,.082f);
                body.size=big?At(3.33f,3.02f,8.77f):At(.59f,.58f,1.758f);
                penHits[body]=big?MountKind.Whale:MountKind.Spark;
            }
            Transform tr=fish.Root;
            if(!tr.gameObject.activeSelf) tr.gameObject.SetActive(true);
            float phase=swimClock*(big?.293f:.533f)+(big?PI:0);
            float radius=big?1.17f:1.54f;
            float y=big?2.49f+.241f*Cos(phase*2):1.64f+.18f*Sin(phase*2);
            tr.localPosition=(big?view.WhaleYard.position:view.SparkYard.position)+At(Cos(phase)*radius,y,Sin(phase)*radius);
            tr.localRotation=Quaternion.Euler(Sin(phase*2)*4,-phase*Rad2Deg,big?4:8);
            fish.Tick(swimClock,false);
        }
    }
}
