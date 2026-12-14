using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Vehicle fittings")]
    public sealed class FittingsConfig : ScriptableObject
    {
        public VehicleFitting[] Parts;
    }
}
