using UnityEngine;
using Unity.Localization;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Islands")]
    public sealed class IslandsConfig : ScriptableObject
    {
        public LocalizedString DisplayName = new() { TableReference = Loc.Table, TableEntryReference = "World.Home" };
        [Min(1)] public float Radius = 32f;
        [Min(1)] public float FlightLimit = 134f;
    }
}
