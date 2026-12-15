using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vysota
{
    // One immutable list on the wire. All indices are derived again after loading a snapshot.
    [ReplicatedEntity]
    public sealed partial class FarmLayout
    {
        [Replicated] private List<MechanicPlacement> _Objects=new();
        [NonSerialized] readonly Dictionary<Type,List<int>> indices=new();
        [NonSerialized] List<FarmAnchor> wells,stations,bays;
        [NonSerialized] List<BenchSpot> benches;
        [NonSerialized] List<HomeYard> yards;

        public IReadOnlyList<int> Slots<T>() where T:FarmMechanic
        {
            if(!indices.TryGetValue(typeof(T),out var slots))
            {
                slots=new List<int>();
                for(int i=0;i<Objects.Count;i++)if(Objects[i].Settings is T)slots.Add(i);
                indices.Add(typeof(T),slots);
            }
            return slots;
        }
        List<TValue> Project<T,TValue>(Func<MechanicPlacement,TValue> select) where T:FarmMechanic =>
            Slots<T>().Select(i=>select(Objects[i])).ToList();
        public IReadOnlyList<FarmAnchor> Wells => wells??=Project<Well,FarmAnchor>(p=>p.Frame);
        public IReadOnlyList<FarmAnchor> Stations => stations??=Project<RailwayStation,FarmAnchor>(p=>p.Frame);
        public IReadOnlyList<FarmAnchor> Bays => bays??=Project<ParkingBay,FarmAnchor>(p=>p.Frame);
        public IReadOnlyList<BenchSpot> Benches => benches??=Project<Bench,BenchSpot>(Bench.Spot);
        public IReadOnlyList<HomeYard> Yards => yards??=Project<FishYard,HomeYard>(FishYard.Yard);
        public BenchSpot Seat(int seat) => Benches[(seat-1)/2];

        public static FarmLayout Standard()
        {
            var layout=new FarmLayout();
            layout.Objects.Add(Well.Place(FarmAnchor.At(WorldQuery.Well)));
            layout.Objects.Add(RailwayStation.Place(FarmAnchor.At(WorldQuery.Depot)));
            for(int i=1;i<=CrewActions.FleetLimit;i++)layout.Objects.Add(ParkingBay.Place(FarmAnchor.At(CrewActions.Parking(i))));
            for(int i=1;i<=2;i++)
            {
                var center=CrewActions.Bench(i);
                var offset=Vector3.right*(i==1?.59f:.69f);
                layout.Objects.Add(Bench.Place(new BenchSpot {Left=center-offset,Right=center+offset,Lookout=i==1}));
            }
            void Yard(MountKind kind,Vector3 pos) => layout.Objects.Add(FishYard.Place(new HomeYard {
                Kind=kind, Gate=FarmAnchor.At(pos), Places={FarmAnchor.At(pos)}
            }));
            Yard(MountKind.Spark,new Vector3(-20,0,0));
            Yard(MountKind.Whale,new Vector3(22,0,-2));
            return layout;
        }

        public bool OnTrack(Vector3 at,float clearance=2f)
        {
            foreach(var station in Stations)
                if(Mathf.Abs(station.Local(at).z-RailTrajectory.TrackOffset)<=clearance)return true;
            return false;
        }
        public bool Reserved(Vector3 at,float margin)
        {
            foreach(var place in Objects)if(place.Covers(at,margin))return true;
            return false;
        }

        public static void CheckWorld(WorldState w)
        {
            if(w?.Layout==null || w.BusRuns==null || w.Sites==null || w.Workers==null || w.Cars==null)
                throw new System.IO.InvalidDataException("Missing homestead layout");
            if(w.Trade==null)throw new System.IO.InvalidDataException("Missing trade ledger");
            if(w.SupplyReturns==null||w.SupplyReturns.Count>256)throw new System.IO.InvalidDataException("Invalid resource queue");
            foreach(var s in w.SupplyReturns)
                if(s==null||!FieldSupplies.Resource(s)||s.Id<=0||s.Id>w.NextId||!Farm.Finite(s.Cooldown)||s.Cooldown<0||
                    !Farm.Finite(s.Pos.sqrMagnitude)||WorldQuery.FindSite(w,s.Id)!=null)
                    throw new System.IO.InvalidDataException("Invalid resource timer");
            w.Trade.Validate();
            WorksValidation.Check(w);
            var layout=w.Layout;
            layout.Validate();
            FarmObject.Validate(w);
            if(FarmObject.Find(w,w.DispatchDepot)?.State is not RailwayStation||
                w.Cars.Count<1||w.Cars.Count>Math.Min(layout.Bays.Count,CrewActions.FleetLimit))
                throw new System.IO.InvalidDataException("Invalid homestead objects");
            foreach(var run in w.BusRuns)
                if(run==null||run.Id<=0||run.Id>w.NextId||!Farm.Finite(run.Elapsed)||run.Elapsed<0||
                    !Farm.Finite(run.Yaw)||!Farm.Finite(run.Facing)||!Farm.Finite(run.Stop.y)||IslandPlots.IslandAt(run.Stop)!=0||run.Passengers is <0 or >TransportRules.BusCapacity)
                    throw new System.IO.InvalidDataException("Invalid bus route");
            foreach(var p in w.Workers)
                if(p.Seat<0||p.Seat>2*layout.Benches.Count||p.SlideFrom<0||p.SlideFrom>2*layout.Benches.Count||
                    p.RailSeat<0||p.RailSeat>4||!p.ValidInteraction(w))
                    throw new System.IO.InvalidDataException("Invalid worker spawn");
        }

        public void Validate()
        {
            indices.Clear();
            wells=stations=bays=null;
            benches=null;
            yards=null;
            if(Objects==null||Objects.Contains(null))throw new InvalidOperationException("Missing homestead objects");
            var used=new HashSet<Vector3>();
            for(int i=0;i<Objects.Count;i++)
            {
                var place=Objects[i];
                place.Validate();
                var pos=place.Frame.Pos;
                if(!Farm.Finite(pos.sqrMagnitude)||IslandPlots.IslandAt(pos)!=0||!used.Add(pos))
                    throw new InvalidOperationException("Occupied or inaccessible homestead point at "+pos);
                // Built-in scenery has overlapping reservation envelopes (e.g. platform and its bench).
                // Check actual anchor separation independently from the land reserved for construction.
                if(place.Radius>=IslandPlots.Radius||!Farm.Near(pos,Vector3.zero,IslandPlots.Radius-place.Radius)||
                    Farm.Near(pos,Farm.Spawn,place.Radius+.9f)||Farm.Near(pos,TractorActions.TractorHome,place.Radius+2.6f))
                    throw new InvalidOperationException("No room for an object at "+pos);
                for(int j=0;j<i;j++)
                {
                    var other=Objects[j];
                    if(Farm.Near(other.Frame.Pos,pos,other.Radius+place.Radius)||
                       place.Settings is ParkingBay && other.Settings is ParkingBay && (pos-other.Frame.Pos).sqrMagnitude<3.4f*3.4f||
                       !place.Settings.Landmark && other.Covers(pos,place.Radius)||
                       !other.Settings.Landmark && place.Covers(other.Frame.Pos,other.Radius))
                        throw new InvalidOperationException("Overlapping homestead objects at "+pos+" and "+other.Frame.Pos);
                }
            }
            if(Wells.Count==0||Stations.Count==0||Bays.Count==0)
                throw new InvalidOperationException("Homestead requires a well, a station and a parking space");
        }
    }
}
