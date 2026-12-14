using UnityEngine;

namespace Vysota
{
    // The sample mill turns once per game hour, keeping its angle when stopped.
    [ReplicatedEntity(Key="Windmill")]
    public sealed partial class Windmill : FarmMechanic
    {
        [Replicated] private bool _Turning;
        [Replicated] private float _Angle;
        public const int Start=1,Stop=2,Manual=3,Step=4;

        static readonly MechanicAction[] commands={new(Start,"Start mill"),new(Stop,"Stop mill"),
            new(Manual,"Turn manually",entersMode:true)};
        public override System.Collections.Generic.IReadOnlyList<MechanicAction> Actions => commands;
        public override bool Available(int action) => action==(Turning?Stop:Start)||!Turning&&action==Manual;

        public override RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding)
        {
            if(ctx.Occupied(id))return RpcResult.Reject(Loc.Get("Mill.Busy"));
            return binding.Action==Manual?ctx.Begin(id,Manual,0,Loc.Get("Mill.Manual")):base.Interact(ctx,id,place,binding);
        }

        public override RpcResult Continue(RpcContext ctx,int command,int value)
        {
            if(command!=Step||value is not (1 or -1))return RpcResult.Reject(Loc.Get("Skills.Select"));
            if(ctx.IsPreview)return RpcResult.Allow(Loc.Get("Mill.Turn"));
            Angle=Mathf.Repeat(Angle+value*15f,360f);
            return RpcResult.Success();
        }

        public override void Tick(WorldState world,FarmAnchor at,float dt)
        {
            if(Turning)Angle=Mathf.Repeat(Angle+360f*24f*dt/WorldQuery.DayLength,360f);
        }

        public override RpcResult Preview(RpcContext ctx,FarmAnchor at,int action)
        {
            if(action!=(Turning?Stop:Start))return RpcResult.Reject(Loc.Get("Mill.AlreadySwitched"));
            return RpcResult.Allow(Turning?Loc.Get("Mill.Stop"):Loc.Get("Mill.Start"));
        }

        public override string Apply(RpcContext ctx,FarmAnchor at,int action)
        {
            Turning=action==Start;
            return Turning?Loc.Get("Mill.Started"):Loc.Get("Mill.Stopped");
        }
    }
}
