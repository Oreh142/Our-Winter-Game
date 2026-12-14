using System;

namespace Vysota
{
    public interface IInventory : IInventoryView
    {
        bool TrySelect(int slot);
        bool TryUseHeld(ItemId id, bool apply);
        bool TrySwap(int from, int to, ItemStack source, ItemStack destination, bool apply);
        bool TryAdd(ItemId id, int count = 1);
        bool TryRemove(ItemId id, int count = 1);
        bool TryExchange(ReadOnlySpan<ItemStack> costs, ReadOnlySpan<ItemStack> rewards);
        MoveResult Move(int from, int to, bool half, ItemStack source, ItemStack destination, bool apply);
    }
}
