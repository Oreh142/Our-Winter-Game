using System;

namespace Vysota
{
    // The boss stands still for the whole pattern. Pos and Yaw are the frame
    // of reference, so reconnecting needs no history or per-rocket packets.
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class LeviathanStorm
    {
        [Replicated] private int _Phase=1;
        [Replicated] private int _Serial;
        [Replicated] private bool _Pending;
        [Replicated] private bool _Active;
        [Replicated] private bool _Open;
        [Replicated] private float _Clock;
        [Replicated] private ulong _Spent;
    }
}
