using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class Worker
    {
        public ulong Id;
        public string Name;
        public Inventory Pack;
        [NonSerialized] public string Profile; // host-only reconnect key
        public Vector3 Pos;
        public float Yaw, Pitch;
        public int Hp=GameRules.Current.Workers.Health, Water=WorldQuery.WaterCapacity;
        public float AttackCd, HurtCd, Respawn;
        public bool Flying, Reeling;
        public MountKind Ride;
        public int Hook, Landed;
        public float Bite, Pull, Tension;
        public int Seat, Car, RailSeat;
        public bool Speaking;
        public int SlideFrom;
        public ulong Bumped;
        public float SlideLeft;
        public float FallTime;
        public bool Fan, Passenger, Tractor;
        public int WellId;
        public float Depth;
        public bool FullBucket;
        public ulong Snag, HookedBy;
        public int Struggles;
        public float Grace,LineTime,DropSpeed;
    }
}
