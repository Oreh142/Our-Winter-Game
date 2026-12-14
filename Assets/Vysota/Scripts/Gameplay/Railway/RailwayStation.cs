using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class RailwayStation : FarmMechanic
    {
        public override bool Landmark => true;
        public const int Send=1,Grab=2;
        static readonly MechanicAction[] actions={new(Send,"Send cargo"),new(Grab,"Grab handrail",entersMode:true)};
        public override IReadOnlyList<MechanicAction> Actions => actions;
        public static MechanicPlacement Place(FarmAnchor at) => MechanicPlacement.For<RailwayStation>(at,1f);
        public override void DefaultBindings(List<InteractionBinding> bindings)
        {
            bindings.Add(InteractionBinding.At(Send));
            for(int i=1;i<=4;i++)bindings.Add(InteractionBinding.At(Grab,i+1,i,TrainRiders.Reach));
        }
        public override bool ValidSlot(MechanicPlacement place,InteractionBinding binding) =>
            binding.Action==Grab?binding.Slot is >=1 and <=4:binding.Slot==0;
        public override bool Covers(MechanicPlacement place,Vector3 point,float margin)
        {
            var p=place.Frame.Local(point);
            return Mathf.Abs(p.z-RailTrajectory.TrackOffset)<=2+margin||
                Mathf.Abs(p.x)<15+margin && p.z> -2.9f-margin && p.z<8+margin;
        }
        public override Vector3 Target(WorldState world,int id,MechanicPlacement place,InteractionBinding binding) =>
            binding.Action==Grab?RailTrajectory.Place(place.Frame,TrainRiders.Bar(world,id,binding.Slot)):place.Frame.Pos;
        public override RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding)
        {
            if(binding.Action==Grab)return TrainRiders.Board(ctx,id,binding.Slot);
            string message=FarmCommands.SendCargo(ctx.World,ctx.Player,id,!ctx.IsPreview,out bool ok);
            return new RpcResult(ok,message);
        }
        public override RpcResult Continue(RpcContext ctx,int command,int value) =>
            command==Send?TrainRiders.Ride(ctx,true):RpcResult.Reject(Loc.Get("Action.Unknown"));
        public override RpcResult Cancel(RpcContext ctx) => TrainRiders.Ride(ctx,false);
        public override void Released(WorldState world,Worker worker) => worker.FallTime=0;
    }
}
