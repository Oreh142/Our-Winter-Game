using System.IO;

namespace Vysota
{
    public sealed class CultivationRules
    {
        public int HardTreeCuts { get; }
        public int TreeCuts { get; }
        public int HardTreeTimber { get; }
        public int TreeTimber { get; }
        public int TreeExperience { get; }
        public int FelledSaplings { get; }
        public float WinterTreeRate { get; }
        public float SpringTreeRate { get; }
        public float SummerTreeRate { get; }
        public float ForestTreeRate { get; }
        public float TreeMastery { get; }
        public int HarvestYield { get; }
        public int SeedYield { get; }
        public int CropExperience { get; }
        public int CollectExperience { get; }
        public float SprayRadius { get; }
        public float BeaconRadius { get; }
        public float SaplingReach { get; }
        public float ChopReach { get; }
        public float ChopInterval { get; }
        public float TreeSeconds { get; }
        public float RyeGrowthSeconds { get; }
        public float BeetGrowthSeconds { get; }
        public float MoonGrowthSeconds { get; }
        public float StarterGrowth { get; }
        public float NightGrowthMultiplier { get; }
        public float FieldMasteryBonus { get; }
        public int BeaconDamage { get; }
        public float BeaconCooldown { get; }
        public int StumpCount { get; }
        public int ScrapCount { get; }
        public float SupplySpacing { get; }
        public float StumpRegrowth { get; }
        public float ScrapRegrowth { get; }
        public float FertilizedGrowth { get; }

        internal CultivationRules(CultivationConfig source, BinaryWriter canonical)
        {
            HardTreeCuts = GameRules.Positive(source.HardTreeCuts, nameof(CultivationConfig.HardTreeCuts), canonical);
            TreeCuts = GameRules.Positive(source.TreeCuts, nameof(CultivationConfig.TreeCuts), canonical);
            HardTreeTimber = GameRules.Positive(source.HardTreeTimber, nameof(CultivationConfig.HardTreeTimber), canonical);
            TreeTimber = GameRules.Positive(source.TreeTimber, nameof(CultivationConfig.TreeTimber), canonical);
            TreeExperience = GameRules.Positive(source.TreeExperience, nameof(CultivationConfig.TreeExperience), canonical);
            FelledSaplings = GameRules.Positive(source.FelledSaplings, nameof(CultivationConfig.FelledSaplings), canonical);
            WinterTreeRate = GameRules.Positive(source.WinterTreeRate, nameof(CultivationConfig.WinterTreeRate), canonical);
            SpringTreeRate = GameRules.Positive(source.SpringTreeRate, nameof(CultivationConfig.SpringTreeRate), canonical);
            SummerTreeRate = GameRules.Positive(source.SummerTreeRate, nameof(CultivationConfig.SummerTreeRate), canonical);
            ForestTreeRate = GameRules.Positive(source.ForestTreeRate, nameof(CultivationConfig.ForestTreeRate), canonical);
            TreeMastery = GameRules.Positive(source.TreeMastery, nameof(CultivationConfig.TreeMastery), canonical);
            HarvestYield = GameRules.Positive(source.HarvestYield, nameof(CultivationConfig.HarvestYield), canonical);
            SeedYield = GameRules.Positive(source.SeedYield, nameof(CultivationConfig.SeedYield), canonical);
            CropExperience = GameRules.Positive(source.CropExperience, nameof(CultivationConfig.CropExperience), canonical);
            CollectExperience = GameRules.Positive(source.CollectExperience, nameof(CultivationConfig.CollectExperience), canonical);
            SprayRadius = GameRules.Positive(source.SprayRadius, nameof(CultivationConfig.SprayRadius), canonical);
            BeaconRadius = GameRules.Positive(source.BeaconRadius, nameof(CultivationConfig.BeaconRadius), canonical);
            SaplingReach = GameRules.Positive(source.SaplingReach, nameof(CultivationConfig.SaplingReach), canonical);
            ChopReach = GameRules.Positive(source.ChopReach, nameof(CultivationConfig.ChopReach), canonical);
            ChopInterval = GameRules.Positive(source.ChopInterval, nameof(CultivationConfig.ChopInterval), canonical);
            TreeSeconds = GameRules.Positive(source.TreeSeconds, nameof(CultivationConfig.TreeSeconds), canonical);
            RyeGrowthSeconds = GameRules.Positive(source.RyeGrowthSeconds, nameof(CultivationConfig.RyeGrowthSeconds), canonical);
            BeetGrowthSeconds = GameRules.Positive(source.BeetGrowthSeconds, nameof(CultivationConfig.BeetGrowthSeconds), canonical);
            MoonGrowthSeconds = GameRules.Positive(source.MoonGrowthSeconds, nameof(CultivationConfig.MoonGrowthSeconds), canonical);
            StarterGrowth = GameRules.Positive(source.StarterGrowth, nameof(CultivationConfig.StarterGrowth), canonical);
            NightGrowthMultiplier = GameRules.Positive(source.NightGrowthMultiplier, nameof(CultivationConfig.NightGrowthMultiplier), canonical);
            FieldMasteryBonus = GameRules.Positive(source.FieldMasteryBonus, nameof(CultivationConfig.FieldMasteryBonus), canonical);
            BeaconDamage = GameRules.Positive(source.BeaconDamage, nameof(CultivationConfig.BeaconDamage), canonical);
            BeaconCooldown = GameRules.Positive(source.BeaconCooldown, nameof(CultivationConfig.BeaconCooldown), canonical);
            StumpCount = GameRules.Positive(source.StumpCount, nameof(CultivationConfig.StumpCount), canonical);
            ScrapCount = GameRules.Positive(source.ScrapCount, nameof(CultivationConfig.ScrapCount), canonical);
            SupplySpacing = GameRules.Positive(source.SupplySpacing, nameof(CultivationConfig.SupplySpacing), canonical);
            StumpRegrowth = GameRules.Positive(source.StumpRegrowth, nameof(CultivationConfig.StumpRegrowth), canonical);
            ScrapRegrowth = GameRules.Positive(source.ScrapRegrowth, nameof(CultivationConfig.ScrapRegrowth), canonical);
            FertilizedGrowth = GameRules.Positive(source.FertilizedGrowth, nameof(CultivationConfig.FertilizedGrowth), canonical);
        }
    }
}
