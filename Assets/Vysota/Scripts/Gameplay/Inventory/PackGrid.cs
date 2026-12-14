using System;

namespace Vysota
{
    [Serializable]
    public sealed class StoredPack
    {
        public string Profile;
        public Inventory Pack;
    }

    public static class PackInventory
    {
        public static ItemId Crop(int index) => index switch {
            0 => ItemId.Rye, 1 => ItemId.Beet, 2 => ItemId.Moon, _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
        public static ItemId Seed(int index) => index switch {
            0 => ItemId.RyeSeed, 1 => ItemId.BeetSeed, 2 => ItemId.MoonSeed, _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public static Inventory Starter()
        {
            var rules = GameRules.Current.World;
            var bag = new Inventory();
            void Give(ItemId id, int amount)
            {
                if (amount > 0 && !bag.TryAdd(id,amount)) throw new InvalidOperationException("Стартовый рюкзак переполнен");
            }
            Give(ItemId.Sickle,1);
            Give(ItemId.Axe,1);
            Give(ItemId.WateringCan,1);
            Give(ItemId.RyeSeed,rules.StartRye);
            Give(ItemId.BeetSeed,rules.StartBeet);
            Give(ItemId.MoonSeed,rules.StartMoon);
            Give(ItemId.Sapling,rules.StartSaplings);
            Give(ItemId.Wood,rules.StartWood);
            Give(ItemId.Iron,rules.StartIron);
            return bag;
        }

        public static Tool ToolFor(ItemId id) => id switch {
            ItemId.RyeSeed => Tool.Rye, ItemId.BeetSeed => Tool.Beet, ItemId.MoonSeed => Tool.Moon,
            ItemId.Sprinkler => Tool.Sprinkler, ItemId.Beacon => Tool.Beacon,
            ItemId.Axe => Tool.Axe, ItemId.Sickle => Tool.Sickle, ItemId.WateringCan => Tool.WateringCan,
            ItemId.Sapling => Tool.Sapling, ItemId.Fertilizer => Tool.Fertilizer, _ => Tool.Empty
        };
        public static bool Placeable(Tool tool) => tool <= Tool.Beacon;
        public static string Need(IInventoryView bag, ItemId item)
        {
            int index=bag.Find(item);
            var name=Items.Get(item).Name;
            if(index<0)return "В рюкзаке нет предмета   ·   "+name;
            return index<Inventory.Hotbar ? "Выберите на панели   ·   "+name :
                "Перенесите на панель из рюкзака   ·   "+name;
        }

        public static FarmCommand Select(int slot) => new() { Action=Verb.SelectSlot, Target=slot };

        public static FarmCommand Equip(IInventoryView bag, int from, int slot)
        {
            var cmd=StackMove(bag,from,slot);
            cmd.Action=Verb.EquipSlot;
            return cmd;
        }

        // A click in storage puts the stack in a free shortcut, or swaps with the current one.
        public static FarmCommand QuickSelect(IInventoryView bag, int index)
        {
            if ((uint)index < Inventory.Hotbar) return Select(index);
            int empty=bag.Find(ItemId.None);
            return Equip(bag,index,(uint)empty < Inventory.Hotbar ? empty : bag.ActiveSlot);
        }

        internal static string SelectSlot(IInventory bag, FarmCommand cmd, bool act, out bool ok)
        {
            ok=false;
            int slot=cmd.Target;
            if(cmd.Action==Verb.EquipSlot)
            {
                if((uint)cmd.Target>=Inventory.Hotbar*256)return "Выберите ячейку панели";
                slot=cmd.Target>>8;
                if(!bag.TrySwap(cmd.Target&255,slot,cmd.Source,cmd.Destination,act))
                    return "Ячейка изменилась. Повторите перенос";
            }
            if((uint)slot>=Inventory.Hotbar)return "Выберите ячейку панели";
            ok=true;
            if(act)bag.TrySelect(slot);
            return "";
        }

        public static FarmCommand StackMove(IInventoryView bag, int from, int to, bool half=false)
        {
            var cmd = new FarmCommand { Action=Verb.PackMove, Target=-1 };
            if ((uint)from >= Inventory.Size || (uint)to >= Inventory.Size) return cmd;
            cmd.Target = from | (to << 8) | (half ? 1 << 16 : 0);
            cmd.Source = bag[from];
            cmd.Destination = bag[to];
            return cmd;
        }

        internal static string MoveStack(IInventory bag, FarmCommand cmd, bool act, out bool ok)
        {
            var result = (uint)cmd.Target >= 1 << 17 ? MoveResult.Invalid :
                bag.Move(cmd.Target & 255, (cmd.Target >> 8) & 255, (cmd.Target & (1 << 16)) != 0,
                    cmd.Source, cmd.Destination, act);
            ok = result is MoveResult.Swap or MoveResult.Merge or MoveResult.Split or MoveResult.Transfer;
            if (act && ok) return "";
            return result switch {
                MoveResult.Changed => "Ячейка изменилась. Повторите перенос",
                MoveResult.Single => "Один предмет не разделить",
                MoveResult.Occupied => "Для половины нужна свободная ячейка",
                MoveResult.Full => "Стопка полна",
                MoveResult.Swap => "Поменять местами",
                MoveResult.Merge => "Объединить",
                MoveResult.Split => "Разделить",
                MoveResult.Transfer => "Переместить",
                _ => "Выберите другую ячейку"
            };
        }
    }
}
