using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class BenchSpot
    {
        [Replicated] private Vector3 _Left, _Right;
        [Replicated] private bool _Lookout;

        public Vector3 Center => (Left+Right)*.5f;
        public Vector3 Axis => (Right-Left).normalized;
        public float Yaw => Mathf.Atan2(-Axis.z,Axis.x)*Mathf.Rad2Deg + (Lookout?0:180);
        public Vector3 Exit(int seat) => Point(seat)+Quaternion.Euler(0,Yaw,0)*Vector3.forward*1.25f;
        public Vector3 Point(int seat) => seat%2==1?Left:Right;
    }
}
