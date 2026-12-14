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
}
