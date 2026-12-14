using UnityEngine;

namespace Vysota
{
    // Fixed placements are ordered once on import. Site identities are assigned by Farm.Add.
    [ReplicatedEntity]
    public sealed partial class FarmAnchor
    {
        [Replicated] private Vector3 _Pos;
        [Replicated] private float _Yaw;

        public Quaternion Rotation => Quaternion.Euler(0,Yaw,0);
        public Vector3 World(Vector3 local) => Pos + Rotation * local;
        public Vector3 Local(Vector3 world) => Quaternion.Inverse(Rotation) * (world-Pos);
        public static FarmAnchor At(Vector3 pos,float yaw=0) => new() { Pos=pos,Yaw=yaw };
    }
}
