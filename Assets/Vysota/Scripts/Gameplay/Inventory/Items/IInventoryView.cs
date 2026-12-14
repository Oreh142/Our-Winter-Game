using System;

namespace Vysota
{
    public interface IInventoryView
    {
        int Tier { get; }
        int ActiveSlot { get; }
        ItemStack Held { get; }
        int Load { get; }
        ItemStack this[int slot] { get; }
        int this[ItemId id] { get; }
        int Find(ItemId id);
        int Level(ItemId id);
        bool CanExchange(ReadOnlySpan<ItemStack> costs, ReadOnlySpan<ItemStack> rewards);
    }
}
