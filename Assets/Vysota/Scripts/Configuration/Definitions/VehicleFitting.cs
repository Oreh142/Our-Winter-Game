using System;
using Unity.Localization;

namespace Vysota
{
    [Serializable]
    public struct VehicleFitting
    {
        public int Id;
        public LocalizedString DisplayName;
        public readonly string Name => DisplayName.GetLocalizedString();
        public int Price;
        public int Color;
    }
}
