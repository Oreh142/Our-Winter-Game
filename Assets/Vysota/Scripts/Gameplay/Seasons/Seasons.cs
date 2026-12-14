using UnityEngine;

namespace Vysota
{
    public static class WorldSeasons
    {
        public static int DaysPerSeason => GameRules.Current.World.DaysPerSeason;
        static readonly string[] CalendarKeys={"Season.Winter","Season.Spring","Season.Summer","Season.Autumn"};

        // The calendar is derived entirely from the replicated farm clock. Day
        // numbers are one-based, including for worlds created before the update.
        static int DayOffset(WorldState w)=>w!=null&&w.Day>0?w.Day-1:0;
        public static int SeasonIndex(WorldState w)=>(DayOffset(w)/DaysPerSeason)%4;
        public static int SeasonDay(WorldState w)=>DayOffset(w)%DaysPerSeason+1;
        public static string SeasonName(WorldState w)=>Loc.Get(CalendarKeys[SeasonIndex(w)]);

        // The last 36 in-game hours blend into the next season. The turn of
        // the year is continuous, and the very first morning has settled snow.
        public static Vector4 SeasonWeights(WorldState w)
        {
            int current=SeasonIndex(w);
            float age=SeasonDay(w)-1+Mathf.Clamp01((w?.Time??0)/WorldQuery.DayLength);
            float fraction=Mathf.SmoothStep(0,1,Mathf.InverseLerp(DaysPerSeason-1.5f,DaysPerSeason,age));
            Vector4 result=Vector4.zero;
            result[current]=1-fraction;
            result[(current+1)%4]=fraction;
            return result;
        }
    }
}
