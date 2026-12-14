using System;
using Unity.Localization;

namespace Vysota
{
    [Serializable]
    public struct WorkshopRecipe
    {
        public int Id;
        public int Station;
        public LocalizedString DisplayName;
        public readonly string Label => DisplayName.GetLocalizedString();
        public int RankPrice;
        public RecipeProduct Product;
        public int Quantity;
        public int Experience;
        public Ingredient[] Ingredients;
        public ItemId Output;
    }
}
