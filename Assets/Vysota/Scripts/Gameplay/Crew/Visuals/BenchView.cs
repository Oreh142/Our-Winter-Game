using UnityEngine;

namespace Vysota
{
    public sealed class BenchView : MechanicView<Bench>
    {
        public Transform Left,Right;
        public bool Lookout;
        internal override int PriorityOrder => Lookout?-1:0;
        protected override MechanicPlacement Placement()
        {
            Local(Left,nameof(Left));
            Local(Right,nameof(Right));
            return Bench.Place(new BenchSpot {Left=Left.position,Right=Right.position,Lookout=Lookout});
        }
    }
}
