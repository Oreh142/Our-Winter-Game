using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct Ingredient
    {
        public ItemId Item;
        public int Count;
    }

    // Codes 1..6 belonged to fixed products before recipes used ItemId.
    public enum RecipeProduct { Item = 0, NetworkUpgrade = 7 }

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

    [CreateAssetMenu(menuName = "Vysota/Rules/Production")]
    public sealed class ProductionConfig : ScriptableObject
    {
        [Min(0.0001f)] public int TableWood = 2;
        [Min(0.0001f)] public int TableIron = 1;
        [Min(0.0001f)] public float WorkPulse = .82f;
        public WorkshopRecipe[] Entries;
        [Min(0.0001f)] public int MachineLimit = 3;
    }

    public sealed class ProductionRules
    {
        public int TableWood { get; }
        public int TableIron { get; }
        public float WorkPulse { get; }
        public int MachineLimit { get; }

        readonly WorkshopRecipe[] entries;
        readonly ItemStack[][] costs;
        public ReadOnlySpan<ItemStack> Cost(int id) => costs[id];

        public int Count => entries.Length;
        public WorkshopRecipe Entry(int id) => entries[id];

        internal ProductionRules(ProductionConfig source, BinaryWriter canonical)
        {
            TableWood = GameRules.Positive(source.TableWood, nameof(ProductionConfig.TableWood), canonical);
            TableIron = GameRules.Positive(source.TableIron, nameof(ProductionConfig.TableIron), canonical);
            WorkPulse = GameRules.Positive(source.WorkPulse, nameof(ProductionConfig.WorkPulse), canonical);
            if (source.Entries == null || source.Entries.Length == 0) throw new InvalidDataException("Production.Entries");
            entries = (WorkshopRecipe[])source.Entries.Clone();
            costs = new ItemStack[entries.Length][];
            canonical.Write(entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                var row = entries[i];
                if (row.Id != i || i > byte.MaxValue || row.RankPrice < 0 || row.Experience < 0 ||
                    (i > 0 && (row.Station is < 1 or > 3 || row.Quantity < 1)))
                    throw new InvalidDataException($"Production[{i}]");
                bool upgrade = row.Product == RecipeProduct.NetworkUpgrade;
                if (i > 0 && (upgrade ? row.Output != ItemId.None || row.Quantity != 1 :
                    row.Product != RecipeProduct.Item || !Items.Known(row.Output) ||
                    (Items.Get(row.Output).IsTool && row.Quantity != 1)))
                    throw new InvalidDataException($"Production[{i}].Output");

                var inputs = new ItemStack[row.Ingredients?.Length ?? 0];
                var seen = new System.Collections.Generic.HashSet<ItemId>();
                for (int j = 0; j < inputs.Length; j++)
                {
                    var input = row.Ingredients[j];
                    if (input.Count <= 0 || !Items.Known(input.Item) || !seen.Add(input.Item) ||
                        (Items.Get(input.Item).IsTool && input.Count != 1))
                        throw new InvalidDataException($"Production[{i}].Ingredients[{j}]");
                    inputs[j] = new ItemStack(input.Item,input.Count);
                }
                costs[i] = inputs;
                row.Ingredients = null; // Only the frozen Cost span is exposed at runtime.
                entries[i] = row;
                canonical.Write((ushort)row.Output);
                canonical.Write(inputs.Length);
                foreach (var input in inputs)
                {
                    canonical.Write((ushort)input.Id);
                    canonical.Write(input.Count);
                }
                canonical.Write(row.Id);
                canonical.Write(row.Station);

                canonical.Write(row.RankPrice);
                canonical.Write((int)row.Product);
                canonical.Write(row.Quantity);
                canonical.Write(row.Experience);
            }

            MachineLimit = GameRules.Positive(source.MachineLimit, nameof(ProductionConfig.MachineLimit), canonical);
        }
    }
}
