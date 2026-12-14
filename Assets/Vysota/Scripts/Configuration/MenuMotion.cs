using UnityEngine;

namespace Vysota
{
    [System.Serializable]
    public sealed class MenuMotion
    {
        [Min(0)] public float Lift = 36;
        [Min(1)] public float Zoom = 1.12f;
        [Min(.01f)] public float Hover = .18f, Release = .15f;
        [Min(.01f)] public float Open = .45f, Return = .35f;
        [Min(.01f)] public float Launch = .22f, Fade = .16f, Deal = .32f;
    }
}
