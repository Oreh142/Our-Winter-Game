using System.Collections.Generic;

namespace Vysota
{
    public static class Items
    {
        static readonly Dictionary<ItemId,ItemDefinition> definitions = new();
        public static IEnumerable<ItemDefinition> All => definitions.Values;
        public static ItemDefinition Get(ItemId id) => definitions[id];
        public static bool Known(ItemId id) => definitions.ContainsKey(id);

        static Items()
        {
            void Add(ItemDefinition item) => definitions.Add(item.Id, item);
            Add(new(ItemId.Rye, 0, 16, 1));
            Add(new(ItemId.Beet, 1, 16, 1));
            Add(new(ItemId.Moon, 2, 16, 1));
            Add(new(ItemId.Wood, 9, 16, 1));
            Add(new(ItemId.Iron, 10, 16, 1));
            Add(new(ItemId.Spark, 11, 16, 1));
            Add(new(ItemId.Whale, 12, 16, 1));
            Add(new(ItemId.Fertilizer, 7));
            Add(new(ItemId.RyeSeed, 17));
            Add(new(ItemId.BeetSeed, 18));
            Add(new(ItemId.MoonSeed, 19));
            Add(new(ItemId.Boards, 21));
            Add(new(ItemId.Frame, 22));
            Add(new(ItemId.Plate, 23));
            Add(new(ItemId.Drive, 24));
            Add(new(ItemId.Sapling, 26));
            Add(new(ItemId.Sickle, 6, 1, tool:true));
            Add(new(ItemId.Axe, 25, 1, tool:true));
            Add(new(ItemId.WateringCan, 27, 1, tool:true));
            Add(new(ItemId.Sprinkler, 3));
            Add(new(ItemId.Beacon, 4));
        }
    }
}
