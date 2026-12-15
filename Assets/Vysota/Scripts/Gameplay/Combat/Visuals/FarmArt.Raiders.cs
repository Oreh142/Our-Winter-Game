using UnityEngine;
using Object=UnityEngine.Object;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        readonly Puppet[] passengers=new Puppet[4];
        readonly Beast[] riders=new Beast[4];

        void ClearRaiders()
        {
            for(int i=0;i<passengers.Length;i++)
            {
                var v=passengers[i];
                if(v!=null&&v.root)Object.Destroy(v.root.gameObject);
                riders[i]=null;
                passengers[i]=null;
            }
        }

        // Carriage passengers are purely visual. Parent them to the client's
        // interpolated train so that even a late joiner sees no sliding feet.
        void ShowRaiders(WorldState w)
        {
            if(!w.Trade.RaidTrip||w.Dispatch>0&&w.Dispatch<WorldQuery.TrainDuration-RailTrajectory.Turn||
                !level.Views.TryGetValue(w.DispatchDepot,out var view)||view is not StationView station)
            {
                ClearRaiders();
                return;
            }
            for(int i=0;i<4;i++)
            {
                int ticket=w.Trade.Passenger(i);
                if(ticket==0)continue;
                if(riders[i]==null)
                {
                    var rider=riders[i]=new Beast{Kind=(BeastKind)((ticket&7)-1),Hp=1,MaxHp=1,
                        Pos=FarmRaid.Place(i),Yaw=90,Loot=ticket&8,Intent=Intent.Board};
                    var puppet=passengers[i]=MakeBeast(rider);
                    puppet.root.SetParent(station.Train.transform,false);
                    void Disable(Collider hit)
                    {
                        hit.enabled=false;
                        level.Unregister(hit);
                    }
                    Disable(puppet.hit);
                    if(puppet.walker!=null)
                    {
                        puppet.walker.shadow.gameObject.SetActive(false);
                        foreach(var leg in puppet.walker.legs)
                        {
                            leg.shade.gameObject.SetActive(false);
                            Disable(leg.upperHit);
                            Disable(leg.lowerHit);
                        }
                    }
                }
                AnimateBeast(passengers[i],riders[i]);
            }
        }
    }
}
