using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct VehicleFitting
    {
        public int Id;
        public string Name;
        public int Price;
        public int Color;
    }

    [CreateAssetMenu(menuName = "Vysota/Rules/Vehicle fittings")]
    public sealed class FittingsConfig : ScriptableObject
    {
        public VehicleFitting[] Parts;
    }

    public sealed class FittingRules
    {
        readonly IReadOnlyList<VehicleFitting>[] groups = new IReadOnlyList<VehicleFitting>[8];
        public int Count => groups.Length;
        public IReadOnlyList<VehicleFitting> this[int group] => groups[group];

        internal FittingRules(FittingsConfig source, BinaryWriter canonical)
        {
            if (!source || source.Parts == null) throw new InvalidDataException("GameConfig.Fittings");
            var values = (VehicleFitting[])source.Parts.Clone();
            Array.Sort(values, (a,b) => a.Id.CompareTo(b.Id));
            canonical.Write(values.Length);
            int next=0;
            for (int group=0; group<groups.Length; group++)
            {
                var options = new List<VehicleFitting>();
                while (next < values.Length && values[next].Id >> 3 == group)
                {
                    var part = values[next++];
                    if ((part.Id & 7) != options.Count || part.Price < 0 || (options.Count == 0 && part.Price != 0))
                        throw new InvalidDataException("Fitting ID / price " + part.Id);
                    options.Add(part);
                    canonical.Write(part.Id);
                    canonical.Write(part.Price);
                }
                if (options.Count == 0) throw new InvalidDataException("Empty fitting group " + group);
                groups[group] = options.AsReadOnly();
            }
            if (next != values.Length) throw new InvalidDataException("Fitting ID out of range");
        }
    }
}
