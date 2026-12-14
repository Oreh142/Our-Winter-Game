using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Water")]
    public sealed class WaterConfig : ScriptableObject
    {
        [Min(0.0001f)] public int CanLoads = 2;
        [Min(0.0001f)] public float InitialPulseDelay = .52f;
        [Min(0.0001f)] public float IdleSeconds = .25f;
        [Min(0.0001f)] public int WellTurns = 720;
        [Min(0.0001f)] public int BedsPerSpray = 3;
        [Min(0.0001f)] public float SpraySeconds = 1.65f;
    }
}
