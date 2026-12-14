using System;

namespace Vysota
{
    [Serializable]
    public struct StormPhaseDefinition
    {
        public int Id;
        public int Lines;
        public int Waves;
        public float Interval;
        public float Warning;
        public float OpenDelay;
        public float Speed;
        public float Length;
        public int Damage;
    }
}
