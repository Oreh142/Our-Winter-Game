namespace Vysota
{
    public sealed class ParkingBayView : MechanicView<ParkingBay>
    {
        public int Priority;
        int order;
        internal override int PriorityOrder => Priority;
        protected override MechanicPlacement Placement() => ParkingBay.Place(Anchor);
        protected override void Bound(WorldState world)
        {
            order=0;
            foreach(int index in world.Layout.Slots<ParkingBay>())
            {
                if(index==Slot)break;
                order++;
            }
            Show(world);
        }
        void Show(WorldState w)
        {
            bool visible=order<w.Cars.Count;
            if(gameObject.activeSelf!=visible)gameObject.SetActive(visible);
        }
        protected override void Draw(ParkingBay state,MechanicFrame frame) => Show(frame.World);
    }
}
