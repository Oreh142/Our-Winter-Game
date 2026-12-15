using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    public enum BuildingKind : byte
    {
        Field=1, Mill, Incubator, Cage, Barn, Pipe, Fence, Shed,
        Sprinkler, Beacon, WoodTable, SmithTable, AssemblyTable, SparkHome, WhaleHome
    }

    // Product 5 belongs to the independently towed wagon.
    public enum Implement : byte { None, Drill, Header, Spreader, Tank, Plough=6 }
    public enum Kit : byte { Wide=1, Tank, Bin, Motor, Trailer, AutoFeed, Deep }
    public enum MillJob : byte { None, Flour, Syrup, Feed, Lure, Compost, Mash, Seeds, BeetSeeds, MoonSeeds }

    // Grid buildings only. Hand beds, trees, machines, extra tables and mounted fish
    // still use the original site and pen lists with their existing save IDs.
    [Serializable, ReplicatedEntity]
    public sealed partial class Worksite
    {
        [EntityId] public int Id;
        [Replicated] private BuildingKind _Kind;
        [Replicated] private Vector3 _Pos;
        [Replicated] private int _Turn;
        [Replicated] private bool _Grant;
        [Replicated] private int _Revision;
        [Replicated] private FieldState _Field;
        [Replicated] private MillState _Mill;
        [Replicated] private int _Batch;

        public Quaternion Rotation=>Quaternion.Euler(0,Turn*90,0);
        public Vector3 Local(Vector3 point)=>Quaternion.Inverse(Rotation)*(point-Pos);
        public Vector3 World(Vector3 point)=>Pos+Rotation*point;
    }

    [Serializable, ReplicatedEntity]
    public sealed partial class MillState
    {
        [Replicated] private MillJob _Job;
        [Replicated] private int _Remaining;
        [Replicated] private float _Seconds;
        [Replicated] private int _Revision;
        [Replicated] private bool _Blocked;
    }

    [Serializable, ReplicatedEntity]
    public sealed partial class FieldState
    {
        // Row-major order. Seed and harvest marks keep each metre of a pass on
        // late join or reload, and pay out once for the complete six-metre section.
        public const int Rows=4, Columns=3, Count=Rows*Columns;
        [Replicated] private TrackedInts _Crop=new(Count);
        [Replicated] private TrackedInts _Growth=new(Count);
        [Replicated] private TrackedInts _Pass=new(Count);
        [Replicated] private int _Watered;
        [Replicated] private int _Manure;
        [Replicated] private int _Straw;
        [Replicated] private float _Irrigation;
        [Replicated] private int _SourceEnd;
        [Replicated] private bool _AutoWater;
        [Replicated] private int _Revision;
        public bool Ripe(int i)=>Crop[i]!=0&&Growth[i]>=1000;
        public bool Wet(int i)=>(Watered&(1<<i))!=0;
        public bool Fed(int i)=>(Manure&(1<<i))!=0;
        public int Sown
        {
            get{int n=0;for(int i=0;i<Count;i++)if(Crop[i]!=0)n++;return n;}
        }
        public int Ready
        {
            get{int n=0;for(int i=0;i<Count;i++)if(Ripe(i))n++;return n;}
        }
    }

    [Serializable, ReplicatedEntity]
    public sealed partial class FarmWorks
    {
        [Replicated] private List<Worksite> _Buildings=new();
        [Replicated] private MillState _HomeMill=new();
        [Replicated] private int _Kits;
        [Replicated] private int _LayoutRevision;
        [Replicated] private int _Grants;
        [Replicated] private bool _Starter;
        [Replicated] private float _GrowthClock;
        [Replicated] private Implement _Tool;
        [Replicated] private bool _Lowered;
        [Replicated] private bool _Assist=true;
        [Replicated] private int _Grain;
        [Replicated] private TrackedInts _Seed=new(3);
        [Replicated] private int _Fertilizer;
        [Replicated] private int _Water;
        [Replicated] private TrackedInts _Bin=new(4);
        [Replicated] private TrackedInts _Cart=new(4);
        [Replicated] private Vector3 _CartAt=new(7.5f,0,-9);
        [Replicated] private float _CartYaw=180;
        [Replicated] private ulong _Puller;
        [Replicated] private float _Pour;
        [Replicated] private bool _FromCart;
        [Replicated] private Vector3 _PourAt;
        [Replicated] private int _DriverRevision;
        [Replicated] private int _CartRevision;
        [Replicated] private int _Harvested;
        [Replicated] private int _Sown;
        [Replicated] private int _Processed;
        [Replicated] private bool _FirstCrop;
        [Replicated] private int _Equipment;
        [Replicated] private TrackedInts _Meadow=new(64);
        [Replicated] private CarStyle _Livery=new();
        public const int TractorKey=1,CartKey=16,PloughKey=32;
        public bool HasTractor=>(Equipment&TractorKey)!=0;
        public bool HasCart=>(Equipment&CartKey)!=0;
        public bool Owns(Implement tool)=>tool switch
        {
            Implement.None=>true,Implement.Tank=>Installed(Kit.Tank),
            Implement.Plough=>(Equipment&PloughKey)!=0,
            >=Implement.Drill and <=Implement.Spreader=>(Equipment&(1<<(int)tool))!=0,
            _=>false
        };
        [NonSerialized] internal Vector3 LastPosition;
        [NonSerialized] internal float LastYaw;
        [NonSerialized] internal ulong LastDriver;
        [NonSerialized] internal float Duration;
        public bool Installed(Kit kit)=>(Kits&(1<<(int)kit))!=0;
        public static int Load(TrackedInts load)=>load[0]+load[1]+load[2];
        public int BinCount=>Load(Bin);
        public int CartCount=>Load(Cart);
        public int BinCapacity=>GameRules.Current.Harvest.HeaderCapacity*(Installed(Kit.Bin)?2:1);
        public int CartCapacity=>GameRules.Current.Harvest.TrailerCapacity*(Installed(Kit.Trailer)?2:1);
        public int Width=>Installed(Kit.Wide)?2:1;
        public float Speed=>GameRules.Current.Harvest.WorkingSpeed*(Installed(Kit.Motor)?1.5f:1);
        public Worksite Find(int id)
        {
            foreach(var b in Buildings)if(b.Id==id)return b;
            return null;
        }
    }
}
