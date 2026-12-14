using UnityEngine;

namespace Vysota
{
    public sealed class WellRigView : MechanicView<Well>
    {
        public Transform Crank,Cord,Pail,Water;
        protected override MechanicPlacement Placement() => Well.Place(Anchor);
        WellWinder winder;

        protected override void CheckParts()
        {
            Local(Crank,nameof(Crank));
            Local(Cord,nameof(Cord));
            Local(Pail,nameof(Pail));
            Local(Water,nameof(Water));
        }
        protected override void Bound(WorldState world) => winder=new WellWinder(this);
        protected override void Draw(Well state,MechanicFrame frame) =>
            winder.Draw(WellWinch.AtWell(frame.World,ObjectId),frame.Delta);
        protected override void Released() => winder=null;
    }
}
