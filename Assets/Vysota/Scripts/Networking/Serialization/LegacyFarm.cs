using System;
using System.Collections.Generic;
using System.IO;

namespace Vysota.Net
{
    // Frozen layout for formats 03..0A. Wire fills fields by name in ordinal order.
#pragma warning disable CS0649
    internal sealed class LegacyWorkshop
    {
        public int Boards,Frames,Plates,Drives,Sprinklers,Beacons,Rank;
        public int[] Home=new int[3];
    }

    internal sealed class LegacyFarm
    {
        public int Seed, NextId, Day, Orders, Bosses, Kills;
        public float Time;
        public Phase Phase;
        public int Wood, Iron, Money, Fertilizer, SickleLevel;
        public int[] Seeds, Harvest;
        public List<Worker> Workers;
        public List<ParkedCar> Cars = new() { new ParkedCar { Pos=CrewActions.Parking(1) } };
        public List<Site> Sites;
        public List<Beast> Beasts;
        public int PackLevel, SmallFish, BigFish;
        public int[] Slots;
        public int Islands;
        public TractorState Tractor=new();
        public Career Career=new();
        public Hatchery Nursery=new();
        public int Saplings=GameRules.Current.World.StartSaplings;
        public LegacyWorkshop Workshop=new();
        public byte Tamed;
        public ulong Caught;
        public int Wave, BossOrder;
        public float Dispatch, Incursion;
        public string Notice;
        public int NoticeId;
#pragma warning restore CS0649

        internal WorldState Convert()
        {
            if (Harvest?.Length != 3 || Seeds?.Length != 3 || Workers == null || Workshop == null)
                throw new InvalidDataException("Ошибка запасов старой фермы");
            var w = new WorldState {
                Seed=Seed, NextId=NextId, Day=Day, Orders=Orders, Bosses=Bosses, Kills=Kills,
                Time=Time, Phase=Phase, Money=Money, Workers=Workers, Cars=Cars, Sites=Sites,
                Beasts=Beasts, Islands=Islands, Tractor=Tractor, Career=Career, Nursery=Nursery,
                Workshop=new Workshop { Rank=Workshop.Rank, Home=Workshop.Home }, Tamed=Tamed,
                Caught=Caught, Wave=Wave, BossOrder=BossOrder, Dispatch=Dispatch, Incursion=Incursion,
                Notice=Notice, NoticeId=NoticeId
            };
            if (Workers.Count == 0) Farm.Join(w,1,"Бригадир");
            Workers[0].Pack = ConvertPack(w);
            Workers[0].Profile = "host";
            for(int i=1;i<Workers.Count;i++) Workers[i].Pack=PackInventory.Starter();
            return w;
        }

        Inventory ConvertPack(WorldState w)
        {
            // The totals owned the goods. The old grid was just a layout, possibly stale.
            int[] totals = { 0, Harvest[0], Harvest[1], Harvest[2], Wood, Iron, SmallFish, BigFish,
                Fertilizer, Seeds[0], Seeds[1], Seeds[2], Workshop.Boards, Workshop.Frames,
                Workshop.Plates, Workshop.Drives, Saplings, 1, 1, Workshop.Sprinklers, Workshop.Beacons, 1 };
            var goods = new List<ItemStack>();
            for(int i=1;i<totals.Length;i++)
                if(totals[i]>0) goods.Add(new ItemStack((ItemId)i,totals[i]));
            var remaining = new Inventory { Tier=Math.Clamp(PackLevel,0,PackEconomy.MaxPack) };
            if (!PackEconomy.Receive(w,remaining,goods.ToArray(),true,out _))
                throw new InvalidDataException("Запасы старой фермы не помещаются в рюкзак");
            var slots = new ItemStack[Inventory.Size];
            for(int i=0;i<Math.Min(Slots?.Length??0,slots.Length);i++)
            {
                int packed=Slots[i];
                var id=(ItemId)(packed & 15);
                int count=Math.Min(packed >> 4,remaining[id]);
                if(count<=0)continue;
                count=Math.Min(count,Items.Get(id).StackLimit);
                slots[i]=new ItemStack(id,count);
                remaining.TryRemove(id,count);
            }
            var bag=Inventory.Restore(remaining.Tier,slots);
            for(int i=0;i<Inventory.Size;i++)
            {
                var cell=remaining[i];
                if(!cell.Empty&&!bag.TryAdd(cell.Id,cell.Count))throw new InvalidDataException("Ошибка переноса предметов");
            }
            bag.SetToolLevel(ItemId.Sickle,Math.Clamp(SickleLevel,0,WorldQuery.MaxSickle));
            bag.TrySelect(bag.Find(ItemId.Sickle));
            return bag;
        }
    }
}
