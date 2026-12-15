using System;

namespace Vysota
{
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
                if (amount > 0 && !bag.TryAdd(id,amount)) throw new InvalidOperationException("Starting pack overflow");
            }
            Give(ItemId.Sickle,1);
            Give(ItemId.Axe,1);
            Give(ItemId.WateringCan,1);
            Give(ItemId.Hoe,1);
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
            ItemId.Hoe => Tool.Hoe, >=ItemId.MillKit and <=ItemId.WhalePen => Tool.Structure,
            ItemId.Sapling => Tool.Sapling, ItemId.Fertilizer => Tool.Fertilizer, _ => Tool.Empty
        };
        public static bool Placeable(Tool tool) => tool <= Tool.Beacon || tool==Tool.Hoe;
        public static string Need(IInventoryView bag, ItemId item)
        {
            int index=bag.Find(item);
            var name=Loc.Item(item);
            if(index<0)return Loc.Get("Pack.Missing")+name;
            return index<Inventory.Hotbar ? Loc.Get("Pack.SelectHotbar")+name :
                Loc.Get("Pack.MoveToHotbar")+name;
        }

        public static SelectSlotRequest Select(int slot) => Requests.SelectSlot(slot);

        static ItemStack Expected(IInventoryView bag, int index) =>
            (uint)index < Inventory.Size ? bag[index] : default;

        public static EquipSlotRequest Equip(IInventoryView bag, int from, int slot) =>
            Requests.EquipSlot(from, slot, Expected(bag,from), Expected(bag,slot));

        public static IServerCall QuickSelect(IInventoryView bag, int index)
        {
            if ((uint)index < Inventory.Hotbar) return Select(index);
            int empty = bag.Find(ItemId.None);
            return Equip(bag,index,(uint)empty < Inventory.Hotbar ? empty : bag.ActiveSlot);
        }

        public static PackMoveRequest StackMove(IInventoryView bag, int from, int to, bool half=false) =>
            Requests.PackMove(from,to,half,Expected(bag,from),Expected(bag,to));

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult SelectSlot(RpcContext ctx, int slot)
        {
            if ((uint)slot >= Inventory.Hotbar) return RpcResult.Reject(Loc.Get("Pack.ChooseSlot"));
            if (!ctx.IsPreview) ctx.Player.Pack.TrySelect(slot);
            return RpcResult.Success();
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult EquipSlot(RpcContext ctx, int from, int slot, ItemStack source, ItemStack destination)
        {
            if ((uint)slot >= Inventory.Hotbar) return RpcResult.Reject(Loc.Get("Pack.ChooseSlot"));
            if (!ctx.Player.Pack.TrySwap(from,slot,source,destination,!ctx.IsPreview))
                return RpcResult.Reject(Loc.Get("Pack.SlotChanged"));
            return SelectSlot(ctx,slot);
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult PackMove(RpcContext ctx, int from, int to, bool half, ItemStack source, ItemStack destination)
        {
            var result = ctx.Player.Pack.Move(from,to,half,source,destination,!ctx.IsPreview);
            bool ok = result is MoveResult.Swap or MoveResult.Merge or MoveResult.Split or MoveResult.Transfer;
            if (!ctx.IsPreview && ok) return RpcResult.Success();
            return new RpcResult(ok, result switch
            {
                MoveResult.Changed => Loc.Get("Pack.SlotChanged"),
                MoveResult.Single => Loc.Get("Pack.CannotSplitOne"),
                MoveResult.Occupied => Loc.Get("Pack.EmptySlotNeeded"),
                MoveResult.Full => Loc.Get("Pack.StackFull"),
                MoveResult.Swap => Loc.Get("Pack.Swap"),
                MoveResult.Merge => Loc.Get("Pack.Merge"),
                MoveResult.Split => Loc.Get("Pack.Split"),
                MoveResult.Transfer => Loc.Get("Pack.Move"),
                _ => Loc.Get("Pack.ChooseAnother")
            });
        }
    }
}
