using System.IO;

namespace Vysota
{
    public sealed class ProgressionRules
    {
        public int StuntXpStep { get; }
        public int StuntXpCap { get; }
        public int StuntCheckpoint { get; }
        public int StuntCheckpointXP { get; }
        public int StuntMaxMultiplier { get; }
        public int TricksPerMultiplier { get; }
        public float RegrowthBonus { get; }
        public float TrickBonus { get; }
        public float ComboMastery { get; }
        public float ReelBonus { get; }
        public int RankBase { get; }
        public int RankCurve { get; }
        public int FreightDenominator { get; }
        public int BaseQuota { get; }
        public int QuotaIncrement { get; }
        public int QuotaTierLimit { get; }
        public int RewardCadence { get; }
        public int CrateCash { get; }
        public int CrateFertilizer { get; }
        public int WoodYield { get; }
        public int ScrapYield { get; }
        public int MaxAward { get; }
        public int SkillOne { get; }
        public int SkillTwo { get; }
        public int SkillThree { get; }
        public int SkillFour { get; }
        public float MasteryReach { get; }
        public float BiteDelay { get; }
        public float BiteVariation { get; }
        public float BiteMastery { get; }
        public int MaxRank { get; }
        public int MaxSkill { get; }

        internal ProgressionRules(ProgressionConfig source, BinaryWriter canonical)
        {
            StuntXpStep = GameRules.Positive(source.StuntXpStep, nameof(ProgressionConfig.StuntXpStep), canonical);
            StuntXpCap = GameRules.Positive(source.StuntXpCap, nameof(ProgressionConfig.StuntXpCap), canonical);
            StuntCheckpoint = GameRules.Positive(source.StuntCheckpoint, nameof(ProgressionConfig.StuntCheckpoint), canonical);
            StuntCheckpointXP = GameRules.Positive(source.StuntCheckpointXP, nameof(ProgressionConfig.StuntCheckpointXP), canonical);
            StuntMaxMultiplier = GameRules.Positive(source.StuntMaxMultiplier, nameof(ProgressionConfig.StuntMaxMultiplier), canonical);
            TricksPerMultiplier = GameRules.Positive(source.TricksPerMultiplier, nameof(ProgressionConfig.TricksPerMultiplier), canonical);
            RegrowthBonus = GameRules.Positive(source.RegrowthBonus, nameof(ProgressionConfig.RegrowthBonus), canonical);
            TrickBonus = GameRules.Positive(source.TrickBonus, nameof(ProgressionConfig.TrickBonus), canonical);
            ComboMastery = GameRules.Positive(source.ComboMastery, nameof(ProgressionConfig.ComboMastery), canonical);
            ReelBonus = GameRules.Positive(source.ReelBonus, nameof(ProgressionConfig.ReelBonus), canonical);
            RankBase = GameRules.Positive(source.RankBase, nameof(ProgressionConfig.RankBase), canonical);
            RankCurve = GameRules.Positive(source.RankCurve, nameof(ProgressionConfig.RankCurve), canonical);
            FreightDenominator = GameRules.Positive(source.FreightDenominator, nameof(ProgressionConfig.FreightDenominator), canonical);
            BaseQuota = GameRules.Positive(source.BaseQuota, nameof(ProgressionConfig.BaseQuota), canonical);
            QuotaIncrement = GameRules.Positive(source.QuotaIncrement, nameof(ProgressionConfig.QuotaIncrement), canonical);
            QuotaTierLimit = GameRules.Positive(source.QuotaTierLimit, nameof(ProgressionConfig.QuotaTierLimit), canonical);
            RewardCadence = GameRules.Positive(source.RewardCadence, nameof(ProgressionConfig.RewardCadence), canonical);
            CrateCash = GameRules.Positive(source.CrateCash, nameof(ProgressionConfig.CrateCash), canonical);
            CrateFertilizer = GameRules.Positive(source.CrateFertilizer, nameof(ProgressionConfig.CrateFertilizer), canonical);
            WoodYield = GameRules.Positive(source.WoodYield, nameof(ProgressionConfig.WoodYield), canonical);
            ScrapYield = GameRules.Positive(source.ScrapYield, nameof(ProgressionConfig.ScrapYield), canonical);
            MaxAward = GameRules.Positive(source.MaxAward, nameof(ProgressionConfig.MaxAward), canonical);
            SkillOne = GameRules.Positive(source.SkillOne, nameof(ProgressionConfig.SkillOne), canonical);
            SkillTwo = GameRules.Positive(source.SkillTwo, nameof(ProgressionConfig.SkillTwo), canonical);
            SkillThree = GameRules.Positive(source.SkillThree, nameof(ProgressionConfig.SkillThree), canonical);
            SkillFour = GameRules.Positive(source.SkillFour, nameof(ProgressionConfig.SkillFour), canonical);
            MasteryReach = GameRules.Positive(source.MasteryReach, nameof(ProgressionConfig.MasteryReach), canonical);
            BiteDelay = GameRules.Positive(source.BiteDelay, nameof(ProgressionConfig.BiteDelay), canonical);
            BiteVariation = GameRules.Positive(source.BiteVariation, nameof(ProgressionConfig.BiteVariation), canonical);
            BiteMastery = GameRules.Positive(source.BiteMastery, nameof(ProgressionConfig.BiteMastery), canonical);
            MaxRank = GameRules.Positive(source.MaxRank, nameof(ProgressionConfig.MaxRank), canonical);
            MaxSkill = GameRules.Positive(source.MaxSkill, nameof(ProgressionConfig.MaxSkill), canonical);
        }
    }
}
