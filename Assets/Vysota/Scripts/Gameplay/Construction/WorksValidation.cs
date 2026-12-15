using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Vysota
{
    public static class WorksValidation
    {
        static bool Normal(float n,float max=100000)=>Farm.Finite(n)&&n>=0&&n<=max;
        static void CheckMill(MillState m)
        {
            if(m==null||m.Job>MillJob.MoonSeeds||!Normal(m.Seconds)||m.Remaining<0||m.Remaining>256||
                (m.Job==MillJob.None)!=(m.Remaining==0))throw new InvalidDataException("Invalid mill job");
        }
        internal static void CheckField(FieldState f)
        {
            if(f.Growth?.Length!=FieldState.Count||f.Pass?.Length!=FieldState.Count||f.Crop?.Length!=FieldState.Count||
                !Normal(f.Irrigation,5)||f.Watered is <0 or >4095||f.Manure is <0 or >4095||f.Straw is <0 or >4095)
                throw new InvalidDataException("Invalid field counters");
            for(int i=0;i<FieldState.Count;i++)
                if(f.Crop[i] is <0 or >3||f.Growth[i] is <0 or >1000||f.Pass[i] is <0 or >=63||
                    f.Crop[i]==0&&(f.Growth[i]>0||f.Wet(i)||f.Fed(i)))throw new InvalidDataException("Invalid crop section");
        }
        public static void Check(WorldState w)
        {
            var a=w.Works;
            var fish=w.Fishery;
            if(w.Trade==null||w.Beasts==null||(uint)w.Trade.Raiders>65535)throw new InvalidDataException("Invalid riders");
            for(int i=0;i<4;i++)
                if((w.Trade.Passenger(i)&7)>(int)BeastKind.Vacuum+1||w.Trade.Passenger(i)==8)throw new InvalidDataException("Invalid rider");
            foreach(var beast in w.Beasts)
                if(beast==null||beast.Intent>Intent.Board||beast.RaidTarget<FarmRaid.WarehouseTarget||
                    beast.Intent is Intent.Withdraw or Intent.Board&&(uint)beast.RaidTarget>3||beast.Loot< -GameRules.Current.Combat.RaidCash||
                    beast.Loot>=FarmTrade.Slots||beast.Loot>0&&Market.Base((ItemId)beast.Loot)==0)
                    throw new InvalidDataException("Invalid raid");
            if(w.Trails==null||w.Horns==null||w.Trails.Count>Trails.Across*Trails.Across)
                throw new InvalidDataException("Invalid road state");
            ulong seen=0;
            foreach(var tile in w.Trails)
            {
                if(tile?.Wear?.Count!=32||tile.Id<1||tile.Id>Trails.Across*Trails.Across||(seen&(1UL<<(tile.Id-1)))!=0)
                    throw new InvalidDataException("Invalid trail patch");
                seen|=1UL<<(tile.Id-1);
            }
            foreach(var horn in w.Horns)
                if(horn==null||horn.Id<=0||horn.Car<1||horn.Car>w.Cars.Count||!Normal(horn.Start,WorldQuery.DayLength)||
                    !Farm.Finite(horn.Origin.x)||!Farm.Finite(horn.Origin.y)||!Farm.Finite(horn.Origin.z))
                    throw new InvalidDataException("Invalid horn");
            if(a?.Livery==null||a.Buildings==null||fish?.Batches==null||a.Buildings.Count>256||fish.Batches.Count>a.Buildings.Count||
                w.Tractor==null||a.Seed?.Length!=3||a.Bin?.Length!=4||a.Cart?.Length!=4||
                a.Meadow?.Length!=Meadow.Count/16||a.Equipment is <0 or >63||!a.Owns(a.Tool)||
                !a.HasTractor&&(a.Equipment!=0||a.Tool!=Implement.None||w.Tractor?.TowCar!=0||a.Lowered||TractorActions.TractorDriver(w)!=null)||
                !a.HasCart&&(a.Puller!=0||a.Cart[3]>0||a.CartCount>0)||
                a.Grain is <0 or >2||a.Lowered&&a.Tool==Implement.None||
                !Farm.Finite(a.CartAt.sqrMagnitude)||!Farm.Finite(a.CartYaw)||!Farm.Finite(a.PourAt.sqrMagnitude)||
                !Normal(a.Pour)||!Normal(a.GrowthClock,1)||a.Water<0||a.Fertilizer<0)
                throw new InvalidDataException("Invalid production data");
            for(int group=0;group<8;group++)
                if(!a.Livery.Owns(group*8+(int)(a.Livery.Installed>>(3*group)&7)))
                    throw new InvalidDataException("Unowned tractor fitting");
            for(int i=0;i<4;i++)
                if(i<3&&a.Seed[i] is <0 or >100000||a.Bin[i] is <0 or >100000||a.Cart[i] is <0 or >100000)
                    throw new InvalidDataException("Invalid crop cargo");
            CheckMill(a.HomeMill);
            var ids=new HashSet<int>();
            foreach(var site in w.Sites)
            {
                if(site==null||site.Kind>SiteKind.Tilled||!ids.Add(site.Id)||!Farm.Finite(site.Pos.sqrMagnitude)||
                    site.Kind==SiteKind.Plot&&(site.Crop>Tool.Moon||!Normal(site.Growth,1))||
                    site.Kind==SiteKind.Tilled&&(site.Watered||site.Growth!=0))
                    throw new InvalidDataException("Invalid site");
            }
            foreach(var obj in w.Objects)ids.Add(obj.Id);
            foreach(var pen in w.Nursery.Pens)ids.Add(pen.Id);
            if(w.Trade==null||w.Beasts==null||(uint)w.Trade.Raiders>65535)throw new InvalidDataException("Invalid riders");
            for(int i=0;i<4;i++)
                if((w.Trade.Passenger(i)&7)>(int)BeastKind.Vacuum+1||w.Trade.Passenger(i)==8)throw new InvalidDataException("Invalid rider");
            foreach(var beast in w.Beasts)ids.Add(beast.Id);
            foreach(var bus in w.BusRuns)ids.Add(bus.Id);
            int barns=0;
            foreach(var b in a.Buildings)
            {
                if(b==null||b.Id<1||b.Id>w.NextId||!ids.Add(b.Id)||b.Kind<=BuildingKind.Field||b.Kind==BuildingKind.Pipe||b.Kind>BuildingKind.Shed||
                    (uint)b.Turn>=4||IslandPlots.IslandAt(b.Pos)!=0||!Farm.Finite(b.Pos.y)||WorldQuery.Snap(b.Pos)!=b.Pos||
                    b.Field!=null||b.Grant||(b.Kind==BuildingKind.Mill)!=(b.Mill!=null))
                    throw new InvalidDataException("Invalid grid building");
                if(b.Kind==BuildingKind.Barn)barns++;
                if(b.Mill!=null)CheckMill(b.Mill);
                if(b.Batch!=0&&fish.Find(b.Batch)?.Facility!=b.Id)throw new InvalidDataException("Lost school");
            }
            if(a.Grants!=0||barns*GameRules.Current.Harvest.StoreStep!=w.Trade.BarnSlots)
                throw new InvalidDataException("Building ledger mismatch");
            var pilots=new HashSet<ulong>();
            foreach(var lot in fish.Batches)
            {
                if(lot==null||lot.Id<=0||lot.Id>w.NextId||!ids.Add(lot.Id)||lot.Line<FishLine.Spark||lot.Line>FishLine.Ironback||
                    lot.Stage<LifeStage.Eggs||lot.Stage>LifeStage.Returning||!Normal(lot.Progress,1)||!Normal(lot.Winch)||
                    !Farm.Finite(lot.Center.sqrMagnitude)||!Normal(lot.DistanceTime)||!Normal(lot.JoinTime)||
                    lot.Followers<0||lot.Followers>lot.Count||lot.Contract<0||lot.Contract>100000||
                    (lot.Stage==LifeStage.Guided)!=(lot.Pilot!=0)||lot.Pilot!=0&&!pilots.Add(lot.Pilot))
                    throw new InvalidDataException("Invalid brood");
                var home=a.Find(lot.Facility);
                if(home?.Batch!=lot.Id||home.Kind!=(lot.Stage is LifeStage.Eggs or LifeStage.Fry?BuildingKind.Incubator:BuildingKind.Cage))
                    throw new InvalidDataException("Invalid brood owner");
            }
        }
    }
}
