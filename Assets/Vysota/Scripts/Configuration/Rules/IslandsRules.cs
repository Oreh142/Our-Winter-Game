using System.IO;
using Unity.Localization;

namespace Vysota
{
    public sealed class IslandsRules
    {
        readonly LocalizedString displayName;
        public string Name => displayName.GetLocalizedString();
        public float Radius { get; }
        public float FlightLimit { get; }

        internal IslandsRules(IslandsConfig source, BinaryWriter canonical)
        {
            displayName = source.DisplayName ?? throw new InvalidDataException("Islands.DisplayName");
            Radius = GameRules.Positive(source.Radius, nameof(source.Radius), canonical);
            FlightLimit = GameRules.Positive(source.FlightLimit, nameof(source.FlightLimit), canonical);
            if (string.IsNullOrEmpty(Name) || Radius < 1 || FlightLimit <= Radius)
                throw new InvalidDataException("Invalid homestead bounds");
        }
    }
}
