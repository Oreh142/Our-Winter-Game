using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Fishing")]
    public sealed class FishingConfig : ScriptableObject
    {
        [Min(0.0001f)] public int PenLimit = 8;
        [Min(0.0001f)] public int BroodRanks = 3;
        [Min(0.0001f)] public float RoeBaseRate = 2.5f;
        [Min(0.0001f)] public int WhaleCount = 3;
        [Min(0.0001f)] public int WhaleXP = 22;
        [Min(0.0001f)] public int SparkXP = 10;
        [Min(0.0001f)] public int PenPrice = 100;
        [Min(0.0001f)] public int PenWood = 6;
        [Min(0.0001f)] public int PenIron = 3;
        [Min(0.0001f)] public int PenPlaces = 2;
        [Min(0.0001f)] public int RoePrice = 5;
        [Min(0.0001f)] public int RoeCapacity = 30;
        [Min(0.0001f)] public float PenReach = 7.75f;
        [Min(0.0001f)] public float PenHalf = 2.7f;
        [Min(0.0001f)] public int CastRange = 42;
        [Min(0.0001f)] public int BreakRange = 55;
        [Min(0.0001f)] public int BiteWindow = 13;
        [Min(0.0001f)] public float WhalePull = .268f;
        [Min(0.0001f)] public float SparkPull = .62f;
        [Min(0.0001f)] public float WhaleTension = .59f;
        [Min(0.0001f)] public float SparkTension = .41f;
        [Min(0.0001f)] public float RelaxPerSecond = 1.04f;
        [Min(0.0001f)] public float PullDecay = .053f;
        [Min(0.0001f)] public int FeedCostBase = 4;
        [Min(0.0001f)] public int DailyRoeLimit = 10;
        [Min(0.0001f)] public float BroodRankYield = .15f;
        [Min(0.0001f)] public int SchoolSize = 23;
    }

    public sealed class FishingRules
    {
        public int PenLimit { get; }
        public int BroodRanks { get; }
        public float RoeBaseRate { get; }
        public int WhaleCount { get; }
        public int WhaleXP { get; }
        public int SparkXP { get; }
        public int PenPrice { get; }
        public int PenWood { get; }
        public int PenIron { get; }
        public int PenPlaces { get; }
        public int RoePrice { get; }
        public int RoeCapacity { get; }
        public float PenReach { get; }
        public float PenHalf { get; }
        public int CastRange { get; }
        public int BreakRange { get; }
        public int BiteWindow { get; }
        public float WhalePull { get; }
        public float SparkPull { get; }
        public float WhaleTension { get; }
        public float SparkTension { get; }
        public float RelaxPerSecond { get; }
        public float PullDecay { get; }
        public int FeedCostBase { get; }
        public int DailyRoeLimit { get; }
        public float BroodRankYield { get; }
        public int SchoolSize { get; }

        internal FishingRules(FishingConfig source, BinaryWriter canonical)
        {
            PenLimit = GameRules.Positive(source.PenLimit, nameof(FishingConfig.PenLimit), canonical);
            BroodRanks = GameRules.Positive(source.BroodRanks, nameof(FishingConfig.BroodRanks), canonical);
            RoeBaseRate = GameRules.Positive(source.RoeBaseRate, nameof(FishingConfig.RoeBaseRate), canonical);
            WhaleCount = GameRules.Positive(source.WhaleCount, nameof(FishingConfig.WhaleCount), canonical);
            WhaleXP = GameRules.Positive(source.WhaleXP, nameof(FishingConfig.WhaleXP), canonical);
            SparkXP = GameRules.Positive(source.SparkXP, nameof(FishingConfig.SparkXP), canonical);
            PenPrice = GameRules.Positive(source.PenPrice, nameof(FishingConfig.PenPrice), canonical);
            PenWood = GameRules.Positive(source.PenWood, nameof(FishingConfig.PenWood), canonical);
            PenIron = GameRules.Positive(source.PenIron, nameof(FishingConfig.PenIron), canonical);
            PenPlaces = GameRules.Positive(source.PenPlaces, nameof(FishingConfig.PenPlaces), canonical);
            RoePrice = GameRules.Positive(source.RoePrice, nameof(FishingConfig.RoePrice), canonical);
            RoeCapacity = GameRules.Positive(source.RoeCapacity, nameof(FishingConfig.RoeCapacity), canonical);
            PenReach = GameRules.Positive(source.PenReach, nameof(FishingConfig.PenReach), canonical);
            PenHalf = GameRules.Positive(source.PenHalf, nameof(FishingConfig.PenHalf), canonical);
            CastRange = GameRules.Positive(source.CastRange, nameof(FishingConfig.CastRange), canonical);
            BreakRange = GameRules.Positive(source.BreakRange, nameof(FishingConfig.BreakRange), canonical);
            BiteWindow = GameRules.Positive(source.BiteWindow, nameof(FishingConfig.BiteWindow), canonical);
            WhalePull = GameRules.Positive(source.WhalePull, nameof(FishingConfig.WhalePull), canonical);
            SparkPull = GameRules.Positive(source.SparkPull, nameof(FishingConfig.SparkPull), canonical);
            WhaleTension = GameRules.Positive(source.WhaleTension, nameof(FishingConfig.WhaleTension), canonical);
            SparkTension = GameRules.Positive(source.SparkTension, nameof(FishingConfig.SparkTension), canonical);
            RelaxPerSecond = GameRules.Positive(source.RelaxPerSecond, nameof(FishingConfig.RelaxPerSecond), canonical);
            PullDecay = GameRules.Positive(source.PullDecay, nameof(FishingConfig.PullDecay), canonical);
            FeedCostBase = GameRules.Positive(source.FeedCostBase, nameof(FishingConfig.FeedCostBase), canonical);
            DailyRoeLimit = GameRules.Positive(source.DailyRoeLimit, nameof(FishingConfig.DailyRoeLimit), canonical);
            BroodRankYield = GameRules.Positive(source.BroodRankYield, nameof(FishingConfig.BroodRankYield), canonical);
            SchoolSize = GameRules.Positive(source.SchoolSize, nameof(FishingConfig.SchoolSize), canonical);
        }
    }
}
