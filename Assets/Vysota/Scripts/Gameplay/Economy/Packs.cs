using System;

namespace Vysota
{
    public static class PackEconomy
    {
        public const int MaxPack = 2;
        public static int FirstPackCost => GameRules.Current.Economy.FirstPackCost;
        public static int SecondPackCost => GameRules.Current.Economy.SecondPackCost;

        public static int PackCapacity(IInventoryView bag) => bag.Tier switch {
            0 => GameRules.Current.Economy.SmallPack,
            1 => GameRules.Current.Economy.MediumPack,
            _ => GameRules.Current.Economy.LargePack
        };

        static (int wood,int iron,int price,int capacity) Expansion(IInventoryView bag)
        {
            var rules = GameRules.Current.Economy;
            return bag.Tier == 0 ? (rules.FirstPackWood,rules.FirstPackIron,FirstPackCost,rules.MediumPack) :
                (rules.SecondPackWood,rules.SecondPackIron,SecondPackCost,rules.LargePack);
        }

        public static string PackCost(IInventoryView bag)
        {
            if (bag.Tier >= MaxPack) return Loc.Get("Pack.MaxTier");
            var part = Expansion(bag);
            return Loc.Format("Pack.Cost", part.wood, part.iron, part.price);
        }

        internal static string ExpandPack(WorldState w, Inventory bag, bool act, out bool ok)
        {
            ok = false;
            if (bag.Tier >= MaxPack) return PackCost(bag);
            var part = Expansion(bag);
            if (bag[ItemId.Wood] < part.wood || bag[ItemId.Iron] < part.iron || w.Money < part.price)
                return Loc.Get("Pack.Requires") + PackCost(bag);
            ok = true;
            if (!act) return Loc.Get("Pack.ExpandTo") + part.capacity + Loc.Get("Pack.Places");
            bag.TryRemove(ItemId.Wood,part.wood);
            bag.TryRemove(ItemId.Iron,part.iron);
            w.Money -= part.price;
            bag.Tier++;
            return Loc.Get("Pack.ExpandedTo") + PackCapacity(bag) + Loc.Get("Pack.Places");
        }

        // Sell only the owner's surplus. Include incoming goods before choosing what to
        // sell so a full bag can accept a contract crop without allocating a temporary slot.
        static readonly ItemId[] SaleOrder = {
            ItemId.Wood, ItemId.Rye, ItemId.Beet, ItemId.Iron, ItemId.Moon, ItemId.Spark, ItemId.Whale,
            ItemId.Straw, ItemId.Flour, ItemId.Syrup, ItemId.Feed, ItemId.Lure
        };

        static int Reserve(WorldState w,IInventoryView bag,ItemId id) => id switch
        {
            ItemId.Wood => bag.Tier==1?GameRules.Current.Economy.SecondPackWood:4,
            ItemId.Iron => bag.Tier==1?GameRules.Current.Economy.SecondPackIron:3,
            ItemId.Rye or ItemId.Beet or ItemId.Moon => Freight.Missing(w,(int)id-1),
            _ => 0
        };

