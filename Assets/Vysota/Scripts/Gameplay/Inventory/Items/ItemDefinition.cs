using System;

namespace Vysota
{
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
}
