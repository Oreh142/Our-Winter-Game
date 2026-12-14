using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    // Data only. Workers use the connection id, all other ids share the farm sequence.
    public enum Tool : byte { Rye, Beet, Moon, Sprinkler, Beacon, Bread, Sickle, Fertilizer, Pack }
    public enum Verb : byte { Use, Attack, Craft, Remove, Sell, Flight, Cast, Reel, Cancel, Tame, Mount, Sit, Skin, BuyCar, Recall, Passenger, Rail, PackMove, BuyIsland, Tractor, Tow, Trick, Winch, Jump, Snag, Struggle, Study, Slide, Voice, Tune, BuildPen, Stock, SellRoe, FeedRoe, DismantlePen, PlantTree, ChopTree, Produce, BuildTable }
    public enum SiteKind : byte { Well, Depot, Stump, Scrap, Plot, Sprinkler, Beacon, Tree, Workbench }
    public enum BeastKind : byte { Mite, Wisp, Bell, Reaper, Leviathan }
    public enum Intent : byte { Hunt, Windup, Recover }
    public enum Phase : byte { Day, Sunset, Night }
    public enum MountKind : byte { Car, Spark, Whale }

    [Serializable] public struct FarmCommand
    {
        public Verb Action;
        public ulong Peer;
        public byte Count;
        public Tool Tool;
        public Vector3 Point; // world space, ground at y=0
        public int Target; // Site or Beast id. 0 for ground.
    }
    [Serializable] public sealed class Worker
    {
        public ulong Id;
        public string Name;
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
    [Serializable] public sealed class ParkedCar
    {
        public bool Auto;
        public CarStyle Style=new();
        public int BaseIsland;
        public int Phase;
        public Vector3 Goal;
        public Vector3 Pos;
        public float Yaw;
    }
    [Serializable] public sealed class Site
    {
        public int Id;
        public SiteKind Kind;
        public Vector3 Pos;
        public Tool Crop;
        public int Tank, Cuts, Table;
        public bool Watered;
        public float Growth; // 0..1, ripe at 1
        public float Cooldown; // depleted stump/scrap, or beacon pulse
    }
    [Serializable] public sealed class Beast
    {
        public int Id;
        public BeastKind Kind;
        public Vector3 Pos, Aim; // center of telegraphed impact
        public float Yaw, Timer, Radius, Hurt;
        public int Hp, MaxHp;
        public Intent Intent;
        public LeviathanStorm Storm;
    }
    [Serializable] public sealed class WorldState
    {
        public int Seed, NextId, Day=1, Orders, Bosses, Kills;
        public float Time; // seconds in current day, 0..Farm.DayLength
        public Phase Phase;
        public int Wood=GameRules.Current.World.StartWood, Iron=GameRules.Current.World.StartIron, Money, Fertilizer, SickleLevel;
        public int[] Seeds={GameRules.Current.World.StartRye,GameRules.Current.World.StartBeet,GameRules.Current.World.StartMoon}, Harvest={0,0,0};
        public List<Worker> Workers=new List<Worker>();
        public List<ParkedCar> Cars=new List<ParkedCar> { new ParkedCar { Pos=CrewActions.Parking(1) } };
        public List<Site> Sites=new List<Site>();
        public List<Beast> Beasts=new List<Beast>();
        public int PackLevel, SmallFish, BigFish;
        public int[] Slots=Array.Empty<int>();
        public int Islands;
        public TractorState Tractor=new();
        public Career Career=new();
        public Hatchery Nursery=new();
        public int Saplings=GameRules.Current.World.StartSaplings;
        public Workshop Workshop=new();
        public byte Tamed;
        public ulong Caught;
        public int Wave, BossOrder; // boss sequence advances once on spawning, including after save/load
        public float Dispatch, Incursion; // seconds until return and time left to clear a breach
        public string Notice=""; // last global event
        public int NoticeId;
    }

    public static class WorldQuery
    {
        public static float Grid => GameRules.Current.World.Grid;
        public static float Reach => GameRules.Current.World.Reach;
        public static float AttackReach => GameRules.Current.World.AttackReach;
        public static float DayLength => GameRules.Current.World.DayLength;
        public static float SunsetAt => GameRules.Current.World.SunsetAt;
        public static float NightAt => GameRules.Current.World.NightAt;
        public static float TrainDuration => GameRules.Current.World.TrainDuration;
        public static int WaterCapacity => GameRules.Current.World.WaterCapacity;
        public static int MaxSickle => GameRules.Current.World.MaxSickle;
        public static readonly Vector3 Well=new Vector3(-5,0,2), Depot=new Vector3(0,0,17);
        public static Vector3 Snap(Vector3 p) => new Vector3(Mathf.Round(p.x/Grid)*Grid,0,Mathf.Round(p.z/Grid)*Grid);
        public static Worker Player(WorldState w,ulong id)
        {
            foreach (var p in w.Workers) if(p.Id==id) return p;
            return null;
        }
        public static Site FindSite(WorldState w,int id)
        {
            foreach (var s in w.Sites) if(s.Id==id) return s;
            return null;
        }
        public static Beast FindBeast(WorldState w,int id)
        {
            foreach (var b in w.Beasts) if(b.Id==id) return b;
            return null;
        }
        public static bool Boss(BeastKind kind) => kind==BeastKind.Bell || kind==BeastKind.Reaper || kind==BeastKind.Leviathan;
    }
}
