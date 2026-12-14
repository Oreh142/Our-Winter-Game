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
}
