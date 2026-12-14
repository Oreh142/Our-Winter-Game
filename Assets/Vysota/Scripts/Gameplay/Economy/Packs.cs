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
            if (bag.Tier >= MaxPack) return "Рюкзак улучшен до предела";
            var part = Expansion(bag);
            return $"Дерево {part.wood}  ·  Железо {part.iron}  ·  {part.price} руб.";
        }

        internal static string ExpandPack(WorldState w, Inventory bag, bool act, out bool ok)
        {
            ok = false;
            if (bag.Tier >= MaxPack) return PackCost(bag);
            var part = Expansion(bag);
            if (bag[ItemId.Wood] < part.wood || bag[ItemId.Iron] < part.iron || w.Money < part.price)
                return "Для расширения нужно  ·  " + PackCost(bag);
            ok = true;
            if (!act) return "Расширить рюкзак до " + part.capacity + " мест";
            bag.TryRemove(ItemId.Wood,part.wood);
            bag.TryRemove(ItemId.Iron,part.iron);
            w.Money -= part.price;
            bag.Tier++;
            return "Рюкзак расширен до " + PackCapacity(bag) + " мест";
        }

        // Sell only the owner's surplus. Include incoming goods before choosing what to
        // sell so a full bag can accept a contract crop without allocating a temporary slot.
        static readonly ItemId[] SaleOrder = {
            ItemId.Wood, ItemId.Rye, ItemId.Beet, ItemId.Iron, ItemId.Moon, ItemId.Spark, ItemId.Whale
        };

        static (int keep,int price) Quote(WorldState w, IInventoryView bag, ItemId id)
        {
            var e = GameRules.Current.Economy;
            return id switch {
                ItemId.Wood => (bag.Tier == 1 ? e.SecondPackWood : 4,e.WoodPrice),
                ItemId.Iron => (bag.Tier == 1 ? e.SecondPackIron : 3,e.IronPrice),
                ItemId.Rye => (FarmCommands.Required(w,Tool.Rye),e.RyePrice),
                ItemId.Beet => (FarmCommands.Required(w,Tool.Beet),e.BeetPrice),
                ItemId.Moon => (FarmCommands.Required(w,Tool.Moon),e.MoonPrice),
                ItemId.Spark => (0,e.SparkPrice),
                ItemId.Whale => (0,e.WhalePrice),
                _ => throw new ArgumentOutOfRangeException(nameof(id))
            };
        }

        static bool Settle(WorldState w, IInventory bag, ReadOnlySpan<ItemStack> incoming,
            bool sellAll, bool act, out int income)
        {
            income = 0;
            Span<ItemStack> costs = stackalloc ItemStack[SaleOrder.Length];
            Span<ItemStack> gains = incoming.Length <= Inventory.Size
                ? stackalloc ItemStack[incoming.Length] : new ItemStack[incoming.Length];
            long over = bag.Load - PackCapacity(bag), proceeds = 0;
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
                var (keep,price) = Quote(w,bag,id);
                long stock = bag[id];
                for (int i = 0; i < added; i++) if (gains[i].Id == id) stock += gains[i].Count;
                long quantity = Math.Min(Math.Max(stock - keep,0),over);
                if (quantity > int.MaxValue) return false;
                int sell = (int)quantity;
                over -= sell;
                proceeds += (long)sell * price;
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
            if (act) w.Money += income;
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
            if (!ok) return "Лишнего нет. Запасы на заказ и стройку отложены";
            return (act ? "Излишки проданы  ·  +" : "Продать излишки за ") + value + " руб.";
        }

        public static bool Receive(WorldState w, IInventory bag, ReadOnlySpan<ItemStack> items, bool act, out int sold) =>
            Settle(w,bag,items,false,act,out sold);

        internal static string Overflow(int rubles) => rubles > 0 ? "  ·  Излишки проданы за " + rubles + " руб." : "";

        public static void NormalizePack(WorldState w, Inventory bag)
        {
            bag.Tier = Math.Clamp(bag.Tier,0,MaxPack);
            if (bag.Level(ItemId.Sickle) > WorldQuery.MaxSickle) bag.SetToolLevel(ItemId.Sickle,WorldQuery.MaxSickle);
            if (bag.Load <= PackCapacity(bag)) return;
            if (!Receive(w,bag,default,true,out int paid)) throw new System.IO.InvalidDataException("Груз не помещается в рюкзак");
            if (paid > 0) Farm.Announce(w,"Излишки из рюкзака проданы за " + paid + " руб.");
        }

        public static string AddCatch(WorldState w, IInventory bag, bool big)
        {
            var id = big ? ItemId.Whale : ItemId.Spark;
            string name = Items.Get(id).Name;
            if (bag.Load < PackCapacity(bag) && bag.TryAdd(id)) return name + "  ·  Улов в рюкзаке";
            int value = Quote(w,bag,id).price;
            w.Money += value;
            return name + "  ·  Рюкзак полон, улов продан за " + value + " руб.";
        }
    }
}
