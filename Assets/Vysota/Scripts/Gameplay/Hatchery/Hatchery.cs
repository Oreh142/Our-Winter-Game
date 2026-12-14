using System;
using System.Collections.Generic;

namespace Vysota
{
    [Serializable]
    public sealed class Hatchery
    {
        // The first companion of each species still lives in WorldState.Tamed.
        // This preserves old snapshots and avoids counting the same fish twice.
        public int Sparks,Whales,Roe,Rank;
        public float Progress;
        public List<FishPen> Pens=new();
    }
}
