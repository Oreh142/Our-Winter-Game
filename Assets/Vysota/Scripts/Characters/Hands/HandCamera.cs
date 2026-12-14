using UnityEngine;

namespace Vysota
{
    // Clip offsets in the player's reference frame. Zero means the normal view.
    internal readonly struct HandCamera
    {
        public readonly Vector3 Offset, Tilt;
        public readonly float Fov;

        public HandCamera(Transform view,Transform impact,Transform lens,float strength)
        {
            Offset=view.localPosition+view.localRotation*(impact.localPosition*strength);
            var rotation=view.localRotation*Quaternion.SlerpUnclamped(Quaternion.identity,impact.localRotation,strength);
            var e=rotation.eulerAngles;
            Tilt=new Vector3(Mathf.DeltaAngle(0,e.x),Mathf.DeltaAngle(0,e.y),Mathf.DeltaAngle(0,e.z));
            // CameraLens uses one centimetre per degree. Y is the camera, Z the impulse.
            var channels=lens.localPosition;
            Fov=(channels.y+strength*channels.z)*100f;
        }
    }
}
