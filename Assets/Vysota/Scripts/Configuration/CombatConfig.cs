using System;
using System.IO;
using UnityEngine;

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

    [CreateAssetMenu(menuName = "Vysota/Rules/Combat")]
    public sealed class CombatConfig : ScriptableObject
    {
        [Min(0.0001f)] public float SickleCooldown = .55f;
        [Min(0.0001f)] public float HurtTime = .18f;
        [Min(0.0001f)] public float Invulnerability = .9f;
        [Min(0.0001f)] public float RespawnTime = 5f;
        [Min(0.0001f)] public float SicklePointReach = 8.4f;
        [Min(0.0001f)] public float GiantBodyReach = 5.25f;
        [Min(0.0001f)] public float NearArc = .6f;
        [Min(0.0001f)] public float AttackArc = .55f;
        [Min(0.0001f)] public float StormReady = 1.16f;
        [Min(0.0001f)] public float StormReach = 16f;
        [Min(0.0001f)] public float RhythmFrequency = 3.8f;
        [Min(0.0001f)] public float ReaperOverrun = 2.25f;
        [Min(0.0001f)] public float GiantOverrun = 4.1f;
        [Min(0.0001f)] public float StompDistance = 4.5f;
        [Min(0.0001f)] public float StompRadius = 5.6f;
        [Min(0.0001f)] public float LateStompRadius = 6.3f;
        [Min(0.0001f)] public float StompTime = 1.95f;
        [Min(0.0001f)] public float LateStompTime = 1.7f;
        [Min(0.0001f)] public float CrowdRadius = 1.4f;
        [Min(0.0001f)] public float CrowdForce = .8f;
        public EnemyDefinition[] Enemies;
        public StormPhaseDefinition[] Entries;
        [Min(0.0001f)] public float StormHitRadius = .48f;
        [Min(0.0001f)] public float ApproachTime = 8f;
        [Min(0.0001f)] public float IncursionLength = 85f;
        [Min(0.0001f)] public float EscortLength = 40f;
        [Min(0.0001f)] public float RetreatTime = 3f;
        [Min(0.0001f)] public int MiteHealth = 24;
        [Min(0.0001f)] public int WispHealth = 31;
        [Min(0.0001f)] public int BellHealth = 260;
        [Min(0.0001f)] public int LeviathanHealth = 470;
        [Min(0.0001f)] public int ReaperHealth = 350;
        [Min(0.0001f)] public float ExtraPlayerHealth = .45f;
        [Min(0.0001f)] public int SickleDamage = 18;
        [Min(0.0001f)] public int SickleUpgradeDamage = 9;
    }

    public sealed class CombatRules
    {
        public float SickleCooldown { get; }
        public float HurtTime { get; }
        public float Invulnerability { get; }
        public float RespawnTime { get; }
        public float SicklePointReach { get; }
        public float GiantBodyReach { get; }
        public float NearArc { get; }
        public float AttackArc { get; }
        public float StormReady { get; }
        public float StormReach { get; }
        public float RhythmFrequency { get; }
        public float ReaperOverrun { get; }
        public float GiantOverrun { get; }
        public float StompDistance { get; }
        public float StompRadius { get; }
        public float LateStompRadius { get; }
        public float StompTime { get; }
        public float LateStompTime { get; }
        public float CrowdRadius { get; }
        public float CrowdForce { get; }
        public float StormHitRadius { get; }
        public float ApproachTime { get; }
        public float IncursionLength { get; }
        public float EscortLength { get; }
        public float RetreatTime { get; }
        public int MiteHealth { get; }
        public int WispHealth { get; }
        public int BellHealth { get; }
        public int LeviathanHealth { get; }
        public int ReaperHealth { get; }
        public float ExtraPlayerHealth { get; }
        public int SickleDamage { get; }
        public int SickleUpgradeDamage { get; }

        readonly EnemyDefinition[] enemies;
        public EnemyDefinition Enemy(int id) => enemies[id];
        readonly StormPhaseDefinition[] entries;
        public int Count => entries.Length;
        public StormPhaseDefinition Entry(int id) => entries[id];

        internal CombatRules(CombatConfig source, BinaryWriter canonical)
        {
            SickleCooldown = GameRules.Positive(source.SickleCooldown, nameof(CombatConfig.SickleCooldown), canonical);
            HurtTime = GameRules.Positive(source.HurtTime, nameof(CombatConfig.HurtTime), canonical);
            Invulnerability = GameRules.Positive(source.Invulnerability, nameof(CombatConfig.Invulnerability), canonical);
            RespawnTime = GameRules.Positive(source.RespawnTime, nameof(CombatConfig.RespawnTime), canonical);
            SicklePointReach = GameRules.Positive(source.SicklePointReach, nameof(CombatConfig.SicklePointReach), canonical);
            GiantBodyReach = GameRules.Positive(source.GiantBodyReach, nameof(CombatConfig.GiantBodyReach), canonical);
            NearArc = GameRules.Positive(source.NearArc, nameof(CombatConfig.NearArc), canonical);
            AttackArc = GameRules.Positive(source.AttackArc, nameof(CombatConfig.AttackArc), canonical);
            StormReady = GameRules.Positive(source.StormReady, nameof(CombatConfig.StormReady), canonical);
            StormReach = GameRules.Positive(source.StormReach, nameof(CombatConfig.StormReach), canonical);
            RhythmFrequency = GameRules.Positive(source.RhythmFrequency, nameof(CombatConfig.RhythmFrequency), canonical);
            ReaperOverrun = GameRules.Positive(source.ReaperOverrun, nameof(CombatConfig.ReaperOverrun), canonical);
            GiantOverrun = GameRules.Positive(source.GiantOverrun, nameof(CombatConfig.GiantOverrun), canonical);
            StompDistance = GameRules.Positive(source.StompDistance, nameof(CombatConfig.StompDistance), canonical);
            StompRadius = GameRules.Positive(source.StompRadius, nameof(CombatConfig.StompRadius), canonical);
            LateStompRadius = GameRules.Positive(source.LateStompRadius, nameof(CombatConfig.LateStompRadius), canonical);
            StompTime = GameRules.Positive(source.StompTime, nameof(CombatConfig.StompTime), canonical);
            LateStompTime = GameRules.Positive(source.LateStompTime, nameof(CombatConfig.LateStompTime), canonical);
            CrowdRadius = GameRules.Positive(source.CrowdRadius, nameof(CombatConfig.CrowdRadius), canonical);
            CrowdForce = GameRules.Positive(source.CrowdForce, nameof(CombatConfig.CrowdForce), canonical);
            if (source.Enemies == null || source.Enemies.Length != 5) throw new InvalidDataException("Combat.Enemies");
            enemies = (EnemyDefinition[])source.Enemies.Clone();
            foreach (var row in enemies)
            {
                if ((uint)row.Id >= enemies.Length || enemies[row.Id].Id != row.Id) throw new InvalidDataException("Combat enemy ID");
                row.Write(canonical);
            }
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i].Id != i) throw new InvalidDataException("Combat enemy order");
            if (source.Entries == null || source.Entries.Length != 3) throw new InvalidDataException("Combat.Entries");
            entries = (StormPhaseDefinition[])source.Entries.Clone();
            canonical.Write(entries.Length);
            for (int i = 0; i < entries.Length; i++)
            {
                var row = entries[i];
                if (row.Id != i || row.Lines < 4 || row.OpenDelay < 0 || row.Waves <= 0 || (long)row.Lines * row.Waves > 48 || row.Speed <= 0 || row.Length <= 0 || row.Warning <= 0 || row.Damage < 0 || row.Interval < 0 || (row.Waves > 1 && row.Interval <= 0)) throw new InvalidDataException($"Combat[{i}]");
                canonical.Write(row.Id);
                canonical.Write(row.Lines);
                canonical.Write(row.Waves);
                GameRules.WriteFinite(row.Interval,canonical);
                GameRules.WriteFinite(row.Warning,canonical);
                GameRules.WriteFinite(row.OpenDelay,canonical);
                GameRules.WriteFinite(row.Speed,canonical);
                GameRules.WriteFinite(row.Length,canonical);
                canonical.Write(row.Damage);
            }

            StormHitRadius = GameRules.Positive(source.StormHitRadius, nameof(CombatConfig.StormHitRadius), canonical);
            ApproachTime = GameRules.Positive(source.ApproachTime, nameof(CombatConfig.ApproachTime), canonical);
            IncursionLength = GameRules.Positive(source.IncursionLength, nameof(CombatConfig.IncursionLength), canonical);
            EscortLength = GameRules.Positive(source.EscortLength, nameof(CombatConfig.EscortLength), canonical);
            RetreatTime = GameRules.Positive(source.RetreatTime, nameof(CombatConfig.RetreatTime), canonical);
            MiteHealth = GameRules.Positive(source.MiteHealth, nameof(CombatConfig.MiteHealth), canonical);
            WispHealth = GameRules.Positive(source.WispHealth, nameof(CombatConfig.WispHealth), canonical);
            BellHealth = GameRules.Positive(source.BellHealth, nameof(CombatConfig.BellHealth), canonical);
            LeviathanHealth = GameRules.Positive(source.LeviathanHealth, nameof(CombatConfig.LeviathanHealth), canonical);
            ReaperHealth = GameRules.Positive(source.ReaperHealth, nameof(CombatConfig.ReaperHealth), canonical);
            ExtraPlayerHealth = GameRules.Positive(source.ExtraPlayerHealth, nameof(CombatConfig.ExtraPlayerHealth), canonical);
            SickleDamage = GameRules.Positive(source.SickleDamage, nameof(CombatConfig.SickleDamage), canonical);
            SickleUpgradeDamage = GameRules.Positive(source.SickleUpgradeDamage, nameof(CombatConfig.SickleUpgradeDamage), canonical);
        }
    }
}
