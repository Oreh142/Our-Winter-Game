using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Islands")]
    public sealed class IslandsConfig : ScriptableObject
    {
        public string Name = "Усадьба";
        [Min(1)] public float Radius = 32f;
        [Min(1)] public float FlightLimit = 134f;
    }
}
