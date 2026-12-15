using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Site
    {
        [EntityId] public int Id;
        [Replicated] private SiteKind _Kind;
        [Replicated] private Vector3 _Pos;
        [Replicated] private Tool _Crop;
        [Replicated] private int _Tank;
        [Replicated] private int _Cuts;
        [Replicated] private int _Table;
        [Replicated] private bool _Watered;
        [Replicated] private float _Growth; // 0..1, ripe at 1
        [Replicated] private float _Cooldown; // queued supply, workbench, sprinkler or beacon
    }
}
