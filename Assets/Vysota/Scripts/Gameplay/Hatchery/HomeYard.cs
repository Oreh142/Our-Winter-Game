using System.Collections.Generic;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class HomeYard
    {
        [Replicated] private MountKind _Kind;
        [Replicated] private FarmAnchor _Gate;
        [Replicated] private List<FarmAnchor> _Places=new();
        public bool Contains(UnityEngine.Vector3 point,float margin) => Contains(Gate,Kind,point,margin);
        internal static bool Contains(FarmAnchor gate,MountKind kind,UnityEngine.Vector3 point,float margin)
        {
            var p=gate.Local(point);
            float half=(kind==MountKind.Whale?3.75f:2.45f)+margin;
            return UnityEngine.Mathf.Abs(p.x)<half && UnityEngine.Mathf.Abs(p.z)<half;
        }
    }
}
