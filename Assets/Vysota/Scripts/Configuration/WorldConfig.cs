using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/World")]
    public sealed class WorldConfig : ScriptableObject
    {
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
    }

    public sealed class WorldRules
    {
        public int StartWood { get; }
        public int StartIron { get; }
        public int StartSaplings { get; }
        public int StartRye { get; }
        public int StartBeet { get; }
        public int StartMoon { get; }
        public float Grid { get; }
        public float Reach { get; }
        public float AttackReach { get; }
        public float DayLength { get; }
        public float SunsetAt { get; }
        public float NightAt { get; }
        public float TrainDuration { get; }
        public int WaterCapacity { get; }
        public int MaxSickle { get; }
        public int DaysPerSeason { get; }
        public float MaxTimeStep { get; }
        public int DawnHealing { get; }
        public float RespawnProtection { get; }

        internal WorldRules(WorldConfig source, BinaryWriter canonical)
        {
            StartWood = GameRules.Positive(source.StartWood, nameof(WorldConfig.StartWood), canonical);
            StartIron = GameRules.Positive(source.StartIron, nameof(WorldConfig.StartIron), canonical);
            StartSaplings = GameRules.Positive(source.StartSaplings, nameof(WorldConfig.StartSaplings), canonical);
            StartRye = GameRules.Positive(source.StartRye, nameof(WorldConfig.StartRye), canonical);
            StartBeet = GameRules.Positive(source.StartBeet, nameof(WorldConfig.StartBeet), canonical);
            StartMoon = GameRules.Positive(source.StartMoon, nameof(WorldConfig.StartMoon), canonical);
            Grid = GameRules.Positive(source.Grid, nameof(WorldConfig.Grid), canonical);
            Reach = GameRules.Positive(source.Reach, nameof(WorldConfig.Reach), canonical);
            AttackReach = GameRules.Positive(source.AttackReach, nameof(WorldConfig.AttackReach), canonical);
            DayLength = GameRules.Positive(source.DayLength, nameof(WorldConfig.DayLength), canonical);
            SunsetAt = GameRules.Positive(source.SunsetAt, nameof(WorldConfig.SunsetAt), canonical);
            NightAt = GameRules.Positive(source.NightAt, nameof(WorldConfig.NightAt), canonical);
            TrainDuration = GameRules.Positive(source.TrainDuration, nameof(WorldConfig.TrainDuration), canonical);
            WaterCapacity = GameRules.Positive(source.WaterCapacity, nameof(WorldConfig.WaterCapacity), canonical);
            MaxSickle = GameRules.Positive(source.MaxSickle, nameof(WorldConfig.MaxSickle), canonical);
            DaysPerSeason = GameRules.Positive(source.DaysPerSeason, nameof(WorldConfig.DaysPerSeason), canonical);
            MaxTimeStep = GameRules.Positive(source.MaxTimeStep, nameof(WorldConfig.MaxTimeStep), canonical);
            DawnHealing = GameRules.Positive(source.DawnHealing, nameof(WorldConfig.DawnHealing), canonical);
            RespawnProtection = GameRules.Positive(source.RespawnProtection, nameof(WorldConfig.RespawnProtection), canonical);
        }
    }
}
