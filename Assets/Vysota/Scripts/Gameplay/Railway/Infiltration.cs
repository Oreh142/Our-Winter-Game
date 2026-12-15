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

        public static int NextInfected(WorldState w)
        {
            int trip=w.Dispatch>0&&!w.Trade.EmptyTrip?w.Orders:w.Orders+1;
            while(!Infected(w,trip)) trip++;
            return trip;
        }

        public static int NextLeviathan(WorldState w)
        {
            int trip=Mathf.Max(3,NextInfected(w));
            while(!Infected(w,trip)||Passenger(trip)!=BeastKind.Leviathan)trip++;
            return trip;
        }

        public static bool CanDispatch(WorldState w,IInventoryView bag) => w.Dispatch<=0 && w.Incursion<=0 && FarmCommands.Ready(w,bag);

        static bool Approaching(WorldState w) => w.Dispatch>0 && w.Dispatch<=ApproachTime;
        internal static bool TrainBusy(WorldState w) => w.Incursion>0 || Approaching(w);
        public static bool Incoming(WorldState w) => Approaching(w) && !w.Trade.EmptyTrip && Infected(w,w.Orders);
        static BeastKind Passenger(int arrival) => arrival==1?BeastKind.Bell:
            arrival==2?BeastKind.Reaper:
            ((arrival-2)/4)%2==1?BeastKind.Vacuum:BeastKind.Leviathan;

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
            foreach(var visitor in w.Beasts)
                if(visitor.Intent==Intent.Ravage)return Loc.Get("Train.Ravage");
            foreach(var visitor in w.Beasts)
                if(visitor.Intent==Intent.Plunder)return Loc.Get("Train.Plunder");
            var leader=Leader(w);
            if(leader==null)
            {
                float left=w.Incursion-EscortExit;
                return w.Trade.Passenger(0)!=0&&left>RetreatTime?
                    Loc.Get("Train.Incursion")+Mathf.CeilToInt(left)+Loc.Get("Units.Seconds"):Loc.Get("Train.Escort");
            }
            if(w.Incursion<=RetreatTime) return FarmCommands.Name(leader.Kind)+Loc.Get("Train.LeaderRetreat");
            if(w.Beasts.TrueForAll(b=>b.Intent is Intent.Withdraw or Intent.Board))return Loc.Get("Train.Flee");
            if(w.Incursion>EscortExit && w.Incursion<=EscortExit+RetreatTime)
                return Loc.Get("Train.SmallRetreat");
            return Loc.Get("Train.Incursion")+Mathf.CeilToInt(w.Incursion)+Loc.Get("Units.Seconds");
        }

        internal static void TrainTick(WorldState w,float dt)
        {
            if(w.Incursion>0)
            {
                // Never erase an enemy on the farm. Finish the visible climb
                // before the last surviving passenger starts the empty return trip.
                w.Incursion=Mathf.Max(.001f,w.Incursion-dt);
                int boarded=0;
                for(int i=w.Beasts.Count-1;i>=0;i--)
                {
                    var b=w.Beasts[i];
                    if(b.Intent!=Intent.Board||b.Timer>0)continue;
                    int ticket=((int)b.Kind+1)|(b.Loot==0?0:8);
                    w.Trade.Raiders|=ticket<<(4*b.RaidTarget);
                    w.Beasts.RemoveAt(i);
                    boarded++;
                }
                if(w.Beasts.Count==0)
                {
                    w.Incursion=0;
                    if(w.Trade.RaidTrip)
                    {
                        Freight.Depart(w,w.DispatchDepot,null,false);
                        Farm.Announce(w,Loc.Get("Train.RaidLeft"));
                    }
                }
                else if(boarded>0&&Leader(w)!=null)Farm.Announce(w,Loc.Get("Train.EscortLeft"));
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
            w.Trade.Raiders=0;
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
            float deadline=w.Incursion;
            // A leader waiting on the flatcar still gives the escorts their
            // normal window. Only a defeated leader triggers an immediate recall.
            if(!WorldQuery.Boss(b.Kind)&&(w.Trade.Passenger(0)!=0||Leader(w)!=null))deadline-=EscortExit;
            if(b.Intent is Intent.Withdraw or Intent.Board||w.Incursion>0&&deadline<=RetreatTime)
            {
                FarmRaid.Return(w,b,dt,deadline);
                return true;
            }
            if(b.Intent!=Intent.Hunt || b.Timer<=0) return false;
            b.Pos=Vector3.Lerp(b.Pos,b.Aim,dt/b.Timer);
            b.Timer=Mathf.Max(0,b.Timer-dt);
            return true;
        }
    }
}
