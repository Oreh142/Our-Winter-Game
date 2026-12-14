using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Client/AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Range(0,1)] public float Music = .65f, Effects = .8f;
        [Range(0,1)] public float FieldMusic = .39f, MenuMusic = .46f, BossMusic = .10f, BossPulse = .42f;
        public AudioClip[] Clips = System.Array.Empty<AudioClip>();
    }
}
