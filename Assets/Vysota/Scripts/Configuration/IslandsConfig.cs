using System;
using System.IO;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct IslandDefinition
    {
        public int Id;
        public string Name;
        public string Perk;
        public float X;
        public float Z;
        public float Radius;
        public Vector3 CropRates;
        public int Cost;
        public int Wood;
        public int Iron;
    }

    [CreateAssetMenu(menuName = "Vysota/Rules/Islands")]
    public sealed class IslandsConfig : ScriptableObject
    {
        public IslandDefinition[] Entries;
        [Min(0.0001f)] public float FlightLimit = 134f;
    }

    public sealed class IslandsRules
    {
        public float FlightLimit { get; }

        readonly IslandDefinition[] entries;
        public int Count => entries.Length;
        public IslandDefinition Entry(int id) => entries[id];

        internal IslandsRules(IslandsConfig source, BinaryWriter canonical)
        {
            if (source.Entries == null || source.Entries.Length != 7) throw new InvalidDataException("Islands.Entries");
            entries = (IslandDefinition[])source.Entries.Clone();
            canonical.Write(entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                var row = entries[i];
                if (row.Id != i || string.IsNullOrEmpty(row.Name) || row.Radius <= 0 || row.Cost < 0 || row.Wood < 0 || row.Iron < 0 || ((row.Wood + row.Iron) & 1) != 0 || (i > 0 && row.Wood + row.Iron < 4) || i > 30) throw new InvalidDataException($"Islands[{i}]");
                canonical.Write(row.Id);


                GameRules.WriteFinite(row.X,canonical);
                GameRules.WriteFinite(row.Z,canonical);
                GameRules.WriteFinite(row.Radius,canonical);
                for (int crop = 0; crop < 3; crop++)
                    GameRules.Positive(row.CropRates[crop], "Island crop multiplier",canonical);
                canonical.Write(row.Cost);
                canonical.Write(row.Wood);
                canonical.Write(row.Iron);
            }

            FlightLimit = GameRules.Positive(source.FlightLimit, nameof(IslandsConfig.FlightLimit), canonical);
        }
    }
}
