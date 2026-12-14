using System;
using Unity.Localization;

namespace Vysota
{
    [Serializable]
    public struct TrickReward
    {
        public int Id;
        public LocalizedString DisplayName;
        public readonly string Label => DisplayName == null || DisplayName.IsEmpty ? "" : DisplayName.GetLocalizedString();
        public int Points, Progress;
    }
}
