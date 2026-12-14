using System;
using System.Collections.Generic;

namespace Vysota
{
    // Save and network IDs. The first 15 match the old low-nibble slot format.
    public enum ItemId : ushort
    {
        None = 0, Rye = 1, Beet = 2, Moon = 3, Wood = 4, Iron = 5, Spark = 6, Whale = 7,
        Fertilizer = 8, RyeSeed = 9, BeetSeed = 10, MoonSeed = 11, Boards = 12, Frame = 13,
        Plate = 14, Drive = 15, Sapling = 16, Sickle = 17, Axe = 18, Sprinkler = 19, Beacon = 20, WateringCan = 21
    }

    public readonly struct ItemDefinition
    {
        public readonly ItemId Id;
        public readonly string Name;
        public readonly int Icon, StackLimit, Weight;
        public readonly bool IsTool;

        public ItemDefinition(ItemId id, string name, int icon, int limit = 999999, int weight = 0, bool tool = false)
        {
            if (id == ItemId.None || limit < 1 || weight < 0 || (tool && limit != 1))
                throw new ArgumentException(nameof(id));
            Id = id;
            Name = name;
            Icon = icon;
            StackLimit = limit;
            Weight = weight;
            IsTool = tool;
        }
    }

    public static class Items
    {
        static readonly Dictionary<ItemId,ItemDefinition> definitions = new();
        public static IEnumerable<ItemDefinition> All => definitions.Values;
        public static ItemDefinition Get(ItemId id) => definitions[id];
        public static bool Known(ItemId id) => definitions.ContainsKey(id);

        static Items()
        {
            void Add(ItemDefinition item) => definitions.Add(item.Id, item);
            Add(new(ItemId.Rye, "Рожь", 0, 16, 1));
            Add(new(ItemId.Beet, "Свёкла", 1, 16, 1));
            Add(new(ItemId.Moon, "Лунник", 2, 16, 1));
            Add(new(ItemId.Wood, "Дерево", 9, 16, 1));
            Add(new(ItemId.Iron, "Железо", 10, 16, 1));
            Add(new(ItemId.Spark, "Искра", 11, 16, 1));
            Add(new(ItemId.Whale, "Китолёт", 12, 16, 1));
            Add(new(ItemId.Fertilizer, "Подкормка", 7));
            Add(new(ItemId.RyeSeed, "Семена ржи", 17));
            Add(new(ItemId.BeetSeed, "Семена свёклы", 18));
            Add(new(ItemId.MoonSeed, "Семена лунника", 19));
            Add(new(ItemId.Boards, "Доски", 21));
            Add(new(ItemId.Frame, "Рама", 22));
            Add(new(ItemId.Plate, "Пластины", 23));
            Add(new(ItemId.Drive, "Привод", 24));
            Add(new(ItemId.Sapling, "Саженец", 26));
            Add(new(ItemId.Sickle, "Серп", 6, 1, tool:true));
            Add(new(ItemId.Axe, "Топор", 25, 1, tool:true));
            Add(new(ItemId.WateringCan, "Лейка", 27, 1, tool:true));
            Add(new(ItemId.Sprinkler, "Поливалка", 3));
            Add(new(ItemId.Beacon, "Маяк", 4));
        }
    }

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
