using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Cultivation")]
    public sealed class CultivationConfig : ScriptableObject
    {
        [Min(0.0001f)] public int HardTreeCuts = 4;
        [Min(0.0001f)] public int TreeCuts = 3;
        [Min(0.0001f)] public int HardTreeTimber = 3;
        [Min(0.0001f)] public int TreeTimber = 2;
        [Min(0.0001f)] public int TreeExperience = 6;
        [Min(0.0001f)] public int FelledSaplings = 1;
        [Min(0.0001f)] public float WinterTreeRate = .85f;
        [Min(0.0001f)] public float SpringTreeRate = 1.35f;
        [Min(0.0001f)] public float SummerTreeRate = 1.12f;
        [Min(0.0001f)] public float ForestTreeRate = 1.4f;
        [Min(0.0001f)] public float TreeMastery = .25f;
        [Min(0.0001f)] public int HarvestYield = 2;
        [Min(0.0001f)] public int SeedYield = 2;
        [Min(0.0001f)] public int CropExperience = 4;
        [Min(0.0001f)] public int CollectExperience = 3;
        [Min(0.0001f)] public float SprayRadius = 4.6f;
        [Min(0.0001f)] public float BeaconRadius = 6f;
        [Min(0.0001f)] public float SaplingReach = 4.25f;
        [Min(0.0001f)] public float ChopReach = 3.28f;
        [Min(0.0001f)] public float ChopInterval = .63f;
        [Min(0.0001f)] public float TreeSeconds = 102;
        [Min(0.0001f)] public float RyeGrowthSeconds = 38f;
        [Min(0.0001f)] public float BeetGrowthSeconds = 55f;
        [Min(0.0001f)] public float MoonGrowthSeconds = 78f;
        [Min(0.0001f)] public float StarterGrowth = .48f;
        [Min(0.0001f)] public float NightGrowthMultiplier = 1.5f;
        [Min(0.0001f)] public float FieldMasteryBonus = .35f;
        [Min(0.0001f)] public int BeaconDamage = 10;
        [Min(0.0001f)] public float BeaconCooldown = 2.25f;
        [Min(0.0001f)] public float StumpRegrowth = 135f;
        [Min(0.0001f)] public float ScrapRegrowth = 175f;
        [Min(0.0001f)] public float FertilizedGrowth = .5f;
    }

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
            StumpRegrowth = GameRules.Positive(source.StumpRegrowth, nameof(CultivationConfig.StumpRegrowth), canonical);
            ScrapRegrowth = GameRules.Positive(source.ScrapRegrowth, nameof(CultivationConfig.ScrapRegrowth), canonical);
            FertilizedGrowth = GameRules.Positive(source.FertilizedGrowth, nameof(CultivationConfig.FertilizedGrowth), canonical);
        }
    }
}
