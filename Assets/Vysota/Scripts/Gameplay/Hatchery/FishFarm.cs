using System;
using System.Collections.Generic;
using UnityEngine;
namespace Vysota
{
    public enum LifeStage : byte { Eggs=1, Fry, Waiting, Rearing, Mature, Guided, Returning }
    public enum BroodAction : byte { Incubate=1, Transfer, Feed, Sell, Adopt, Launch, Recall }
    public enum FishLine : byte { Spark=1, Whale, Glow, Frost, Gold, Ironback }

    [Serializable, ReplicatedEntity]
    public sealed partial class Brood
    {
        [EntityId] public int Id;
        [Replicated] private int _Facility;
        [Replicated] private LifeStage _Stage;
        [Replicated] private FishLine _Line;
        [Replicated] private int _Revision;
        [Replicated] private float _Progress;
        [Replicated] private bool _Lesson;
        [Replicated] private bool _Deep;
        [Replicated] private float _Winch;
        [Replicated] private Vector3 _Center;
        [Replicated] private ulong _Pilot;
        [Replicated] private int _Followers;
        [Replicated] private float _DistanceTime;
        [Replicated] private float _JoinTime;
        [Replicated] private int _Contract;
        [Replicated] private bool _Premium;
        [Replicated] private int _BookingDay;
        [Replicated] private bool _Lamp;
        public MountKind Species=>Line is FishLine.Whale or FishLine.Ironback?MountKind.Whale:MountKind.Spark;
        public bool InFlight=>Stage is LifeStage.Guided or LifeStage.Returning;
        public int Count=>Species==MountKind.Whale?3:7;
    }
    [Serializable, ReplicatedEntity]
    public sealed partial class FishFarm
    {
        [Replicated] private List<Brood> _Batches=new();
        [Replicated] private int _PremiumDay;
        [Replicated] private int _Grown;
        [Replicated] private int _Sold;
        [Replicated] private int _Delivered;
        [Replicated] private int _Adopted;
        [Replicated] private int _Lines;
        [Replicated] private int _LastPay;
        public Brood Find(int id)
        {
            foreach(var batch in Batches)if(batch.Id==id)return batch;
            return null;
        }
        public Brood For(ulong pilot)
        {
            if(pilot!=0)foreach(var batch in Batches)if(batch.Pilot==pilot)return batch;
            return null;
        }
    }
}
