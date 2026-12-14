using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Rules/Production")]
    public sealed class ProductionConfig : ScriptableObject
    {
        [Min(0.0001f)] public int TableWood = 2;
        [Min(0.0001f)] public int TableIron = 1;
        [Min(0.0001f)] public float WorkPulse = .82f;
        public WorkshopRecipe[] Entries;
        [Min(0.0001f)] public int MachineLimit = 3;
    }
}
