using UnityEngine;

namespace Vysota
{
    public static class TrainIncursions
    {
        public static float ApproachTime => GameRules.Current.Combat.ApproachTime;
        public static float IncursionLength => GameRules.Current.Combat.IncursionLength;
        public static float EscortLength => GameRules.Current.Combat.EscortLength;
        internal static float RetreatTime => GameRules.Current.Combat.RetreatTime;
        internal static float EscortExit => IncursionLength-EscortLength;

        // The timetable is a pure function of seed and trip number. Rolling a new
        // encounter on load would let a late client see a different warning.
        public static bool Infected(WorldState w,int arrival)
        {
            if(arrival<1) return false;
            if(arrival<=3) return true;
            if(arrival<6) return false;
            // One visitor at 6 or 7, 10 or 11, etc. Guaranteed gap of 3..5 trips.
            int block=(arrival-2)/4;
            uint hash=unchecked((uint)w.Seed+0x9e3779b9u*(uint)block);
            hash=unchecked((hash^(hash>>16))*0x7feb352du);
            hash=unchecked((hash^(hash>>15))*0x846ca68bu);
            return arrival==2+4*block+(int)((hash^(hash>>16))&1);
        }

        public static int NextLeviathan(WorldState w)
        {
            int trip=w.Dispatch>0?w.Orders:w.Orders+1;
            if(trip<=3) return 3;
            while(!Infected(w,trip)) trip++;
            return trip;
        }

        public static bool CanDispatch(WorldState w,IInventoryView bag) => w.Dispatch<=0 && w.Incursion<=0 && FarmCommands.Ready(w,bag);

        static bool Approaching(WorldState w) => w.Dispatch>0 && w.Dispatch<=ApproachTime;
        internal static bool TrainBusy(WorldState w) => w.Incursion>0 || Approaching(w);
        public static bool Incoming(WorldState w) => Approaching(w) && Infected(w,w.Orders);
        static BeastKind Passenger(int arrival) => arrival==1?BeastKind.Bell:
            arrival==2?BeastKind.Reaper:BeastKind.Leviathan;

        internal static Beast Leader(WorldState w)
        {
            foreach(var b in w.Beasts) if(WorldQuery.Boss(b.Kind)) return b;
            return null;
        }

        public static string Alert(WorldState w)
        {
            if(Approaching(w))
            {
                string message=Incoming(w)?Loc.Get("Train.Infected")+FarmCommands.Name(Passenger(w.Orders))+Loc.Get("Train.In"):Loc.Get("Train.Clean");
                return message+Mathf.CeilToInt(w.Dispatch)+Loc.Get("Units.Seconds");
            }
            if(w.Incursion<=0) return "";
            var leader=Leader(w);
            if(leader==null) return Loc.Get("Train.Escort");
            if(w.Incursion<=RetreatTime) return FarmCommands.Name(leader.Kind)+Loc.Get("Train.LeaderRetreat");
            if(w.Incursion>EscortExit && w.Incursion<=EscortExit+RetreatTime && w.Beasts.Count>1)
                return Loc.Get("Train.SmallRetreat");
            return Loc.Get("Train.Incursion")+Mathf.CeilToInt(w.Incursion)+Loc.Get("Units.Seconds");
        }

        internal static void TrainTick(WorldState w,float dt)
        {
            if(w.Incursion>0)
            {
                float before=w.Incursion;
                w.Incursion=Mathf.Max(0,before-dt);
                if(w.Incursion<=.001f)
                {
                    bool escaped=Leader(w)!=null;
                    w.Beasts.Clear();
                    w.Incursion=0;
                    if(escaped) Farm.Announce(w,Loc.Get("Train.PlatformClear"));
                }
                else if(w.Beasts.Count==0) w.Incursion=0;
                else if(before>EscortExit && w.Incursion<=EscortExit)
                {
                    if(w.Beasts.RemoveAll(b=>!WorldQuery.Boss(b.Kind))>0)
                        Farm.Announce(w,Loc.Get("Train.EscortLeft"));
                }
            }
            if(w.Dispatch<=0) return;
            float last=w.Dispatch;
            w.Dispatch=Mathf.Max(0,last-dt);
            if(last>ApproachTime && w.Dispatch<=ApproachTime+.0005f)
            {
                w.Dispatch=Mathf.Min(ApproachTime,w.Dispatch);
            }
            if(w.Dispatch>.0005f) return;
            w.Dispatch=0;
            if(w.BossOrder>=w.Orders) return;
            w.BossOrder=w.Orders;
            if(!Infected(w,w.Orders))
            {
                Farm.Announce(w,Loc.Get("Train.Arrived"));
                return;
            }

            w.Incursion=IncursionLength;
            var leader=Passenger(w.Orders);
            // Lanes between the station benches, parcel chute and ticket office.
            Unload(w,leader,-10.5f,-8,1.25f);
            Unload(w,leader==BeastKind.Reaper?BeastKind.Wisp:BeastKind.Mite,5.2f,3f,.65f);
            if(w.Workers.Count>1 || leader==BeastKind.Leviathan)
                Unload(w,leader==BeastKind.Reaper?BeastKind.Mite:BeastKind.Wisp,-2.6f,-1.4f,.91f);
            if(w.Workers.Count>=5) Unload(w,BeastKind.Mite,13f,11,.82f);
        }

        static void Unload(WorldState w,BeastKind kind,float x,float endX,float duration)
        {
            var frame=RailTrajectory.Station(w,w.DispatchDepot);
            var b=Combat.SpawnBeast(w,kind,RailTrajectory.Place(frame,new Vector3(x,WorldQuery.Boss(kind)?1.1f:.6f,17f)));
            b.Yaw=180+frame.Yaw;
            b.Aim=RailTrajectory.Place(frame,new Vector3(endX,0,WorldQuery.Boss(kind)?12.7f:13.6f));
            b.Timer=duration;
        }

        // The final three seconds are a visible withdrawal, not another attack.
        // Both the entry motion and the exit have their entire state in the snapshot.
        internal static bool InTransit(WorldState w,Beast b,float dt)
        {
            bool leaving=w.Incursion>0 && (w.Incursion<=RetreatTime ||
                (!WorldQuery.Boss(b.Kind) && w.Incursion<=EscortExit+RetreatTime));
            if(leaving)
            {
                b.Intent=Intent.Hunt;
                b.Timer=0;
                var frame=RailTrajectory.Station(w,w.DispatchDepot);
                var exit=frame.World(new Vector3(frame.Local(b.Pos).x<0?-10.5f:5.2f,0,0));
                var target=Combat.Route(b.Pos,exit);
                var delta=target-b.Pos;
                b.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                b.Pos=Vector3.MoveTowards(b.Pos,target,dt*(WorldQuery.Boss(b.Kind)?9:12));
                return true;
            }
            if(b.Intent!=Intent.Hunt || b.Timer<=0) return false;
            b.Pos=Vector3.Lerp(b.Pos,b.Aim,dt/b.Timer);
            b.Timer=Mathf.Max(0,b.Timer-dt);
            return true;
        }
    }
}
