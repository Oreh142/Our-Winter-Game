using System;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Workshop
    {
        [Replicated] private int _Rank;
        [Replicated] private TrackedInts _Home=new(3);
    }
}
