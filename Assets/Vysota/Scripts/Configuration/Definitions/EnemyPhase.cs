using System;
using System.IO;

namespace Vysota
{
    [Serializable]
    public struct EnemyPhase
    {
        public float Range;
        public float Speed;
        public float Radius;
        public float Windup;
        public float Recovery;
        public float ManeuverWindow;
        public float ManeuverSpeed;

        internal void Write(BinaryWriter writer)
        {
            if (!(Range > 0 && Speed > 0 && Radius > 0 && Windup > 0 && Recovery > 0 && ManeuverWindow >= 0 && ManeuverSpeed >= 0))
                throw new InvalidDataException("EnemyPhase");
            GameRules.WriteFinite(Range,writer);
            GameRules.WriteFinite(Speed,writer);
            GameRules.WriteFinite(Radius,writer);
            GameRules.WriteFinite(Windup,writer);
            GameRules.WriteFinite(Recovery,writer);
            GameRules.WriteFinite(ManeuverWindow,writer);
            GameRules.WriteFinite(ManeuverSpeed,writer);
        }
    }
}
