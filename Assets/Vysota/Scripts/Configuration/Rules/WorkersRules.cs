using System.IO;

namespace Vysota
{
    public sealed class WorkersRules
    {
        public int RescueGrace { get; }
        public int RescueFallCap { get; }
        public int RescueGravity { get; }
        public int LandingProtection { get; }
        public int RescueWindow { get; }
        public int RescueReach { get; }
        public int BreakDistance { get; }
        public float HaulSpeed { get; }
        public int Health { get; }
        public float SlideDuration { get; }
        public float BumpDuration { get; }
        public int BenchOdds { get; }
        public float ContactAt { get; }
        public int EscapeTaps { get; }
        public float RunCombat { get; }
        public float Run { get; }
        public float WalkCombat { get; }
        public float Walk { get; }
        public int JumpSpeed { get; }
        public int FallCap { get; }
        public float Gravity { get; }

        internal WorkersRules(WorkersConfig source, BinaryWriter canonical)
        {
            RescueGrace = GameRules.Positive(source.RescueGrace, nameof(WorkersConfig.RescueGrace), canonical);
            RescueFallCap = GameRules.Positive(source.RescueFallCap, nameof(WorkersConfig.RescueFallCap), canonical);
            RescueGravity = GameRules.Positive(source.RescueGravity, nameof(WorkersConfig.RescueGravity), canonical);
            LandingProtection = GameRules.Positive(source.LandingProtection, nameof(WorkersConfig.LandingProtection), canonical);
            RescueWindow = GameRules.Positive(source.RescueWindow, nameof(WorkersConfig.RescueWindow), canonical);
            RescueReach = GameRules.Positive(source.RescueReach, nameof(WorkersConfig.RescueReach), canonical);
            BreakDistance = GameRules.Positive(source.BreakDistance, nameof(WorkersConfig.BreakDistance), canonical);
            HaulSpeed = GameRules.Positive(source.HaulSpeed, nameof(WorkersConfig.HaulSpeed), canonical);
            Health = GameRules.Positive(source.Health, nameof(WorkersConfig.Health), canonical);
            SlideDuration = GameRules.Positive(source.SlideDuration, nameof(WorkersConfig.SlideDuration), canonical);
            BumpDuration = GameRules.Positive(source.BumpDuration, nameof(WorkersConfig.BumpDuration), canonical);
            BenchOdds = GameRules.Positive(source.BenchOdds, nameof(WorkersConfig.BenchOdds), canonical);
            ContactAt = GameRules.Positive(source.ContactAt, nameof(WorkersConfig.ContactAt), canonical);
            EscapeTaps = GameRules.Positive(source.EscapeTaps, nameof(WorkersConfig.EscapeTaps), canonical);
            RunCombat = GameRules.Positive(source.RunCombat, nameof(WorkersConfig.RunCombat), canonical);
            Run = GameRules.Positive(source.Run, nameof(WorkersConfig.Run), canonical);
            WalkCombat = GameRules.Positive(source.WalkCombat, nameof(WorkersConfig.WalkCombat), canonical);
            Walk = GameRules.Positive(source.Walk, nameof(WorkersConfig.Walk), canonical);
            JumpSpeed = GameRules.Positive(source.JumpSpeed, nameof(WorkersConfig.JumpSpeed), canonical);
            FallCap = GameRules.Positive(source.FallCap, nameof(WorkersConfig.FallCap), canonical);
            Gravity = GameRules.Positive(source.Gravity, nameof(WorkersConfig.Gravity), canonical);
        }
    }
}