        static bool Settle(WorldState w, IInventory bag, ReadOnlySpan<ItemStack> incoming,
            bool sellAll, bool act, out int income)
        {
            income = 0;
            Span<ItemStack> costs = stackalloc ItemStack[SaleOrder.Length];
            Span<ItemStack> gains = incoming.Length <= Inventory.Size
                ? stackalloc ItemStack[incoming.Length] : new ItemStack[incoming.Length];
            long over = bag.Load - PackCapacity(bag), proceeds = 0;
            Span<ItemStack> sales = stackalloc ItemStack[SaleOrder.Length];
            int saleCount=0;
            int spent = 0, added = 0;
            foreach (var item in incoming)
            {
                if (!Items.Known(item.Id) || item.Count < 0 || item.Level < 0) return false;
                if (item.Count == 0) continue;
                gains[added++] = item;
                over += (long)item.Count * Items.Get(item.Id).Weight;
            }
            if (sellAll) over = int.MaxValue;
            foreach (var id in SaleOrder)
            {
                if (over <= 0) break;
                int keep = Reserve(w,bag,id);
                long stock = bag[id];
                for (int i = 0; i < added; i++) if (gains[i].Id == id) stock += gains[i].Count;
                long quantity = Math.Min(Math.Max(stock - keep,0),over);
                if (quantity > int.MaxValue) return false;
                int sell = (int)quantity;
                over -= sell;
                if(sell!=0)sales[saleCount++]=new ItemStack(id,sell);
                proceeds += Market.Quote(w.Trade,id,sell);
                for (int i = 0; i < added && sell > 0; i++)
                {
                    if (gains[i].Id != id) continue;
                    int take = Math.Min(sell,gains[i].Count);
                    gains[i] = gains[i].WithCount(gains[i].Count - take);
                    sell -= take;
                }
                if (sell > 0) costs[spent++] = new ItemStack(id,sell);
            }
            if ((!sellAll && over > 0) || proceeds > int.MaxValue || w.Money + proceeds > int.MaxValue) return false;
            int kept = 0;
            for (int i = 0; i < added; i++) if (!gains[i].Empty) gains[kept++] = gains[i];
            bool ok = act ? bag.TryExchange(costs[..spent],gains[..kept]) : bag.CanExchange(costs[..spent],gains[..kept]);
            if (!ok) return false;
            income = (int)proceeds;
            if (act)
            {
                w.Money += income;
                for(int i=0;i<saleCount;i++)Market.Record(w.Trade,sales[i].Id,sales[i].Count);
            }
            return true;
        }

        public static int PackSale(WorldState w, IInventory bag)
        {
            Settle(w,bag,default,true,false,out int value);
            return value;
        }

        internal static string SellSurplus(WorldState w, IInventory bag, bool act, out bool ok)
        {
            ok = Settle(w,bag,default,true,act,out int value) && value > 0;
            if (!ok) return Loc.Get("Pack.NoSurplus");
            return (act ? Loc.Get("Pack.Sold") : Loc.Get("Pack.Sell")) + value + Loc.Get("Units.Rubles");
        }

        public static bool Receive(WorldState w, IInventory bag, ReadOnlySpan<ItemStack> items, bool act, out int sold) =>
            Settle(w,bag,items,false,act,out sold);

        internal static string Overflow(int rubles) => rubles > 0 ? Loc.Get("Pack.Overflow") + rubles + Loc.Get("Units.Rubles") : "";

        public static void NormalizePack(WorldState w, Inventory bag)
        {
            bag.Tier = Math.Clamp(bag.Tier,0,MaxPack);
            if (bag.Level(ItemId.Sickle) > WorldQuery.MaxSickle) bag.SetToolLevel(ItemId.Sickle,WorldQuery.MaxSickle);
            if (bag.Load <= PackCapacity(bag)) return;
            if (!Receive(w,bag,default,true,out int paid)) throw new System.IO.InvalidDataException("Cargo exceeds pack capacity");
            if (paid > 0) Farm.Announce(w,Loc.Get("Pack.SoldOverflow") + paid + Loc.Get("Units.Rubles"));
        }

        public static string AddCatch(WorldState w, IInventory bag, bool big)
        {
            var id = big ? ItemId.Whale : ItemId.Spark;
            string name = Loc.Item(id);
            if (bag.Load < PackCapacity(bag) && bag.TryAdd(id)) return name + Loc.Get("Fishing.Stored");
            int value = Market.Price(w.Trade,id);
            if(w.Money>int.MaxValue-value)return Loc.Get("Trade.CashLimit");
            Market.Record(w.Trade,id,1);
            w.Money += value;
            return name + Loc.Get("Fishing.AutoSold") + value + Loc.Get("Units.Rubles");
        }
    }
}
