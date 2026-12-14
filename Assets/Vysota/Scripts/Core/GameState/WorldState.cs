using System;
using System.Collections.Generic;

namespace Vysota
{
    // Workers use the connection id. The other entities share the farm sequence.
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class WorldState
    {
        [Replicated] private FarmLayout _Layout=new();
        [Replicated] private List<FarmObject> _Objects=new();
        [Replicated] private int _DispatchDepot;
        [Replicated] private int _Seed;
        [Replicated] private int _NextId;
        [Replicated] private int _Day=1;
        [Replicated] private int _Orders;
        [Replicated] private int _Bosses;
        [Replicated] private int _Kills;
        [Replicated] private float _Time; // seconds in current day, 0..Farm.DayLength
        [Replicated] private Phase _Phase;
        [Replicated] private int _Money;
        // Installed by the live level. Headless simulations use placement and reach checks alone.
        [NonSerialized] public Func<Worker,Type,int,int,UnityEngine.Vector3,bool> Visibility;
        [NonSerialized] public List<StoredPack> Absent = new();
        [Replicated] private List<Worker> _Workers=new List<Worker>();
        [Replicated] private List<ParkedCar> _Cars=new();
        [Replicated] private List<Site> _Sites=new List<Site>();
        [Replicated] private List<Beast> _Beasts=new List<Beast>();
        [Replicated] private int _Islands; // Reserved in Wire. Always zero.
        [Replicated] private TractorState _Tractor=new();
        [Replicated] private Career _Career=new();
        [Replicated] private Hatchery _Nursery=new();
        [Replicated] private Workshop _Workshop=new();
        [Replicated] private byte _Tamed;
        [Replicated] private ulong _Caught;
        [Replicated] private int _Wave;
        [Replicated] private int _BossOrder; // boss sequence advances once on spawning, including after save/load
        [Replicated] private float _Dispatch;
        [Replicated] private float _Incursion; // seconds until return and time left to clear a breach
        [Replicated] private string _Notice=""; // last global event
        [Replicated] private int _NoticeId;
    }
}
