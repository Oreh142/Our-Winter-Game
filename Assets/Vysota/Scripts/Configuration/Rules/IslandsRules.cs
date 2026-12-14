using System.IO;

namespace Vysota
{
    public sealed class IslandsRules
    {
        public string Name { get; }
        public float Radius { get; }
        public float FlightLimit { get; }

        internal IslandsRules(IslandsConfig source, BinaryWriter canonical)
        {
            Name = source.Name;
            Radius = GameRules.Positive(source.Radius, nameof(source.Radius), canonical);
            FlightLimit = GameRules.Positive(source.FlightLimit, nameof(source.FlightLimit), canonical);
            if (string.IsNullOrEmpty(Name) || Radius < 1 || FlightLimit <= Radius)
                throw new InvalidDataException("Проверьте границы усадьбы");
        }
    }
}
