using System.IO;

namespace Vysota
{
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
        public float RaidSight { get; }
        public float RaidSpeed { get; }
        public float RaidDelay { get; }
        public int RaidCash { get; }
        public float RetreatTime { get; }
        public int MiteHealth { get; }
        public int WispHealth { get; }
        public int BellHealth { get; }
        public int LeviathanHealth { get; }
        public int ReaperHealth { get; }
        public int VacuumHealth { get; }
        public float VacuumPull { get; }
        public float VacuumStop { get; }
        public float VacuumCone { get; }
        public float VacuumWave { get; }
        public float VacuumHeight { get; }
        public float VacuumBand { get; }
        public float VacuumSpin { get; }
        public float VacuumJet { get; }
        public int VacuumBonus { get; }
        public EnemyPhase VacuumBlast { get; }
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
            if (source.Enemies == null || source.Enemies.Length != 6) throw new InvalidDataException("Combat.Enemies");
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
            RaidSight = GameRules.Positive(source.RaidSight, nameof(CombatConfig.RaidSight), canonical);
            RaidSpeed = GameRules.Positive(source.RaidSpeed, nameof(CombatConfig.RaidSpeed), canonical);
            RaidDelay = GameRules.Positive(source.RaidDelay, nameof(CombatConfig.RaidDelay), canonical);
            RaidCash = GameRules.Positive(source.RaidCash, nameof(CombatConfig.RaidCash), canonical);
            RetreatTime = GameRules.Positive(source.RetreatTime, nameof(CombatConfig.RetreatTime), canonical);
            MiteHealth = GameRules.Positive(source.MiteHealth, nameof(CombatConfig.MiteHealth), canonical);
            WispHealth = GameRules.Positive(source.WispHealth, nameof(CombatConfig.WispHealth), canonical);
            BellHealth = GameRules.Positive(source.BellHealth, nameof(CombatConfig.BellHealth), canonical);
            LeviathanHealth = GameRules.Positive(source.LeviathanHealth, nameof(CombatConfig.LeviathanHealth), canonical);
            ReaperHealth = GameRules.Positive(source.ReaperHealth, nameof(CombatConfig.ReaperHealth), canonical);
            VacuumHealth = GameRules.Positive(source.VacuumHealth, nameof(CombatConfig.VacuumHealth), canonical);
            VacuumPull = GameRules.Positive(source.VacuumPull, nameof(CombatConfig.VacuumPull), canonical);
            VacuumStop = GameRules.Positive(source.VacuumStop, nameof(CombatConfig.VacuumStop), canonical);
            VacuumCone = GameRules.Positive(source.VacuumCone, nameof(CombatConfig.VacuumCone), canonical);
            VacuumWave = GameRules.Positive(source.VacuumWave, nameof(CombatConfig.VacuumWave), canonical);
            VacuumHeight = GameRules.Positive(source.VacuumHeight, nameof(CombatConfig.VacuumHeight), canonical);
            VacuumBand = GameRules.Positive(source.VacuumBand, nameof(CombatConfig.VacuumBand), canonical);
            VacuumSpin = GameRules.Positive(source.VacuumSpin, nameof(CombatConfig.VacuumSpin), canonical);
            VacuumJet = GameRules.Positive(source.VacuumJet, nameof(CombatConfig.VacuumJet), canonical);
            VacuumBonus = GameRules.Positive(source.VacuumBonus, nameof(CombatConfig.VacuumBonus), canonical);
            VacuumBlast = source.VacuumBlast;
            VacuumBlast.Write(canonical);
            if (VacuumCone >= 90 || VacuumJet >= 90 || VacuumHealth < 3 ||
                VacuumStop >= enemies[5].Early.Radius || VacuumBand >= VacuumBlast.Radius)
                throw new InvalidDataException("Vacuum geometry");
            ExtraPlayerHealth = GameRules.Positive(source.ExtraPlayerHealth, nameof(CombatConfig.ExtraPlayerHealth), canonical);
            SickleDamage = GameRules.Positive(source.SickleDamage, nameof(CombatConfig.SickleDamage), canonical);
            SickleUpgradeDamage = GameRules.Positive(source.SickleUpgradeDamage, nameof(CombatConfig.SickleUpgradeDamage), canonical);
        }
    }
}
