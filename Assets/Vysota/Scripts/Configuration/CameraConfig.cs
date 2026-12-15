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
        [Range(45,95)] public float DriverFov = 74, TractorDriverFov = 76, HoodFov = 62;
        [Range(30,75)] public float CarSteeringLock = 52, TractorSteeringLock = 62;
        [Range(0,1)] public float CabinVibration = .15f;
        public Vector3 CarSeat = new(-.338f,1.23f,.086f);
        public Vector3 CarHood = new(0,1.18f,1.24f);
        public Vector3 TractorSeat = new(0,1.982f,-1.02f);
        public Vector3 TractorHood = new(0,1.927f,.81f);
        [Range(0,25)] public float CarSight = 5, TractorSight = 10;
        [Range(25,70)] public float AlbumPitch = 42;
        [Range(-180,180)] public float AlbumYaw = 22;
        [Range(28,75)] public float AlbumFov = 47;
        [Min(12)] public float AlbumDistance = 32;
        [Min(.05f)] public float InteractionHold = .6f;
        [Min(.01f)] public float NearClip = .035f;
        [Min(1)] public float FarClip = 225;
    }
}
