using System;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Career
    {
        [Replicated] private int _XP;
        [Replicated] private int _Level;
        [Replicated] private int _Contracts;
        [Replicated] private int _FreightCredit;
        [Replicated] private TrackedInts _Skills=new(5);
        [Replicated] private TrackedInts _Ledgers=new(5);
        [Replicated] private TrackedInts _Orders=new(5);
        [Replicated] private TrackedInts _Completed=new(5);
    }
}
