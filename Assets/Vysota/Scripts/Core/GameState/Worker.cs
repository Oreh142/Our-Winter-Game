using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class Worker
    {
        [EntityId] public ulong Id;
        [Replicated] private string _Name;
        [Replicated] private Inventory _Pack;
        [NonSerialized] public string Profile; // host-only reconnect key
        [Replicated] private Vector3 _Pos;
        [Replicated] private float _Yaw;
        [Replicated] private float _Pitch;
        [Replicated] private int _Hp=GameRules.Current.Workers.Health;
        [Replicated] private int _Water=WorldQuery.WaterCapacity;
        [Replicated] private float _AttackCd;
        [Replicated] private float _HurtCd;
        [Replicated] private float _Respawn;
        [Replicated] private bool _Flying;
        [Replicated] private bool _Reeling;
        [Replicated] private MountKind _Ride;
        [Replicated] private int _Hook;
        [Replicated] private int _Landed;
        [Replicated] private float _Bite;
        [Replicated] private float _Pull;
        [Replicated] private float _Tension;
        [Replicated] private int _Seat;
        [Replicated] private int _Car;
        [Replicated] private int _RailSeat;
        [Replicated] private bool _Speaking;
        [Replicated] private int _SlideFrom;
        [Replicated] private ulong _Bumped;
        [Replicated] private float _SlideLeft;
        [Replicated] private float _FallTime;
        [Replicated] private bool _Fan;
        [Replicated] private bool _Passenger;
        [Replicated] private bool _Tractor;
        [Replicated] private int _WellId;
        [Replicated] private float _Depth;
        [Replicated] private bool _FullBucket;
        [Replicated] private ulong _Snag;
        [Replicated] private ulong _HookedBy;
        [Replicated] private int _Struggles;
        [Replicated] private float _Grace;
        [Replicated] private float _LineTime;
        [Replicated] private float _DropSpeed;
    }
}
