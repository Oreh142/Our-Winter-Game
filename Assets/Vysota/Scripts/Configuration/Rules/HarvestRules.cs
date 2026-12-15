using System.IO;

namespace Vysota
{
    public sealed class HarvestRules
    {
        public float StopSeconds { get; }
        public int StoreCapacity { get; }
        public int StoreStep { get; }
        public int UpgradePrice { get; }
        public int UpgradeWood { get; }
        public int UpgradeIron { get; }
        public int FreightStep { get; }
        public int PlatformLimit { get; }
        public float PriceSeconds { get; }
        public int BaseSupply { get; }
        public int MaxOrder { get; }
        public int Spread { get; }
        public int MarketImpact { get; }
        public int PriceFloor { get; }
        public int PriceCeiling { get; }
        public int FeedPrice { get; }
        public int FlourPrice { get; }
        public int SyrupPrice { get; }
        public int LurePrice { get; }
        public int StrawPrice { get; }
        public int FryPrice { get; }
        public int SchoolPrice { get; }
        public int FlightPremium { get; }
        public int TractorCost { get; }
        public int DrillCost { get; }
        public int HeaderCost { get; }
        public int SpreaderCost { get; }
        public int WagonCost { get; }
        public int PloughCost { get; }
        public int MaxBeds { get; }
        public int OuterTrees { get; }
        public int BloomSeconds { get; }
        public int TrailPasses { get; }
        public int TrailFadeDays { get; }
        public int GarageReach { get; }
        public int BuildRange { get; }
        public int BuildLimit { get; }
        public float WorkingSpeed { get; }
        public int HeaderCapacity { get; }
        public int TrailerCapacity { get; }
        public int FieldYield { get; }
        public int DrillCapacity { get; }
        public int WidePrice { get; }
        public int TankerPrice { get; }
        public int LargeBinPrice { get; }
        public int TractorPrice { get; }
        public int TrailerPrice { get; }
        public float MachineSeconds { get; }
        public float FeedSeconds { get; }
        public float Incubation { get; }
        public float Rearing { get; }
        public int LowCage { get; }
        public int DeliveryRange { get; }
        public float SchoolSpeed { get; }
        public float TrainingTime { get; }
        public int AutoFeedPrice { get; }
        public int DeepPrice { get; }

