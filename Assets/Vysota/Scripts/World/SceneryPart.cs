using System;
using UnityEngine;

namespace Vysota
{
    [DisallowMultipleComponent]
    public abstract class SceneryPart : MonoBehaviour
    {
        internal virtual int PriorityOrder => 0;
        internal virtual void Collect(FarmLayout layout) {}
        internal virtual void Bind(FarmLevel level, WorldState world) {}
        internal virtual void Tick(WorldState world, float seconds, float dt, bool host) {}
        internal virtual void Dispose() {}

        protected FarmAnchor Anchor => FarmAnchor.At(new Vector3(transform.position.x,0,transform.position.z),transform.eulerAngles.y);

        protected void Require(bool valid,string field)
        {
            if(valid)return;
            string path=name;
            for(var p=transform.parent;p;p=p.parent)path=p.name+"/"+path;
            throw new InvalidOperationException($"{path} · {GetType().Name}.{field}");
        }

        protected void Local(Component part,string field) => Require(part && part.transform.IsChildOf(transform),field);
    }
}
