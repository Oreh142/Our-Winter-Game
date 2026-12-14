using System;

namespace Vysota
{
    [Serializable]
    public struct WorkshopRecipe
    {
        public int Id;
        public int Station;
        public string Label;
        public int RankPrice;
        public RecipeProduct Product;
        public int Quantity;
        public int Experience;
        public Ingredient[] Ingredients;
        public ItemId Output;
    }
}
