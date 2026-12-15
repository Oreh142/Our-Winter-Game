using System;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

namespace Vysota
{
    public sealed class GameRules
    {
        static GameRules current;
        public static GameRules Current => current ??= Load();
        public string Hash { get; }
        public FittingRules Fittings { get; }
        public WorldRules World { get; }
        public CultivationRules Cultivation { get; }
        public WaterRules Water { get; }
        public EconomyRules Economy { get; }
        public HarvestRules Harvest { get; }
        public TransportRules Transport { get; }
        public WorkersRules Workers { get; }
        public FishingRules Fishing { get; }
        public CombatRules Combat { get; }
        public ProductionRules Production { get; }
        public IslandsRules Islands { get; }
        public ProgressionRules Progression { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => current = null;

        static GameRules Load()
        {
            var config = Resources.Load<GameConfig>("GameConfig");
            if (!config) throw new InvalidDataException("Missing GameConfig");
            return config.Freeze();
        }

        internal GameRules(GameConfig config)
        {
            using var bytes = new MemoryStream();
            using var canonical = new BinaryWriter(bytes);
            canonical.Write(8); // Canonical rules schema.
            canonical.Write(TransportRules.BusCapacity);
            canonical.Write(Inventory.Size);
            canonical.Write(Inventory.Hotbar);
            foreach (var item in System.Linq.Enumerable.OrderBy(Items.All,item => item.Id))
            {
                canonical.Write((ushort)item.Id);
                canonical.Write(item.StackLimit);
                canonical.Write(item.Weight);
                canonical.Write(item.IsTool);
            }
            canonical.Write((ushort)ItemId.None);
            if (!config.World) throw new InvalidDataException("Missing GameConfig.World");
            World = new WorldRules(config.World, canonical);
            if (!config.Cultivation) throw new InvalidDataException("Missing GameConfig.Cultivation");
            Cultivation = new CultivationRules(config.Cultivation, canonical);
            if (!config.Water) throw new InvalidDataException("Missing GameConfig.Water");
            Water = new WaterRules(config.Water, canonical);
            if (!config.Economy) throw new InvalidDataException("Missing GameConfig.Economy");
            Economy = new EconomyRules(config.Economy, canonical);
            Harvest = new HarvestRules(config.Economy.Harvest, canonical);
            if (!config.Transport) throw new InvalidDataException("Missing GameConfig.Transport");
            Transport = new TransportRules(config.Transport, canonical);
            if (!config.Workers) throw new InvalidDataException("Missing GameConfig.Workers");
            Workers = new WorkersRules(config.Workers, canonical);
            if (!config.Fishing) throw new InvalidDataException("Missing GameConfig.Fishing");
            Fishing = new FishingRules(config.Fishing, canonical);
            if (!config.Combat) throw new InvalidDataException("Missing GameConfig.Combat");
            Combat = new CombatRules(config.Combat, canonical);
            if (!config.Production) throw new InvalidDataException("Missing GameConfig.Production");
            Production = new ProductionRules(config.Production, canonical);
            if (!config.Islands) throw new InvalidDataException("Missing GameConfig.Islands");
            Islands = new IslandsRules(config.Islands, canonical);
            if (!config.Progression) throw new InvalidDataException("Missing GameConfig.Progression");
            Progression = new ProgressionRules(config.Progression, canonical);
            if (World.SunsetAt >= World.NightAt || World.NightAt >= World.DayLength)
                throw new InvalidDataException("Invalid time of day phase order");
            if (Fishing.SchoolSize > 63 || Fishing.WhaleCount > Fishing.SchoolSize || (long)Fishing.PenPlaces * Fishing.PenLimit <= 2)
                throw new InvalidDataException("Check school size and pen capacity");
            if (!(Progression.SkillOne < Progression.SkillTwo && Progression.SkillTwo < Progression.SkillThree &&
                  Progression.SkillThree < Progression.SkillFour && Progression.SkillFour <= Progression.MaxSkill))
                throw new InvalidDataException("Check mastery thresholds");
            if (Economy.SmallPack > Economy.MediumPack || Economy.MediumPack > Economy.LargePack)
                throw new InvalidDataException("Backpack capacity must increase with tier");
            if (Transport.Span < 48) throw new InvalidDataException("The train must cross the island boundary");
            Fittings = new FittingRules(config.Fittings, canonical);
            canonical.Flush();
            using var sha = SHA256.Create();
            Hash = BitConverter.ToString(sha.ComputeHash(bytes.ToArray())).Replace("-", "").ToLowerInvariant();
        }

        internal static void WriteFinite(float value, BinaryWriter writer)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException("Non-finite rule");
            writer.Write(value);
        }

        internal static float Positive(float value, string name, BinaryWriter canonical)
        {
            if (!(value > 0) || float.IsInfinity(value)) throw new InvalidDataException(name);
            canonical.Write(value);
            return value;
        }

        internal static int Positive(int value, string name, BinaryWriter canonical)
        {
            if (value <= 0) throw new InvalidDataException(name);
            canonical.Write(value);
            return value;
        }
    }
}
