using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class Beast
    {
        public int Id;
        public BeastKind Kind;
        public Vector3 Pos, Aim; // center of telegraphed impact
        public float Yaw, Timer, Radius, Hurt;
        public int Hp, MaxHp;
        public Intent Intent;
        public LeviathanStorm Storm;
    }
}
