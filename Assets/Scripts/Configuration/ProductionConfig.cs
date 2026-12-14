using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct WorkshopRecipe
    {
        public int Id;
        public int Station;
        public string Label;
        public int Wood;
        public int Iron;
        public int Boards;
        public int Frames;
        public int Plates;
        public int Drives;
        public int Moon;
        public int RankPrice;
        public int Product;
        public int Quantity;
        public int Experience;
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
        public int Count => entries.Length;
        public WorkshopRecipe Entry(int id) => entries[id];

        internal ProductionRules(ProductionConfig source, BinaryWriter canonical)
        {
            TableWood = GameRules.Positive(source.TableWood, nameof(ProductionConfig.TableWood), canonical);
            TableIron = GameRules.Positive(source.TableIron, nameof(ProductionConfig.TableIron), canonical);
            WorkPulse = GameRules.Positive(source.WorkPulse, nameof(ProductionConfig.WorkPulse), canonical);
            if (source.Entries == null || source.Entries.Length == 0) throw new InvalidDataException("Production.Entries");
            entries = (WorkshopRecipe[])source.Entries.Clone();
            canonical.Write(entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                var row = entries[i];
                if (row.Id != i || i > byte.MaxValue || (i > 0 && (row.Station < 1 || row.Station > 3 || row.Quantity < 1 || row.Product < 1 || row.Product > 7)) || row.Wood < 0 || row.Iron < 0 || row.Boards < 0 || row.Frames < 0 || row.Plates < 0 || row.Drives < 0 || row.Moon < 0 || row.RankPrice < 0 || row.Experience < 0) throw new InvalidDataException($"Production[{i}]");
                canonical.Write(row.Id);
                canonical.Write(row.Station);

                canonical.Write(row.Wood);
                canonical.Write(row.Iron);
                canonical.Write(row.Boards);
                canonical.Write(row.Frames);
                canonical.Write(row.Plates);
                canonical.Write(row.Drives);
                canonical.Write(row.Moon);
                canonical.Write(row.RankPrice);
                canonical.Write(row.Product);
                canonical.Write(row.Quantity);
                canonical.Write(row.Experience);
            }

            MachineLimit = GameRules.Positive(source.MachineLimit, nameof(ProductionConfig.MachineLimit), canonical);
        }
    }
}
