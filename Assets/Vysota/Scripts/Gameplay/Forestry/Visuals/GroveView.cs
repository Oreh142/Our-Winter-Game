using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace Vysota
{
    public sealed class GroveView : SceneryPart
    {
        public MeshFilter[] Birches,Spruces;
        public MeshFilter Cut,SproutOK,SproutBlocked;
        internal GroveSession Trees { get; private set; }

        readonly Dictionary<Vector3,MeshFilter> planted=new();
        public IReadOnlyList<Vector3> TreePositions { get; private set; }
        internal bool Template(Vector3 at,out MeshFilter source) => planted.TryGetValue(at,out source);

        internal override void Collect(FarmLayout layout)
        {
            Require(Birches?.Length==4 && System.Array.TrueForAll(Birches,b=>b),nameof(Birches));
            Require(Spruces?.Length==4 && System.Array.TrueForAll(Spruces,b=>b),nameof(Spruces));
            Require(Cut,nameof(Cut));
            Require(SproutOK,nameof(SproutOK));
            Require(SproutBlocked,nameof(SproutBlocked));
            planted.Clear();
            foreach(Transform tree in transform)
            {
                if(!tree.gameObject.activeSelf)continue;
                var source=tree.GetComponent<MeshFilter>();
                Require(source && planted.TryAdd(tree.position,source),tree.name);
            }
            TreePositions=planted.Keys.OrderBy(p=>p.x).ThenBy(p=>p.z).ToArray();
        }
        internal override void Bind(FarmLevel level,WorldState world) => Trees=new GroveSession(this,level);
        internal override void Dispose() => Trees=null;
    }
}
