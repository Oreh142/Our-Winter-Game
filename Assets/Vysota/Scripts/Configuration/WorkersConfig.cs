using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Workers")]
    public sealed class WorkersConfig : ScriptableObject
    {
        [Min(0.0001f)] public int RescueGrace = 8;
        [Min(0.0001f)] public int RescueFallCap = 27;
        [Min(0.0001f)] public int RescueGravity = 15;
        [Min(0.0001f)] public int LandingProtection = 2;
        [Min(0.0001f)] public int RescueWindow = 8;
        [Min(0.0001f)] public int RescueReach = 34;
        [Min(0.0001f)] public int BreakDistance = 49;
        [Min(0.0001f)] public float HaulSpeed = 7.4f;
        [Min(0.0001f)] public int Health = 100;
        [Min(0.0001f)] public float SlideDuration = .91f;
        [Min(0.0001f)] public float BumpDuration = 1.52f;
        [Min(1)] public int BenchOdds = 4;
        [Min(0.0001f)] public float ContactAt = .305f;
        [Min(0.0001f)] public int EscapeTaps = 6;
        [Min(0.0001f)] public float RunCombat = 6.45f;
        [Min(0.0001f)] public float Run = 5.35f;
        [Min(0.0001f)] public float WalkCombat = 3.8f;
        [Min(0.0001f)] public float Walk = 2.94f;
        [Min(0.0001f)] public int JumpSpeed = 5;
        [Min(0.0001f)] public int FallCap = 22;
        [Min(0.0001f)] public float Gravity = 14.6f;
    }
}
