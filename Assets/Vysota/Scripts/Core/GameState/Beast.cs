using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Beast
    {
        [EntityId] public int Id;
        [Replicated] private BeastKind _Kind;
        [Replicated] private Vector3 _Pos;
        [Replicated] private Vector3 _Aim; // center of telegraphed impact
        [Replicated] private float _Yaw;
        [Replicated] private float _Timer;
        [Replicated] private float _Radius;
        [Replicated] private float _Hurt;
        [Replicated] private int _Hp;
        [Replicated] private int _MaxHp;
        [Replicated] private Intent _Intent;
        [Replicated] private LeviathanStorm _Storm;
        [Replicated] private int _RaidTarget;
        [Replicated] private int _Loot;
    }
}
