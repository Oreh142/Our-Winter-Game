using System.Collections.Generic;
using UnityEngine;
using static Vysota.CountryMesh;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class WorksView
    {
        sealed class Depot
        {
            public StationView station;
            public Transform store, lamp, fill, stop, locomotive,fan,beacon,siren, stacks, extraEngine;
            public V original,fanAt,beaconAt,sirenAt;
            public Transform[] cars=new Transform[3],tanks=new Transform[3],crates=new Transform[6];
            public int tier=-1;
        }
        readonly List<Depot> yards=new();

        static Transform CopyCar(Transform source,Transform parent,string name,float center)
        {
            if(!source||!source.TryGetComponent<MeshFilter>(out var shape))return null;
            var t=Node(parent,name,At(center,0,0));
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=shape.sharedMesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<MeshRenderer>().sharedMaterials;
            return t;
        }
        void SetUpFreight()
        {
            foreach(var station in level.All<StationView>())
            {
                var depot=new Depot {station=station};
                yards.Add(depot);
                var store=depot.store=Node(root,"Freight Exchange");
                store.SetPositionAndRotation(Freight.Warehouse(station.Frame),station.Frame.Rotation);
                Art("Warehouse",store,default,WarehouseModel);
                var hit=Box(store,At(0,1.45f,0),At(4.31f,2.91f,1.73f));
                level.Register<FarmTrade>(hit,station.ObjectId);fixedHits.Add(hit);
                depot.lamp=Art("Platform light",store,At(-1.91f,3.45f,-.89f),
                    ()=>m.Box(V.zero,At(.25f,.42f,.19f),Ice,Grain,1.4f));
                depot.stop=Art("Platform closed",store,At(-1.91f,3.45f,-.89f),
                    ()=>m.Box(V.zero,At(.25f,.42f,.19f),Paint,Grain,1.1f));
                depot.fill=Art("Freight gauge",store,At(1.96f,.39f,-.924f),
                    ()=>m.Box(V.up*.7f,At(.135f,1.4f,.076f),Sun,Grain,.86f));
                for(int i=0;i<6;i++)
                    depot.crates[i]=Art("Freight cases",store,At((i%3-1)*1.07f,.29f+.66f*(i/3),-.07f),()=>Crate(V.zero,.84f));
                for(int i=0;i<3;i++)
                {
                    depot.tanks[i]=Art("Elevator extension",store,At((i-1)*1.19f,2.77f,.27f),()=>
                    {
                        m.Ring(At(0,.05f,0),At(0,1.65f,0),.49f,.49f,12,Iron,Zinc);
                        for(int n=0;n<4;n++)m.Ring(At(0,n*.41f+.26f,0),At(0,n*.41f+.36f,0),.51f,.51f,12,n==3?Sun:Pine);
                        m.Ring(At(0,1.67f,0),At(0,1.99f,0),.55f,.1f,12,Paint,Zinc);
                    });
                }
                var train=station.Train;
                var parent=train.transform;
                // The coupler shared with the flatcar stays fixed. The nose extends forward.
                depot.locomotive=parent.Find("TEM2");
                if(!depot.locomotive)continue;
                depot.original=depot.locomotive.localPosition;
                depot.fan=train.Fan;depot.fanAt=train.Fan.localPosition;
                depot.beacon=train.Beacon;depot.beaconAt=train.Beacon.localPosition;
                depot.siren=train.Siren;depot.sirenAt=train.Siren.localPosition;
                for(int i=0;i<3;i++)
                {
                    string prefab=i==1?"Tanker":"Boxcar";
                    depot.cars[i]=CopyCar(parent.Find(prefab),parent,"Extra "+prefab,-38.99f-i*9.47f);
                }
                depot.extraEngine=CopyCar(depot.locomotive,parent,"Leading locomotive",18.62f);
                depot.stacks=Art("Turbo Stack",store,default,()=>
                {
                    for(int i=-1;i<=1;i+=2)
                    {
                        V q=At(-2,3.79f,i*.74f);
                        m.Box(q+At(0,.28f,0),At(1.34f,.56f,.58f),Pine,Zinc);
                        m.Box(q+At(0,.59f,0),At(1.29f,.08f,.62f),Sun);
                        for(int j=-1;j<=1;j+=2)
                        {
                            V a=q+At(.36f*j,.6f,0);
                            Bar(a,a+V.up*.45f,.181f,Ink);
                            Bar(a+V.up*.34f,a+V.up*.445f,.201f,Brass);
                        }
                    }
                });
                depot.stacks.SetParent(depot.locomotive,false);
            }
        }
        static void Engine(Depot data,int grade)
        {
            if(!data.locomotive||data.tier==grade)return;
            data.tier=grade;
            float stretch=1+.14f*grade,lift=1+.062f*grade;
            data.locomotive.localScale=At(stretch,lift,1+.018f*grade);
            V Extend(V p)=>At((p.x+6.59f)*stretch-6.59f,p.y*lift,p.z);
            data.locomotive.localPosition=Extend(data.original);
            data.fan.localPosition=Extend(data.fanAt);
            data.beacon.localPosition=Extend(data.beaconAt);
            data.siren.localPosition=Extend(data.sirenAt);
            for(int j=0;j<3;j++)Show(data.cars[j],j<grade);
            Show(data.extraEngine,grade==3);
            Show(data.stacks,grade>=1);
        }
        void DrawFreight(WorldState w)
        {
            foreach(var d in yards)
            {
                var board=w.Trade;
                bool active=d.station.ObjectId==w.DispatchDepot;
                Engine(d,active&&w.Dispatch>WorldQuery.TrainDuration*.5f?board.Outgoing:board.Engine);
                float ratio=(float)board.Used/board.Capacity;
                d.fill.localScale=At(1,Max(.006f,ratio),1);
                for(int j=0;j<6;j++)Show(d.crates[j],j<CeilToInt(ratio*6));
                for(int j=0;j<3;j++)Show(d.tanks[j],j<board.Level);
                bool ready=Freight.Standing(w)&&!board.Hold;
                Show(d.lamp,ready);Show(d.stop,!ready);
            }
        }
        void ReleaseFreight()
        {
            foreach(var d in yards)
            {
                Engine(d,0);
                foreach(var t in d.cars)if(t)Object.Destroy(t.gameObject);
                if(d.stacks)Object.Destroy(d.stacks.gameObject);
                if(d.extraEngine)Object.Destroy(d.extraEngine.gameObject);
            }
            yards.Clear();
        }

        void WarehouseModel()
        {
            m.Box(At(0,.145f,0),At(4.56f,.29f,1.97f),Bark,Timber);
            m.Box(At(0,1.35f,.68f),At(4.16f,2.41f,.17f),Pine,Timber);
            m.Box(At(0,1.01f,.49f),At(3.73f,1.8f,.16f),Bark,Timber);
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(At(side*2.01f,1.24f,0),At(.22f,2.48f,1.78f),Pine,Timber);
                m.Box(At(side*1.992f,1.2f,-.89f),At(.21f,2.21f,.088f),Brass,Zinc);
                for(int i=0;i<5;i++)
                    m.Box(At(side*2.14f,.22f+i*.5f,0),At(.1f,.101f,1.81f),Wheat,Timber);
                m.Box(At(0,1.93f,side*.76f),At(4.22f,.13f,.15f),Warm,Grain,.47f);
            }
            m.Box(At(0,2.33f,-.8f),At(4.36f,.75f,.23f),Pine,Timber);
            m.Box(At(0,2.61f,-.96f),At(4.34f,.052f,.04f),Sun);
            m.Box(At(0,2.035f,-.96f),At(4.34f,.052f,.04f),Sun);
            m.Box(At(0,2.8f,0),At(4.75f,.25f,2.4f),Paint,Zinc);
            m.Box(At(0,2.93f,0),At(4.87f,.1f,2.5f),Cream,Timber);
            m.Box(At(-1.91f,3.25f,-.84f),At(.38f,.84f,.23f),Ink);
            m.Box(At(1.96f,1.14f,-.91f),At(.228f,1.59f,.062f),Ink);
            for(int j=0;j<6;j++)m.Box(At(1.78f,.4f+.272f*j,-.92f),At(.088f,.05f,.026f),Cream);
            // Hand-painted five-letter depot sign, seven dots high.
            int[,] glyph={{14,17,16,16,16,17,14},{17,18,20,24,20,18,17},{7,9,9,9,9,9,17},
                {14,17,17,31,17,17,17},{14,10,10,10,10,31,17}};
            for(int i=0;i<5;i++)for(int row=0;row<7;row++)for(int j=0;j<5;j++)
                if((glyph[i,row]&(16>>j))!=0)
                    m.Box(At((i-2)*.541f+(j-2)*.079f,2.32f+(3-row)*.068f,-.932f),At(.082f,.07f,.05f),Cream,Grain,.46f);
        }
    }
}
