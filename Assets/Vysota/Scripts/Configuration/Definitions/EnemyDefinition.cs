using System;
using System.IO;

namespace Vysota
{
    [Serializable]
    public struct EnemyDefinition
    {
        public int Id;
        public EnemyPhase Early, Late;
        public int Damage;
        public int RushDamage;
        public int Experience;
        public int Money;
        public int Iron;
        public int Fertilizer;
        public int Moon;
        public float Rhythm;
        public float Side;
        public float ManeuverSide;
        public float ManeuverDistanceSq;
        public float Retreat;
        public float Advance;

        internal void Write(BinaryWriter writer)
        {
            if (Damage <= 0 || RushDamage <= 0 || Experience < 0 || Money < 0 || Iron < 0 || Fertilizer < 0 || Moon < 0)
                throw new InvalidDataException("Enemy rewards or damage");
            writer.Write(Id);
            Early.Write(writer);
            Late.Write(writer);
            writer.Write(Damage);
            writer.Write(RushDamage);
            writer.Write(Experience);
            writer.Write(Money);
            writer.Write(Iron);
            writer.Write(Fertilizer);
            writer.Write(Moon);
            GameRules.WriteFinite(Rhythm,writer);
            GameRules.WriteFinite(Side,writer);
            GameRules.WriteFinite(ManeuverSide,writer);
            GameRules.WriteFinite(ManeuverDistanceSq,writer);
            GameRules.WriteFinite(Retreat,writer);
            GameRules.WriteFinite(Advance,writer);
        }
    }
}
