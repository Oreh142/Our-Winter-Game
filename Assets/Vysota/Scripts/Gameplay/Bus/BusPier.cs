using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class BusPier
    {
        // The bus runs parallel to the west rim. Its right door opens towards the farm.
        public const float Heading=0, HalfWidth=6.3f, Outer=6.45f, Inner=1.45f;
        public static Quaternion Rotation=>Quaternion.Euler(0,Heading+90,0);
        public static Vector3 Rim=>Vector3.left*IslandPlots.Radius;
        public static Vector3 Stop=>Rim+Vector3.left*3.75f;
        public static bool Walkable(Vector3 point)
        {
            float depth=-point.x-IslandPlots.Radius;
            return Abs(point.z)<HalfWidth-.43f&&depth>=-Inner&&depth<Outer-.42f;
        }
        public static bool Reserved(Vector3 point,Vector2 half)=>
            Abs(point.z)<3.5f+half.y&&point.x-half.x< -IslandPlots.Radius+5;
    }
}
