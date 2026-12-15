using UnityEngine;

namespace Vysota
{
    public static class IslandPlots
    {
        public static float FlightLimit => GameRules.Current.Islands.FlightLimit;
        public static float Radius => GameRules.Current.Islands.Radius;
        public static string Home => GameRules.Current.Islands.Name;

        // Leave room at the rim and the pier edge for the player capsule.
        public static int IslandAt(Vector3 p) =>
            Farm.Finite(p.x) && Farm.Finite(p.z) && (Farm.Near(p,Vector3.zero,Radius-.46f)||BusPier.Walkable(p)) ? 0 : -1;
    }
}
