using UnityEngine;

namespace Vysota
{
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
        [Min(.1f)] public float RaidSight = 19f;
        [Min(.1f)] public float RaidSpeed = 4.5f;
        [Min(.1f)] public float RaidDelay = 2.2f;
        [Min(1)] public int RaidCash = 2;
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
}
