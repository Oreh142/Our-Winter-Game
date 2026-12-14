using System;
using System.IO;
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

    public sealed class WaterRules
    {
        public int CanLoads { get; }
        public float InitialPulseDelay { get; }
        public float IdleSeconds { get; }
        public int WellTurns { get; }
        public int BedsPerSpray { get; }
        public float SpraySeconds { get; }

        internal WaterRules(WaterConfig source, BinaryWriter canonical)
        {
            CanLoads = GameRules.Positive(source.CanLoads, nameof(WaterConfig.CanLoads), canonical);
            InitialPulseDelay = GameRules.Positive(source.InitialPulseDelay, nameof(WaterConfig.InitialPulseDelay), canonical);
            IdleSeconds = GameRules.Positive(source.IdleSeconds, nameof(WaterConfig.IdleSeconds), canonical);
            WellTurns = GameRules.Positive(source.WellTurns, nameof(WaterConfig.WellTurns), canonical);
            BedsPerSpray = GameRules.Positive(source.BedsPerSpray, nameof(WaterConfig.BedsPerSpray), canonical);
            SpraySeconds = GameRules.Positive(source.SpraySeconds, nameof(WaterConfig.SpraySeconds), canonical);
        }
    }
}
