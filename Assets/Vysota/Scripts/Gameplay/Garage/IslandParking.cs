using UnityEngine;

namespace Vysota
{
    public static class IslandGarages
    {
        internal static Vector3 ReturnBay(WorldState w,int slot) =>
            CrewActions.FreeBay(w,slot,out var dest) ? dest : CrewActions.Parking(slot);
    }
}
