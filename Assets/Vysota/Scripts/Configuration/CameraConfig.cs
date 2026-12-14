using UnityEngine;

namespace Vysota
{
    [CreateAssetMenu(menuName = "Vysota/Client/CameraConfig")]
    public sealed class CameraConfig : ScriptableObject
    {
        [Range(.03f,.33f)] public float Sensitivity = .13f;
        [Min(1)] public float StickLookSpeed = 145;
        [Min(.1f)] public float MenuCursorSpeed = .85f;
        [Range(0,1)] public float Motion = .8f;
        [Range(20,120)] public float Title = 56, OnFoot = 68, Flight = 62, Tractor = 62, Fall = 73, Well = 42, Bench = 43;
        [Min(.05f)] public float InteractionHold = .6f;
        [Min(.01f)] public float NearClip = .035f;
        [Min(1)] public float FarClip = 225;
    }
}
