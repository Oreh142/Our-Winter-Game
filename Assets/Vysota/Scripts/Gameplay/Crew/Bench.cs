using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class Bench : FarmMechanic
    {
        public override bool Landmark => true;
        public const int Sit=1,Slide=2;
        [Replicated] private bool _Lookout;
        static readonly MechanicAction[] actions={new(Sit,"Sit on bench",entersMode:true)};
        public override IReadOnlyList<MechanicAction> Actions => actions;
        public override void DefaultBindings(List<InteractionBinding> bindings)
        {
            for(int i=1;i<=2;i++)bindings.Add(InteractionBinding.At(Sit,i,i));
        }
        public static MechanicPlacement Place(BenchSpot spot)
        {
            var place=MechanicPlacement.For(FarmAnchor.At(spot.Center,spot.Yaw),1.3f,new Bench {Lookout=spot.Lookout});
            place.AddPoint("Left",spot.Left);
            place.AddPoint("Right",spot.Right);
            return place;
        }
        public static BenchSpot Spot(MechanicPlacement place) => new() {
            Left=place.Point("Left").Pos,Right=place.Point("Right").Pos,Lookout=((Bench)place.Settings).Lookout
        };
        public override bool ValidSlot(MechanicPlacement place,InteractionBinding binding) => binding.Slot is 1 or 2;
        public override void Validate(MechanicPlacement place)
        {
            var spot=Spot(place);
            if((spot.Left-spot.Right).sqrMagnitude<.01f)throw new InvalidOperationException("Bench seats overlap");
        }
        public override Vector3 Target(WorldState world,int id,MechanicPlacement place,InteractionBinding binding) =>
            place.Point(binding.Slot==1?"Left":"Right").Pos;
        public override RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding)
        {
            var w=ctx.World;
            int number=0;
            foreach(int slot in w.Layout.Slots<Bench>())
            {
                if(w.Objects[slot].Id==id)break;
                number++;
            }
            var message=CrewActions.Sit(w,ctx.Player,number*2+binding.Slot,!ctx.IsPreview,out bool ok);
            return new RpcResult(ok,message);
        }
        public override RpcResult Continue(RpcContext ctx,int command,int value)
        {
            if(command!=Slide||value is not (-1 or 1))return RpcResult.Reject(Loc.Get("Bench.ChooseSide"));
            var message=BenchSeats.Slide(ctx.World,ctx.Player,value,!ctx.IsPreview,out bool ok);
            return new RpcResult(ok,message);
        }
        public override void Released(WorldState world,Worker worker) => CrewActions.Stand(world,worker);
    }
}