        internal HarvestRules(HarvestConfig data, BinaryWriter canonical)
        {
            if(data==null) throw new InvalidDataException("Missing Economy.Harvest");
            StopSeconds = GameRules.Positive(data.StopSeconds, nameof(data.StopSeconds), canonical);
            StoreCapacity = GameRules.Positive(data.StoreCapacity, nameof(data.StoreCapacity), canonical);
            StoreStep = GameRules.Positive(data.StoreStep, nameof(data.StoreStep), canonical);
            UpgradePrice = GameRules.Positive(data.UpgradePrice, nameof(data.UpgradePrice), canonical);
            UpgradeWood = GameRules.Positive(data.UpgradeWood, nameof(data.UpgradeWood), canonical);
            UpgradeIron = GameRules.Positive(data.UpgradeIron, nameof(data.UpgradeIron), canonical);
            FreightStep = GameRules.Positive(data.FreightStep, nameof(data.FreightStep), canonical);
            PlatformLimit = GameRules.Positive(data.PlatformLimit, nameof(data.PlatformLimit), canonical);
            PriceSeconds = GameRules.Positive(data.PriceSeconds, nameof(data.PriceSeconds), canonical);
            BaseSupply = GameRules.Positive(data.BaseSupply, nameof(data.BaseSupply), canonical);
            MaxOrder = GameRules.Positive(data.MaxOrder, nameof(data.MaxOrder), canonical);
            Spread = GameRules.Positive(data.Spread, nameof(data.Spread), canonical);
            MarketImpact = GameRules.Positive(data.MarketImpact, nameof(data.MarketImpact), canonical);
            PriceFloor = GameRules.Positive(data.PriceFloor, nameof(data.PriceFloor), canonical);
            PriceCeiling = GameRules.Positive(data.PriceCeiling, nameof(data.PriceCeiling), canonical);
            FeedPrice = GameRules.Positive(data.FeedPrice, nameof(data.FeedPrice), canonical);
            FlourPrice = GameRules.Positive(data.FlourPrice, nameof(data.FlourPrice), canonical);
            SyrupPrice = GameRules.Positive(data.SyrupPrice, nameof(data.SyrupPrice), canonical);
            LurePrice = GameRules.Positive(data.LurePrice, nameof(data.LurePrice), canonical);
            StrawPrice = GameRules.Positive(data.StrawPrice, nameof(data.StrawPrice), canonical);
            FryPrice = GameRules.Positive(data.FryPrice, nameof(data.FryPrice), canonical);
            SchoolPrice = GameRules.Positive(data.SchoolPrice, nameof(data.SchoolPrice), canonical);
            FlightPremium = GameRules.Positive(data.FlightPremium, nameof(data.FlightPremium), canonical);
            TractorCost = GameRules.Positive(data.TractorCost, nameof(data.TractorCost), canonical);
            DrillCost = GameRules.Positive(data.DrillCost, nameof(data.DrillCost), canonical);
            HeaderCost = GameRules.Positive(data.HeaderCost, nameof(data.HeaderCost), canonical);
            SpreaderCost = GameRules.Positive(data.SpreaderCost, nameof(data.SpreaderCost), canonical);
            WagonCost = GameRules.Positive(data.WagonCost, nameof(data.WagonCost), canonical);
            PloughCost = GameRules.Positive(data.PloughCost, nameof(data.PloughCost), canonical);
            MaxBeds = GameRules.Positive(data.MaxBeds, nameof(data.MaxBeds), canonical);
            OuterTrees = GameRules.Positive(data.OuterTrees, nameof(data.OuterTrees), canonical);
            BloomSeconds = GameRules.Positive(data.BloomSeconds, nameof(data.BloomSeconds), canonical);
            TrailPasses = GameRules.Positive(data.TrailPasses, nameof(data.TrailPasses), canonical);
            TrailFadeDays = GameRules.Positive(data.TrailFadeDays, nameof(data.TrailFadeDays), canonical);
            GarageReach = GameRules.Positive(data.GarageReach, nameof(data.GarageReach), canonical);
            BuildRange = GameRules.Positive(data.BuildRange, nameof(data.BuildRange), canonical);
            BuildLimit = GameRules.Positive(data.BuildLimit, nameof(data.BuildLimit), canonical);
            WorkingSpeed = GameRules.Positive(data.WorkingSpeed, nameof(data.WorkingSpeed), canonical);
            HeaderCapacity = GameRules.Positive(data.HeaderCapacity, nameof(data.HeaderCapacity), canonical);
            TrailerCapacity = GameRules.Positive(data.TrailerCapacity, nameof(data.TrailerCapacity), canonical);
            FieldYield = GameRules.Positive(data.FieldYield, nameof(data.FieldYield), canonical);
            DrillCapacity = GameRules.Positive(data.DrillCapacity, nameof(data.DrillCapacity), canonical);
            WidePrice = GameRules.Positive(data.WidePrice, nameof(data.WidePrice), canonical);
            TankerPrice = GameRules.Positive(data.TankerPrice, nameof(data.TankerPrice), canonical);
            LargeBinPrice = GameRules.Positive(data.LargeBinPrice, nameof(data.LargeBinPrice), canonical);
            TractorPrice = GameRules.Positive(data.TractorPrice, nameof(data.TractorPrice), canonical);
            TrailerPrice = GameRules.Positive(data.TrailerPrice, nameof(data.TrailerPrice), canonical);
            MachineSeconds = GameRules.Positive(data.MachineSeconds, nameof(data.MachineSeconds), canonical);
            FeedSeconds = GameRules.Positive(data.FeedSeconds, nameof(data.FeedSeconds), canonical);
            Incubation = GameRules.Positive(data.Incubation, nameof(data.Incubation), canonical);
            Rearing = GameRules.Positive(data.Rearing, nameof(data.Rearing), canonical);
            LowCage = GameRules.Positive(data.LowCage, nameof(data.LowCage), canonical);
            DeliveryRange = GameRules.Positive(data.DeliveryRange, nameof(data.DeliveryRange), canonical);
            SchoolSpeed = GameRules.Positive(data.SchoolSpeed, nameof(data.SchoolSpeed), canonical);
            TrainingTime = GameRules.Positive(data.TrainingTime, nameof(data.TrainingTime), canonical);
            AutoFeedPrice = GameRules.Positive(data.AutoFeedPrice, nameof(data.AutoFeedPrice), canonical);
            DeepPrice = GameRules.Positive(data.DeepPrice, nameof(data.DeepPrice), canonical);
            if(MaxBeds>1024 || OuterTrees>240 || GarageReach>9 || BuildRange>8 || PlatformLimit > 3 || MaxOrder > 256 || BaseSupply > 1000 || PriceFloor >= 100 ||
               PriceCeiling <= 100 || PriceCeiling > 500 || BuildLimit > 256 ||
               DrillCapacity < 12 || HeaderCapacity < FieldYield + 1 || Spread > 100)
                throw new InvalidDataException("Invalid freight, field or market limits");
        }
    }
}
