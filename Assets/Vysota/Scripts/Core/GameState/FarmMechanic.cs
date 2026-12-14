using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    public readonly struct MechanicAction
    {
        public readonly int Key;
        public readonly string Name;
        public readonly bool EntersMode;
        public MechanicAction(int key,string name,bool entersMode=false) { Key=key;Name=name;EntersMode=entersMode; }
    }

    // Keys are local to the mechanic. Placement settings and runtime state have the same
    // generated, scalar-only schema, so an instance can safely start from a shallow copy.
    public abstract class FarmMechanic : ReplicaNode
    {
        public abstract uint Kind { get; }
        public abstract uint StateSchema { get; }
        public virtual IReadOnlyList<MechanicAction> Actions => System.Array.Empty<MechanicAction>();
        public virtual void DefaultBindings(List<InteractionBinding> bindings)
        {
            foreach(var action in Actions)bindings.Add(InteractionBinding.At(action.Key));
        }
        public bool Supports(int key)
        {
            foreach(var action in Actions)if(action.Key==key)return true;
            return false;
        }
        public virtual bool ValidSlot(MechanicPlacement place,InteractionBinding binding) => binding.Slot==0;
        public virtual void Validate(MechanicPlacement place) {}
        public virtual bool Landmark => false;
        public virtual bool Covers(MechanicPlacement place,Vector3 point,float margin) =>
            Farm.Near(place.Frame.Pos,point,place.Radius+margin);
        public virtual bool CanReach(WorldState world,Worker player,Vector3 point,float reach) =>
            (Landmark?Mathf.Abs(player.Pos.y-point.y)<=reach:CrewActions.Grounded(world,player))&&
            Farm.Near(player.Pos,point,reach);
        public virtual bool Available(int action) => true;
        public virtual Vector3 Target(WorldState world,int id,MechanicPlacement place,InteractionBinding binding) =>
            place.Frame.World(binding.Offset);

        public FarmMechanic Instantiate()
        {
            var instance=(FarmMechanic)MemberwiseClone();
            instance.ClearChanges();
            return instance;
        }
        public virtual void Create(WorldState world,FarmAnchor at) {}
        public virtual void Tick(WorldState world,FarmAnchor at,float dt) {}
        public virtual RpcResult Interact(RpcContext ctx,int id,MechanicPlacement place,InteractionBinding binding) =>
            ctx.IsPreview ? Preview(ctx,place.Frame,binding.Action) : RpcResult.Success(Apply(ctx,place.Frame,binding.Action));
        public virtual RpcResult Preview(RpcContext ctx,FarmAnchor at,int action) => RpcResult.Reject("");
        public virtual string Apply(RpcContext ctx,FarmAnchor at,int action) => "";
        public virtual RpcResult Continue(RpcContext ctx,int command,int value) => RpcResult.Reject(Loc.Get("Action.Unavailable"));
        public virtual RpcResult Cancel(RpcContext ctx)
        {
            if(!ctx.IsPreview)FarmObject.Release(ctx.World,ctx.Player);
            return RpcResult.Allow(Loc.Get("Action.Finish"));
        }
        public virtual void Released(WorldState world,Worker worker) {}
    }
}
