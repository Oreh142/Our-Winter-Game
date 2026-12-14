using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class Well : FarmMechanic
    {
        public override bool Landmark => true;
        public const int Use=1,Turn=2;
        static readonly MechanicAction[] actions={new(Use,"Turn winch",entersMode:true)};
        public override IReadOnlyList<MechanicAction> Actions => actions;
        public static MechanicPlacement Place(FarmAnchor frame) => MechanicPlacement.For<Well>(frame,1.3f);
        public override RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding)
        {
            if(ctx.Player.Pack.Held.Id!=ItemId.WateringCan)return RpcResult.Reject(PackInventory.Need(ctx.Player.Pack,ItemId.WateringCan));
            if(ctx.Occupied(id))return RpcResult.Reject(Loc.Get("Well.Busy"));
            return ctx.Begin(id,Use,0,Loc.Get("Well.Turn"),Access.Well);
        }
        public override RpcResult Continue(RpcContext ctx,int command,int value)
        {
            if(command!=Turn)return RpcResult.Reject(Loc.Get("Action.Unknown"));
            string message=WellWinch.Winch(ctx.World,ctx.Player,value,!ctx.IsPreview,out bool ok);
            return new RpcResult(ok,message);
        }
        public override void Released(WorldState world,Worker worker) => WellWinch.Stow(worker);
    }
}
