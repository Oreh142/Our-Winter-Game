using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class ParkingBay : FarmMechanic
    {
        public override bool Landmark => true;
        public static MechanicPlacement Place(FarmAnchor at) => MechanicPlacement.For<ParkingBay>(at,1.5f);
        public override bool Covers(MechanicPlacement place,Vector3 point,float margin) =>
            Farm.Near(place.Frame.Pos,point,2.4f+margin);
    }
}
