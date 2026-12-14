using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class FishPen
    {
        [EntityId] public int Id;
        [Replicated] private Vector3 _Pos;
        [Replicated] private MountKind _Kind;
    }
}
