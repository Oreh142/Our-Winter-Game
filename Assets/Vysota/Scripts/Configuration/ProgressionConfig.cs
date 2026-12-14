using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Progression")]
    public sealed class ProgressionConfig : ScriptableObject
    {
        [Min(0.0001f)] public int StuntXpStep = 10;
        [Min(0.0001f)] public int StuntXpCap = 20;
        [Min(0.0001f)] public int StuntCheckpoint = 196;
        [Min(0.0001f)] public int StuntCheckpointXP = 20;
        [Min(0.0001f)] public int StuntMaxMultiplier = 5;
        [Min(0.0001f)] public int TricksPerMultiplier = 4;
        [Min(0.0001f)] public float RegrowthBonus = .6f;
        [Min(0.0001f)] public float TrickBonus = .5f;
        [Min(0.0001f)] public float ComboMastery = .4f;
        [Min(0.0001f)] public float ReelBonus = .36f;
        [Min(0.0001f)] public int RankBase = 120;
        [Min(0.0001f)] public int RankCurve = 348;
        [Min(0.0001f)] public int FreightDenominator = 400;
        [Min(0.0001f)] public int BaseQuota = 48;
        [Min(0.0001f)] public int QuotaIncrement = 12;
        [Min(0.0001f)] public int QuotaTierLimit = 20;
        [Min(0.0001f)] public int RewardCadence = 5;
        [Min(0.0001f)] public int CrateCash = 4;
        [Min(0.0001f)] public int CrateFertilizer = 2;
        [Min(0.0001f)] public int WoodYield = 3;
        [Min(0.0001f)] public int ScrapYield = 2;
        [Min(0.0001f)] public int MaxAward = 250;
        [Min(0.0001f)] public int SkillOne = 10;
        [Min(0.0001f)] public int SkillTwo = 50;
        [Min(0.0001f)] public int SkillThree = 100;
        [Min(0.0001f)] public int SkillFour = 200;
        [Min(0.0001f)] public float MasteryReach = .5f;
        [Min(0.0001f)] public float BiteDelay = 1.12f;
        [Min(0.0001f)] public float BiteVariation = .23f;
        [Min(0.0001f)] public float BiteMastery = .15f;
        [Min(0.0001f)] public int MaxRank = 1000;
        [Min(0.0001f)] public int MaxSkill = 200;
    }
}
