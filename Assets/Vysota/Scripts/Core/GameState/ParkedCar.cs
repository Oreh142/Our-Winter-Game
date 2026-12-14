using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class ParkedCar
    {
        public bool Auto;
        public CarStyle Style=new();
        public int BaseIsland; // Reserved in Wire. Always zero.
        public int Phase;
        public Vector3 Goal;
        public Vector3 Pos;
        public float Yaw;
    }
}
