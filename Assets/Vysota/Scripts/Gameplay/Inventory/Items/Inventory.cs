using System;
using System.IO;

namespace Vysota
{
    // Slots are the sole authority. Farm rules decide what to sell when cargo exceeds the tier budget.
    [Serializable]
    public sealed class Inventory : IInventory
    {
        // Indices 0..8 are also the bottom row in the backpack. Selection belongs to the cell.
        public const int Columns = 9, Hotbar = Columns, Size = Columns * 4;
        int activeSlot, tier;
        public ulong ChangedSlots { get; private set; }
        public bool SelectionChanged { get; private set; }
        public bool TierChanged { get; private set; }
        public void ClearChanges() { ChangedSlots = 0; SelectionChanged = TierChanged = false; }
        void Set(int index, ItemStack value)
        {
            if (cells[index] == value) return;
            cells[index] = value;
            ChangedSlots |= 1UL << index;
        }
        public int ActiveSlot
        {
            get => activeSlot;
            private set { if (activeSlot != value) { activeSlot = value; SelectionChanged = true; } }
        }
        public ItemStack Held => cells[ActiveSlot];
        public bool TrySelect(int slot)
        {
            if ((uint)slot >= Hotbar) return false;
            ActiveSlot = slot;
            return true;
        }

        public bool TryUseHeld(ItemId id, bool apply)
        {
            if (Held.Empty || Held.Id != id || Items.Get(id).IsTool) return false;
            if (apply) Set(ActiveSlot, Held.WithCount(Held.Count - 1));
            return true;
        }

        // A numbered shortcut swaps whole cells even if the two stacks have the same item.
        public bool TrySwap(int from, int to, ItemStack source, ItemStack destination, bool apply)
        {
            if ((uint)from >= Size || (uint)to >= Size || from == to ||
                cells[from] != source || cells[to] != destination) return false;
            if (apply) { Set(from, destination); Set(to, source); }
            return true;
        }
        readonly ItemStack[] cells = new ItemStack[Size];
        public int Tier
        {
            get => tier;
            set { if (tier != value) { tier = value; TierChanged = true; } }
        }
        public ItemStack this[int slot] => cells[slot];
        public int this[ItemId id]
        {
            get
            {
                int count = 0;
                foreach (var stack in cells) if (stack.Id == id) count += stack.Count;
                return count;
            }
        }
        public int Load
        {
            get
            {
                int load = 0;
                foreach (var stack in cells) if (!stack.Empty) load += Items.Get(stack.Id).Weight * stack.Count;
                return load;
            }
        }
        public int Find(ItemId id)
        {
            for (int i = 0; i < Size; i++) if (cells[i].Id == id) return i;
            return -1;
        }
        public int Level(ItemId id)
        {
            int index = Find(id);
            return index < 0 ? 0 : cells[index].Level;
        }
        public bool SetToolLevel(ItemId id, int level)
        {
            int index = Find(id);
            if (index < 0 || !Items.Known(id) || !Items.Get(id).IsTool || level < 0) return false;
            Set(index, new ItemStack(id, 1, level));
            return true;
        }

        public static Inventory Restore(int tier, ReadOnlySpan<ItemStack> slots, int activeSlot = 0)
        {
            if (slots.Length != Size || tier < 0 || (uint)activeSlot >= Hotbar) throw new InvalidDataException("Повреждён рюкзак");
            var pack = new Inventory { Tier = tier, ActiveSlot = activeSlot };
            for (int i = 0; i < Size; i++)
            {
                var cell = slots[i];
                if (cell == default) continue;
                if (!Valid(cell) || cell.Count > Items.Get(cell.Id).StackLimit ||
                    (Items.Get(cell.Id).IsTool && pack.Find(cell.Id) >= 0))
                    throw new InvalidDataException("Повреждена ячейка " + i);
                pack.cells[i] = cell;
            }
            pack.ClearChanges();
            return pack;
        }

        static bool Valid(ItemStack stack) => Items.Known(stack.Id) && stack.Count > 0 &&
            (Items.Get(stack.Id).IsTool ? stack.Count == 1 && stack.Level >= 0 : stack.Level == 0);

