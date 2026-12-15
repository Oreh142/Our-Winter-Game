using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class ParkedCar
    {
        [NonSerialized] internal Vector3? Wheels;
        [Replicated] private bool _Auto;
        [Replicated] private CarStyle _Style=new();
        [Replicated] private int _BaseIsland; // Reserved in Wire. Always zero.
        [Replicated] private int _Phase;
        [Replicated] private Vector3 _Goal;
        [Replicated] private Vector3 _Pos;
        [Replicated] private float _Yaw;
    }
}
