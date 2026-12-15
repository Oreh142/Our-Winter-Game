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
        [Min(0.0001f)] public int FelledSaplings = 3;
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
        [Min(1)] public int StumpCount = 6;
        [Min(1)] public int ScrapCount = 6;
        [Min(1)] public float SupplySpacing = 5f;
        [Min(0.0001f)] public float StumpRegrowth = 135f;
        [Min(0.0001f)] public float ScrapRegrowth = 175f;
        [Min(0.0001f)] public float FertilizedGrowth = .5f;
    }
}
