using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Economy")]
    public sealed class EconomyConfig : ScriptableObject
    {
        public HarvestConfig Harvest = new();
        [Min(0.0001f)] public int FirstOrderRye = 4;
        [Min(0.0001f)] public int FirstOrderBeet = 2;
        [Min(0.0001f)] public int SecondOrderBeet = 4;
        [Min(0.0001f)] public int SecondOrderOther = 2;
        [Min(0.0001f)] public int MaxOrderBeds = 4;
        [Min(0.0001f)] public int OrderYield = 2;
        [Min(0.0001f)] public int FreightFloor = 8;
        [Min(0.0001f)] public int FreightGrowthCap = 12;
        [Min(0.0001f)] public int FreightGrowth = 2;
        [Min(0.0001f)] public int FreightBase = 2;
        [Min(0.0001f)] public int MoonFreight = 2;
        [Min(0.0001f)] public int WinterPremium = 2;
        [Min(0.0001f)] public int PremiumUnits = 2;
        [Min(0.0001f)] public int FreightXP = 16;
        [Min(0.0001f)] public int FirstPackWood = 3;
        [Min(0.0001f)] public int FirstPackIron = 2;
        [Min(0.0001f)] public int SecondPackWood = 6;
        [Min(0.0001f)] public int SecondPackIron = 4;
        [Min(0.0001f)] public int WoodPrice = 1;
        [Min(0.0001f)] public int IronPrice = 2;
        [Min(0.0001f)] public int RyePrice = 1;
        [Min(0.0001f)] public int BeetPrice = 1;
        [Min(0.0001f)] public int MoonPrice = 2;
        [Min(0.0001f)] public int SparkPrice = 3;
        [Min(0.0001f)] public int WhalePrice = 6;
        [Min(0.0001f)] public int BreadRye = 2;
        [Min(0.0001f)] public int BreadHeal = 45;
        [Min(0.0001f)] public int SickleIron = 2;
        [Min(0.0001f)] public int SickleMoon = 1;
        [Min(0.0001f)] public int SicklePrice = 4;
        [Min(0.0001f)] public int FertilizerBeet = 1;
        [Min(0.0001f)] public int FertilizerPrice = 1;
        [Min(0.0001f)] public int FertilizerYield = 4;
        [Min(0.0001f)] public int FirstPackCost = 65;
        [Min(0.0001f)] public int SecondPackCost = 240;
        [Min(0.0001f)] public int SmallPack = 32;
        [Min(0.0001f)] public int MediumPack = 48;
        [Min(0.0001f)] public int LargePack = 72;
    }
}
