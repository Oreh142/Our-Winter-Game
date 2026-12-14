namespace Vysota
{
    public static class IslandGarages
    {
        internal static FarmAnchor ReturnBay(WorldState w,int slot) =>
            CrewActions.FreeBay(w,slot,out var dest) ? dest : w.Layout.Bays[slot-1];
    }
}
