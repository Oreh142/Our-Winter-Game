using System.IO;

namespace Vysota
{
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

        public float GestureSeconds { get; }
        public float DanceSeconds { get; }
        public float CapyFirst { get; }
        public float CapyInterval { get; }
        public float CapyFlight { get; }
        public float CapyStay { get; }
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
            GestureSeconds = GameRules.Positive(source.GestureSeconds, nameof(WorldConfig.GestureSeconds), canonical);
            DanceSeconds = GameRules.Positive(source.DanceSeconds, nameof(WorldConfig.DanceSeconds), canonical);
            CapyFirst = GameRules.Positive(source.CapyFirst, nameof(WorldConfig.CapyFirst), canonical);
            CapyInterval = GameRules.Positive(source.CapyInterval, nameof(WorldConfig.CapyInterval), canonical);
            CapyFlight = GameRules.Positive(source.CapyFlight, nameof(WorldConfig.CapyFlight), canonical);
            CapyStay = GameRules.Positive(source.CapyStay, nameof(WorldConfig.CapyStay), canonical);
        }
    }
}
