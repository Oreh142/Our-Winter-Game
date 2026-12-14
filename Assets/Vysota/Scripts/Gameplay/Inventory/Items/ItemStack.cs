using System;

namespace Vysota
{
    [Serializable]
    public readonly struct ItemStack : IEquatable<ItemStack>
    {
        public readonly ItemId Id;
        public readonly int Count, Level;
        public ItemStack(ItemId id, int count = 1, int level = 0) { Id = id; Count = count; Level = level; }
        public bool Empty => Id == ItemId.None;
        public ItemStack WithCount(int count) => count == 0 ? default : new ItemStack(Id, count, Level);
        public bool Equals(ItemStack other) => Id == other.Id && Count == other.Count && Level == other.Level;
        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Id, Count, Level);
        public static bool operator ==(ItemStack a, ItemStack b) => a.Equals(b);
        public static bool operator !=(ItemStack a, ItemStack b) => !a.Equals(b);
    }
}
