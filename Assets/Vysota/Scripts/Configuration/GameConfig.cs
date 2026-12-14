using Unity.Localization;
using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        static GameConfig active;
        public static GameConfig Active => active ? active : active = Resources.Load<GameConfig>("GameConfig");
        [Tooltip("Shared key data for the localization tables used by gameplay and UI.")]
        public SharedTableData[] TextTables = System.Array.Empty<SharedTableData>();
        public Sprite[] ItemIcons;
        public MenuMotion Menu = new();
        public CameraConfig Camera;
        public AudioConfig Audio;
        public WorldShaders Shaders;

        public WorldConfig World;
        public CultivationConfig Cultivation;
        public WaterConfig Water;
        public EconomyConfig Economy;
        public TransportConfig Transport;
        public WorkersConfig Workers;
        public FishingConfig Fishing;
        public CombatConfig Combat;
        public ProductionConfig Production;
        public IslandsConfig Islands;
        public ProgressionConfig Progression;

        public FittingsConfig Fittings;

        public GameRules Freeze() => new GameRules(this);
    }
}
