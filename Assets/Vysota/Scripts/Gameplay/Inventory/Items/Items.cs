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
            Add(new(ItemId.Flour, 28, 16, 1));
            Add(new(ItemId.Syrup, 30, 16, 1));
            Add(new(ItemId.Feed, 29, 16, 1));
            Add(new(ItemId.Lure, 31, 16, 1));
            Add(new(ItemId.Straw, 32, 16, 1));
            // Brood goods have stable market indices, but live in the nursery.
            Add(new(ItemId.Roe, 33));
            Add(new(ItemId.Fry, 34));
            Add(new(ItemId.School, 35));
            Add(new(ItemId.Hoe, 53, 1, tool:true));
            Add(new(ItemId.MillKit, 41, 16));
            Add(new(ItemId.IncubatorKit, 42, 16));
            Add(new(ItemId.CageKit, 43, 16));
            Add(new(ItemId.BarnKit, 44, 16));
            Add(new(ItemId.ShedKit, 45, 16));
            Add(new(ItemId.FenceKit, 47, 16));
            Add(new(ItemId.WoodBench, 54, 16));
            Add(new(ItemId.MetalBench, 55, 16));
            Add(new(ItemId.WorkBench, 56, 16));
            Add(new(ItemId.SparkPen, 57, 16));
            Add(new(ItemId.WhalePen, 58, 16));
        }
    }
}
