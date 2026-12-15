using System;

namespace Vysota
{
    [Serializable, ReplicatedEntity]
    public sealed partial class FarmTrade
    {
        // Stable indices are ItemId values. No dependence on row order in the UI.
        public const int Slots=32;
        [Replicated] private TrackedInts _Stock=new(Slots);
        [Replicated] private TrackedInts _Supply=new(Slots);
        [Replicated] private TrackedInts _Demand=new(Slots);
        [Replicated] private TrackedInts _Trend=new(Slots);
        [Replicated] private int _Period;
        [Replicated] private float _MarketRemaining=GameRules.Current.Harvest.PriceSeconds;
        [Replicated] private int _Level;
        [Replicated] private int _BarnSlots;
        [Replicated] private int _Engine;
        [Replicated] private int _Outgoing;
        [Replicated] private int _Departures;
        [Replicated] private int _LastPay;
        [Replicated] private float _Dwell=GameRules.Current.Harvest.StopSeconds;
        [Replicated] private bool _Hold;
        [Replicated] private bool _EmptyTrip;
        [Replicated] private int _Revision;
        [Replicated] private int _LastTrade;
        [Replicated] private ItemId _LastItem;
        [Replicated] private int _LastAmount;
        // Four flatcar places, three bits for a kind plus one cargo flag per place.
        [Replicated] private int _Raiders;
        public bool RaidTrip=>Raiders!=0;
        public int Passenger(int seat)=>(Raiders>>(seat*4))&15;

        public int Used
        {
            get
            {
                int total=0;
                for(int i=0;i<Slots;i++)total+=Stock[i];
                return total;
            }
        }
        public int Capacity => BarnSlots+GameRules.Current.Harvest.StoreCapacity+Level*GameRules.Current.Harvest.StoreStep;
        public int Free => Capacity-Used;
        public int Stored(ItemId id) => (uint)id<Slots?Stock[(int)id]:0;
        public int Available(ItemId id) => GameRules.Current.Harvest.BaseSupply+Supply[(int)id];
        public int Wanted(ItemId id) => GameRules.Current.Harvest.BaseSupply+Demand[(int)id];

        public void Validate()
        {
            if(Stock?.Length!=Slots||Supply?.Length!=Slots||Demand?.Length!=Slots||Trend?.Length!=Slots||
                BarnSlots<0||BarnSlots>1000000||Level<0||Level>GameRules.Current.Harvest.PlatformLimit||Engine<0||Engine>Level||Outgoing<0||Outgoing>Level||
                !Farm.Finite(Dwell)||Dwell<0||!Farm.Finite(MarketRemaining)||MarketRemaining<0||Departures<0||Period<0||
                LastPay<0||LastAmount<0||LastTrade==int.MinValue||LastItem!=ItemId.None&&Market.Base(LastItem)==0)
                throw new System.IO.InvalidDataException("Invalid freight ledger");
            long used=0;
            for(int i=0;i<Slots;i++)
            {
                if(Stock[i]<0||Stock[i]>0&&!Market.Storable((ItemId)i)||
                    Supply[i]<-GameRules.Current.Harvest.BaseSupply||Supply[i]>4096||Demand[i]<-GameRules.Current.Harvest.BaseSupply||Demand[i]>4096)
                    throw new System.IO.InvalidDataException("Invalid warehouse or price");
                used+=Stock[i];
            }
            if(used>Capacity)throw new System.IO.InvalidDataException("Warehouse overflow");
        }
    }
}
