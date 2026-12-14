using System;

namespace Vysota
{
    // The boss stands still for the whole pattern. Pos and Yaw are the frame
    // of reference, so reconnecting needs no history or per-rocket packets.
    [Serializable]
    public sealed class LeviathanStorm
    {
        public int Phase=1, Serial;
        public bool Pending, Active, Open;
        public float Clock;
        public ulong Spent;
    }
}
