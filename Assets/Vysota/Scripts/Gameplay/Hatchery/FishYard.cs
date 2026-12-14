using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class FishYard : FarmMechanic
    {
        public override bool Landmark => true;
        public const int Ride=1;
        [Replicated] private MountKind _Species;
        static readonly MechanicAction[] actions={new(Ride,"Mount fish")};
        public override IReadOnlyList<MechanicAction> Actions => actions;
        public static MechanicPlacement Place(HomeYard yard)
        {
            var place=MechanicPlacement.For(yard.Gate,1f,new FishYard { Species=yard.Kind });
            foreach(var point in yard.Places)place.AddPoint("Fish"+place.Points.Count,point.Pos,point.Yaw);
            return place;
        }
        public static HomeYard Yard(MechanicPlacement place)
        {
            var yard=new HomeYard {Kind=((FishYard)place.Settings).Species, Gate=place.Frame};
            foreach(var point in place.Points)yard.Places.Add(place.Point(point.Key));
            return yard;
        }
        public override void Validate(MechanicPlacement place)
        {
            if(Species is not (MountKind.Spark or MountKind.Whale)||place.Points.Count==0)
                throw new InvalidOperationException("Specify a fish species and at least one pen slot");
            var used=new HashSet<Vector3>();
            foreach(var point in place.Points)
                if(!used.Add(point.Local.Pos))throw new InvalidOperationException("Fish slots overlap");
        }
        public override bool Covers(MechanicPlacement place,Vector3 point,float margin) =>
            HomeYard.Contains(place.Frame,Species,point,margin);
        public override RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding) =>
            SkyFishing.Mount(ctx,(int)Species);
    }
}
