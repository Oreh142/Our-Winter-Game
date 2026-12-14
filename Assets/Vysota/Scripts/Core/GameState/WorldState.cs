using System;
using System.Collections.Generic;

namespace Vysota
{
    // Workers use the connection id. The other entities share the farm sequence.
    [Serializable]
    public sealed class WorldState
    {
        public int Seed, NextId, Day=1, Orders, Bosses, Kills;
        public float Time; // seconds in current day, 0..Farm.DayLength
        public Phase Phase;
        public int Money;
        [NonSerialized] public List<StoredPack> Absent = new();
        public List<Worker> Workers=new List<Worker>();
        public List<ParkedCar> Cars=new List<ParkedCar> { new ParkedCar { Pos=CrewActions.Parking(1) } };
        public List<Site> Sites=new List<Site>();
        public List<Beast> Beasts=new List<Beast>();
        public int Islands; // Reserved in Wire. Always zero.
        public TractorState Tractor=new();
        public Career Career=new();
        public Hatchery Nursery=new();
        public Workshop Workshop=new();
        public byte Tamed;
        public ulong Caught;
        public int Wave, BossOrder; // boss sequence advances once on spawning, including after save/load
        public float Dispatch, Incursion; // seconds until return and time left to clear a breach
        public string Notice=""; // last global event
        public int NoticeId;
    }
}