        public bool TryAdd(ItemId id, int count = 1) =>
            TryExchange(default, stackalloc ItemStack[] { new(id,count) });
        public bool TryRemove(ItemId id, int count = 1) =>
            TryExchange(stackalloc ItemStack[] { new(id,count) }, default);
        public bool CanExchange(ReadOnlySpan<ItemStack> costs, ReadOnlySpan<ItemStack> rewards) =>
            Exchange(costs, rewards, false);
        public bool TryExchange(ReadOnlySpan<ItemStack> costs, ReadOnlySpan<ItemStack> rewards) =>
            Exchange(costs, rewards, true);

        // A failed recipe must leave even split stacks in their original cells.
        bool Exchange(ReadOnlySpan<ItemStack> costs, ReadOnlySpan<ItemStack> rewards, bool commit)
        {
            Span<ItemStack> next = stackalloc ItemStack[Size];
            cells.AsSpan().CopyTo(next);
            foreach (var cost in costs)
            {
                if (!Valid(cost)) return false;
                int left = cost.Count;
                for (int i = Size - 1; i >= 0 && left > 0; i--)
                {
                    if (next[i].Id != cost.Id) continue;
                    int take = Math.Min(left, next[i].Count);
                    next[i] = next[i].WithCount(next[i].Count - take);
                    left -= take;
                }
                if (left != 0) return false;
            }
            foreach (var gain in rewards)
            {
                if (!Valid(gain)) return false;
                var item = Items.Get(gain.Id);
                int left = gain.Count;
                for (int i = 0; i < Size && left > 0; i++)
                {
                    if (next[i].Id != gain.Id) continue;
                    if (item.IsTool) return false;
                    int add = Math.Min(left, item.StackLimit - next[i].Count);
                    next[i] = next[i].WithCount(next[i].Count + add);
                    left -= add;
                }
                while (left > 0)
                {
                    int slot = FreeSlot(next);
                    if (slot < 0) return false;
                    int add = Math.Min(left, item.StackLimit);
                    next[slot] = gain.WithCount(add);
                    left -= add;
                }
            }
            if (commit) for (int i = 0; i < Size; i++) Set(i, next[i]);
            return true;
        }

        // Reunite split stacks only when the grid has no empty cell.
        static int FreeSlot(Span<ItemStack> slots)
        {
            for (int i = 0; i < Size; i++) if (slots[i].Empty) return i;
            for (int i = Size - 1; i > 0; i--)
            {
                int limit = Items.Get(slots[i].Id).StackLimit;
                for (int j = 0; j < i; j++)
                {
                    if (slots[i].Id != slots[j].Id) continue;
                    int take = Math.Min(slots[i].Count, limit - slots[j].Count);
                    slots[j] = slots[j].WithCount(slots[j].Count + take);
                    slots[i] = slots[i].WithCount(slots[i].Count - take);
                    if (slots[i].Empty) return i;
                }
            }
            return -1;
        }

        public MoveResult Move(int from, int to, bool half, ItemStack source, ItemStack destination, bool apply)
        {
            if ((uint)from >= Size || (uint)to >= Size || from == to || source.Empty) return MoveResult.Invalid;
            if (cells[from] != source || cells[to] != destination) return MoveResult.Changed;
            if (half && source.Count < 2) return MoveResult.Single;
            if (!destination.Empty && destination.Id != source.Id)
            {
                if (half) return MoveResult.Occupied;
                if (apply) { Set(from, destination); Set(to, source); }
                return MoveResult.Swap;
            }
            int take = Math.Min(half ? (source.Count + 1) / 2 : source.Count,
                Items.Get(source.Id).StackLimit - destination.Count);
            if (take <= 0) return MoveResult.Full;
            if (apply)
            {
                Set(from, source.WithCount(source.Count - take));
                Set(to, source.WithCount(destination.Count + take));
            }
            return !destination.Empty ? MoveResult.Merge : half ? MoveResult.Split : MoveResult.Transfer;
        }
    }
}
