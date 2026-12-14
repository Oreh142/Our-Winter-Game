using System.Collections;
using System.Collections.Generic;

namespace Vysota
{
    // Fixed-size counters retain array semantics while recording element writes.
    public sealed class TrackedInts : IReadOnlyList<int>
    {
        readonly int[] values;
        public int Count => values.Length;
        public int Length => Count;
        public ulong Changes { get; private set; }
        public TrackedInts(int size)
        {
            if ((uint)size > 64) throw new System.ArgumentOutOfRangeException(nameof(size));
            values = new int[size];
        }
        public int this[int index]
        {
            get => values[index];
            set
            {
                if (values[index] == value) return;
                values[index] = value;
                Changes |= 1UL << index;
            }
        }
        public void ClearChanges() => Changes = 0;
        public IEnumerator<int> GetEnumerator() => ((IEnumerable<int>)values).GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => values.GetEnumerator();
    }
}
