using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Economy")]
    public sealed class EconomyConfig : ScriptableObject
    {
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

    public sealed class EconomyRules
    {
        public int FirstOrderRye { get; }
        public int FirstOrderBeet { get; }
        public int SecondOrderBeet { get; }
        public int SecondOrderOther { get; }
        public int MaxOrderBeds { get; }
        public int OrderYield { get; }
        public int FreightFloor { get; }
        public int FreightGrowthCap { get; }
        public int FreightGrowth { get; }
        public int FreightBase { get; }
        public int MoonFreight { get; }
        public int WinterPremium { get; }
        public int PremiumUnits { get; }
        public int FreightXP { get; }
        public int FirstPackWood { get; }
        public int FirstPackIron { get; }
        public int SecondPackWood { get; }
        public int SecondPackIron { get; }
        public int WoodPrice { get; }
        public int IronPrice { get; }
        public int RyePrice { get; }
        public int BeetPrice { get; }
        public int MoonPrice { get; }
        public int SparkPrice { get; }
        public int WhalePrice { get; }
        public int BreadRye { get; }
        public int BreadHeal { get; }
        public int SickleIron { get; }
        public int SickleMoon { get; }
        public int SicklePrice { get; }
        public int FertilizerBeet { get; }
        public int FertilizerPrice { get; }
        public int FertilizerYield { get; }
        public int FirstPackCost { get; }
        public int SecondPackCost { get; }
        public int SmallPack { get; }
        public int MediumPack { get; }
        public int LargePack { get; }

        internal EconomyRules(EconomyConfig source, BinaryWriter canonical)
        {
            FirstOrderRye = GameRules.Positive(source.FirstOrderRye, nameof(EconomyConfig.FirstOrderRye), canonical);
            FirstOrderBeet = GameRules.Positive(source.FirstOrderBeet, nameof(EconomyConfig.FirstOrderBeet), canonical);
            SecondOrderBeet = GameRules.Positive(source.SecondOrderBeet, nameof(EconomyConfig.SecondOrderBeet), canonical);
            SecondOrderOther = GameRules.Positive(source.SecondOrderOther, nameof(EconomyConfig.SecondOrderOther), canonical);
            MaxOrderBeds = GameRules.Positive(source.MaxOrderBeds, nameof(EconomyConfig.MaxOrderBeds), canonical);
            OrderYield = GameRules.Positive(source.OrderYield, nameof(EconomyConfig.OrderYield), canonical);
            FreightFloor = GameRules.Positive(source.FreightFloor, nameof(EconomyConfig.FreightFloor), canonical);
            FreightGrowthCap = GameRules.Positive(source.FreightGrowthCap, nameof(EconomyConfig.FreightGrowthCap), canonical);
            FreightGrowth = GameRules.Positive(source.FreightGrowth, nameof(EconomyConfig.FreightGrowth), canonical);
            FreightBase = GameRules.Positive(source.FreightBase, nameof(EconomyConfig.FreightBase), canonical);
            MoonFreight = GameRules.Positive(source.MoonFreight, nameof(EconomyConfig.MoonFreight), canonical);
            WinterPremium = GameRules.Positive(source.WinterPremium, nameof(EconomyConfig.WinterPremium), canonical);
            PremiumUnits = GameRules.Positive(source.PremiumUnits, nameof(EconomyConfig.PremiumUnits), canonical);
            FreightXP = GameRules.Positive(source.FreightXP, nameof(EconomyConfig.FreightXP), canonical);
            FirstPackWood = GameRules.Positive(source.FirstPackWood, nameof(EconomyConfig.FirstPackWood), canonical);
            FirstPackIron = GameRules.Positive(source.FirstPackIron, nameof(EconomyConfig.FirstPackIron), canonical);
            SecondPackWood = GameRules.Positive(source.SecondPackWood, nameof(EconomyConfig.SecondPackWood), canonical);
            SecondPackIron = GameRules.Positive(source.SecondPackIron, nameof(EconomyConfig.SecondPackIron), canonical);
            WoodPrice = GameRules.Positive(source.WoodPrice, nameof(EconomyConfig.WoodPrice), canonical);
            IronPrice = GameRules.Positive(source.IronPrice, nameof(EconomyConfig.IronPrice), canonical);
            RyePrice = GameRules.Positive(source.RyePrice, nameof(EconomyConfig.RyePrice), canonical);
            BeetPrice = GameRules.Positive(source.BeetPrice, nameof(EconomyConfig.BeetPrice), canonical);
            MoonPrice = GameRules.Positive(source.MoonPrice, nameof(EconomyConfig.MoonPrice), canonical);
            SparkPrice = GameRules.Positive(source.SparkPrice, nameof(EconomyConfig.SparkPrice), canonical);
            WhalePrice = GameRules.Positive(source.WhalePrice, nameof(EconomyConfig.WhalePrice), canonical);
            BreadRye = GameRules.Positive(source.BreadRye, nameof(EconomyConfig.BreadRye), canonical);
            BreadHeal = GameRules.Positive(source.BreadHeal, nameof(EconomyConfig.BreadHeal), canonical);
            SickleIron = GameRules.Positive(source.SickleIron, nameof(EconomyConfig.SickleIron), canonical);
            SickleMoon = GameRules.Positive(source.SickleMoon, nameof(EconomyConfig.SickleMoon), canonical);
            SicklePrice = GameRules.Positive(source.SicklePrice, nameof(EconomyConfig.SicklePrice), canonical);
            FertilizerBeet = GameRules.Positive(source.FertilizerBeet, nameof(EconomyConfig.FertilizerBeet), canonical);
            FertilizerPrice = GameRules.Positive(source.FertilizerPrice, nameof(EconomyConfig.FertilizerPrice), canonical);
            FertilizerYield = GameRules.Positive(source.FertilizerYield, nameof(EconomyConfig.FertilizerYield), canonical);
            FirstPackCost = GameRules.Positive(source.FirstPackCost, nameof(EconomyConfig.FirstPackCost), canonical);
            SecondPackCost = GameRules.Positive(source.SecondPackCost, nameof(EconomyConfig.SecondPackCost), canonical);
            SmallPack = GameRules.Positive(source.SmallPack, nameof(EconomyConfig.SmallPack), canonical);
            MediumPack = GameRules.Positive(source.MediumPack, nameof(EconomyConfig.MediumPack), canonical);
            LargePack = GameRules.Positive(source.LargePack, nameof(EconomyConfig.LargePack), canonical);
        }
    }
}
