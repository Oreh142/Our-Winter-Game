using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class HarvestConfig
    {
        [Header("Farmstead")]
        [Min(1)] public int TractorCost = 65;
        [Min(1)] public int DrillCost = 14;
        [Min(1)] public int HeaderCost = 18;
        [Min(1)] public int SpreaderCost = 12;
        [Min(1)] public int WagonCost = 20;
        [Min(1)] public int PloughCost = 16;
        [Min(1)] public int MaxBeds = 576;
        [Min(1)] public int OuterTrees = 83;
        [Min(1)] public int BloomSeconds = 12;
        [Min(1)] public int TrailPasses = 3;
        [Min(1)] public int TrailFadeDays = 2;
        [Min(1)] public int GarageReach = 5;

        [Header("Platform")]
        [Min(0.01f)] public float StopSeconds = 150f;
        [Min(1)] public int StoreCapacity = 80;
        [Min(1)] public int StoreStep = 80;
        [Min(1)] public int UpgradePrice = 60;
        [Min(1)] public int UpgradeWood = 4;
        [Min(1)] public int UpgradeIron = 2;
        [Min(1)] public int FreightStep = 2;
        [Min(1)] public int PlatformLimit = 3;
        [Header("Market")]
        [Min(0.01f)] public float PriceSeconds = 70f;
        [Min(1)] public int BaseSupply = 36;
        [Min(1)] public int MaxOrder = 48;
        [Min(1)] public int Spread = 16;
        [Min(1)] public int MarketImpact = 4;
        [Min(1)] public int PriceFloor = 38;
        [Min(1)] public int PriceCeiling = 245;
        [Min(1)] public int FeedPrice = 6;
        [Min(1)] public int FlourPrice = 3;
        [Min(1)] public int SyrupPrice = 3;
        [Min(1)] public int LurePrice = 5;
        [Min(1)] public int StrawPrice = 1;
        [Min(1)] public int FryPrice = 10;
        [Min(1)] public int SchoolPrice = 17;
        [Min(1)] public int FlightPremium = 3;
        [Header("Construction")]
        [Min(1)] public int BuildRange = 7;
        [Min(1)] public int BuildLimit = 72;
        [Header("Field")]
        [Min(0.01f)] public float WorkingSpeed = 2.5f;
        [Min(1)] public int HeaderCapacity = 12;
        [Min(1)] public int TrailerCapacity = 36;
        [Min(1)] public int FieldYield = 2;
        [Min(1)] public int DrillCapacity = 24;
        [Min(1)] public int WidePrice = 45;
        [Min(1)] public int TankerPrice = 32;
        [Min(1)] public int LargeBinPrice = 65;
        [Min(1)] public int TractorPrice = 130;
        [Min(1)] public int TrailerPrice = 70;
        [Min(0.01f)] public float MachineSeconds = 9f;
        [Min(0.01f)] public float FeedSeconds = 14f;
        [Header("Nursery")]
        [Min(0.01f)] public float Incubation = 90f;
        [Min(0.01f)] public float Rearing = 210f;
        [Min(1)] public int LowCage = 14;
        [Min(1)] public int DeliveryRange = 8;
        [Min(0.01f)] public float SchoolSpeed = 8f;
        [Min(0.01f)] public float TrainingTime = 5f;
        [Min(1)] public int AutoFeedPrice = 38;
        [Min(1)] public int DeepPrice = 65;
    }
}
