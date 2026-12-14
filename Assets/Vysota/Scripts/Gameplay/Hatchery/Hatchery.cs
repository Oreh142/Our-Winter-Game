using System;
using System.Collections.Generic;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Hatchery
    {
        // The first companion of each species still lives in WorldState.Tamed.
        // This preserves old snapshots and avoids counting the same fish twice.
        [Replicated] private int _Sparks;
        [Replicated] private int _Whales;
        [Replicated] private int _Roe;
        [Replicated] private int _Rank;
        [Replicated] private float _Progress;
        [Replicated] private List<FishPen> _Pens=new();
    }
}
