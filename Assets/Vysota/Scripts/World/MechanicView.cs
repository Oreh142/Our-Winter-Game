using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vysota
{
    public readonly struct MechanicFrame
    {
        public readonly WorldState World;
        public readonly FarmLevel Level;
        public readonly float Seconds,Delta;
        public readonly bool Host;
        internal MechanicFrame(WorldState world,FarmLevel level,float seconds,float dt,bool host)
        { World=world;Level=level;Seconds=seconds;Delta=dt;Host=host; }
    }

    public abstract class MechanicView : SceneryPart
    {
        public int ObjectId { get; private set; }
        public InteractionZone[] Zones { get; private set; }
        protected int Slot { get; private set; }
        protected FarmLevel Level { get; private set; }
        public abstract IReadOnlyList<MechanicAction> Actions { get; }
        protected abstract MechanicPlacement Placement();
        protected virtual void CheckParts() {}
        protected virtual void Bound(WorldState world) {}
        protected virtual void Released() {}

        internal sealed override void Collect(FarmLayout layout)
        {
            CheckParts();
            var place=Placement();
            place.Bindings.Clear();
            Zones=GetComponentsInChildren<InteractionZone>(true)
                .Where(z=>z.GetComponentInParent<MechanicView>(true)==this).OrderBy(z=>z.Key).ToArray();
            Require(Actions.Count==0||Zones.Length!=0,"InteractionZone");
            foreach(var zone in Zones)zone.Collect(this,place);
            Slot=layout.Objects.Count;
            layout.Objects.Add(place);
        }

        internal sealed override void Bind(FarmLevel level,WorldState world)
        {
            var obj=world.Objects[Slot];
            var place=world.Layout.Objects[Slot];
            Require(place.Kind==obj.State.Kind,"Placement");
            Level=level;ObjectId=obj.Id;
            level.Register(this);
            Bound(world);
        }

        internal sealed override void Dispose()
        {
            Released();
            ObjectId=0;Level=null;
        }
    }

    public abstract class MechanicView<T> : MechanicView where T:FarmMechanic,new()
    {
        [Min(0)] public float Radius;
        public sealed override IReadOnlyList<MechanicAction> Actions => new T().Actions;
        protected override MechanicPlacement Placement() => MechanicPlacement.For<T>(Anchor,Radius);
        protected T State(WorldState world) => (T)world.Objects[Slot].State;
        protected virtual void Draw(T state,MechanicFrame frame) {}
        internal sealed override void Tick(WorldState world,float seconds,float dt,bool host) =>
            Draw(State(world),new MechanicFrame(world,Level,seconds,dt,host));
    }
}
