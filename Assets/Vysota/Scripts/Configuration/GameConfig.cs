using UnityEngine;

namespace Vysota
{
    [System.Serializable]
    public struct WorldShaders
    {
        public Shader Backrooms;
        public Shader Country;
        public Shader FarmWeave;
        public Shader Filament;
        public Shader Print;
        public Shader SeasonAir;
        public Shader SeasonCover;
        public Shader Strata;
    }

    [CreateAssetMenu(menuName = "Vysota/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        static GameConfig active;
        public static GameConfig Active => active ? active : active = Resources.Load<GameConfig>("GameConfig");
        public UITheme Theme;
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
