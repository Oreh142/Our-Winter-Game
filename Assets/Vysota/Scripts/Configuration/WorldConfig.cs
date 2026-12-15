using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/World")]
    public sealed class WorldConfig : ScriptableObject
    {
        [Header("Network")]
        [Min(1)] public int SnapshotRate = 12;
        [Min(1)] public int PoseRate = 20;
        [Min(1)] public float FullSnapshotSeconds = 12;
        [Header("Farm")]
        [Min(0.0001f)] public int StartWood = 3;
        [Min(0.0001f)] public int StartIron = 1;
        [Min(0.0001f)] public int StartSaplings = 4;
        [Min(0.0001f)] public int StartRye = 8;
        [Min(0.0001f)] public int StartBeet = 4;
        [Min(0.0001f)] public int StartMoon = 2;
        [Min(0.0001f)] public float Grid = 1.5f;
        [Min(0.0001f)] public float Reach = 4f;
        [Min(0.0001f)] public float AttackReach = 3.6f;
        [Min(0.0001f)] public float DayLength = 420f;
        [Min(0.0001f)] public float SunsetAt = 228f;
        [Min(0.0001f)] public float NightAt = 294f;
        [Min(0.0001f)] public float TrainDuration = 48f;
        [Min(0.0001f)] public int WaterCapacity = 6;
        [Min(0.0001f)] public int MaxSickle = 3;
        [Min(0.0001f)] public int DaysPerSeason = 7;
        [Min(0.0001f)] public float MaxTimeStep = .1f;
        [Min(0.0001f)] public int DawnHealing = 25;
        [Min(0.0001f)] public float RespawnProtection = 3f;
        [Min(0.1f)] public float GestureSeconds = 3.2f;
        [Min(0.1f)] public float DanceSeconds = 12f;
        [Min(0.1f)] public float CapyFirst = 45f;
        [Min(0.1f)] public float CapyInterval = 225f;
        [Min(0.1f)] public float CapyFlight = 9f;
        [Min(0.1f)] public float CapyStay = 78f;
    }
}
