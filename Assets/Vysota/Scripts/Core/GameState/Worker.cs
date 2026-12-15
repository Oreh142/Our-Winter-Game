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
        [Replicated] private bool _Reeling;
        [Replicated] private MountKind _Ride;
        [Replicated] private int _Hook;
        [Replicated] private int _Landed;
        [Replicated] private float _Bite;
        [Replicated] private float _Pull;
        [Replicated] private float _Tension;
        [Replicated] private int _Car;
        [Replicated] private bool _Speaking;
        [Replicated] private int _SlideFrom;
        [Replicated] private ulong _Bumped;
        [Replicated] private float _SlideLeft;
        [Replicated] private float _FallTime;
        [Replicated] private bool _Fan;
        [Replicated] private bool _Passenger;
        [Replicated] private float _Depth;
        [Replicated] private bool _FullBucket;
        [Replicated] private ulong _Snag;
        [Replicated] private ulong _HookedBy;
        [Replicated] private int _Struggles;
        [Replicated] private float _Grace;
        [Replicated] private float _LineTime;
        [Replicated] private float _DropSpeed;
        [Replicated] private Access _Activity;
        [Replicated] private int _OwnerId,_ActivityAction,_ActivitySlot;
        [Replicated] private uint _ActivityRevision;
        // Signed front-wheel deflection in tenths of a degree. Cosmetic only.
        [Replicated] private short _Steering;
        [Replicated] private byte _Emote;
        [Replicated] private float _EmoteTime;
        [NonSerialized] internal Vector3? DanceOrigin;

        [System.NonSerialized] internal Vector3? TrackStart;
        public bool AtWheel=>Tractor||Flying&&Car>0&&!Passenger;
        public float SteeringAngle
        {
            get=>Steering*.1f;
            set=>Steering=AtWheel?(short)Mathf.RoundToInt(Mathf.Clamp(value,-90,90)*10):(short)0;
        }

        public int WellId => Activity==Access.Well?OwnerId:0;
        public int RailDepot => Activity==Access.Rail?OwnerId:0;
        public int RailSeat => Activity==Access.Rail?ActivitySlot:0;
        public int Seat => Activity==Access.Bench?ActivitySlot:0;
        public bool Tractor => Activity==Access.Tractor;
        public bool OnBus => Activity==Access.Bus;
        public bool Flying => Activity==Access.Flying;

        public void Enter(int owner,int action,int slot=0,Access mode=Access.Interacting)
        {
            CrewEmotes.Stop(this);
            OwnerId=owner;
            ActivityAction=action;
            ActivitySlot=slot;
            Activity=mode;
            Steering=0;
            TrackStart=null;
            ActivityRevision++;
        }
        public void Exit()
        {
            if(Activity!=0)Enter(0,0,0,0);
        }
        internal bool ValidInteraction(WorldState w)
        {
            if(Activity==0)return OwnerId==0&&ActivitySlot==0&&ActivityAction==0;
            if(OnBus)return ActivitySlot is >=1 and <=TransportRules.BusCapacity && ActivityAction>0 &&
                w.BusRuns.Exists(run=>!run.Pickup&&run.Id==OwnerId&&ActivityAction<=run.Passengers);
            if(Activity==Access.Tractor)return OwnerId==1&&ActivitySlot==1;
            if(Activity==Access.Flying)return Car==0||Car>0&&Car<=w.Cars.Count&&Car==OwnerId;
            var instance=FarmObject.Find(w,OwnerId);
            if(instance==null||!instance.State.Supports(ActivityAction))return false;
            return Activity switch
            {
                Access.Well => instance.State is Well,
                Access.Bench => instance.State is Bench && Seat>0 &&
                    w.Objects[w.Layout.Slots<Bench>()[(Seat-1)/2]]==instance,
                Access.Rail => instance.State is RailwayStation && RailSeat>0,
                Access.Interacting => true,
                _ => false
            };
        }
    }
}
