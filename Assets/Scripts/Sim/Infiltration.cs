using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        public const float ApproachTime=8f, IncursionLength=85f, EscortLength=40f;
        const float RetreatTime=3f, EscortExit=IncursionLength-EscortLength;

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

        public static bool CanDispatch(WorldState w) => w.Dispatch<=0 && w.Incursion<=0 && Ready(w);

        static bool Approaching(WorldState w) => w.Dispatch>0 && w.Dispatch<=ApproachTime;
        static bool TrainBusy(WorldState w) => w.Incursion>0 || Approaching(w);
        public static bool Incoming(WorldState w) => Approaching(w) && Infected(w,w.Orders);
        static BeastKind Passenger(int arrival) => arrival==1?BeastKind.Bell:
            arrival==2?BeastKind.Reaper:BeastKind.Leviathan;

        static Beast Leader(WorldState w)
        {
            foreach(var b in w.Beasts) if(Boss(b.Kind)) return b;
            return null;
        }

        public static string Alert(WorldState w)
        {
            if(Approaching(w))
            {
                string message=Incoming(w)?"Состав заражён  ·  "+Name(Passenger(w.Orders))+" через ":"Чистый состав  ·  Прибытие через ";
                return message+Mathf.CeilToInt(w.Dispatch)+" с";
            }
            if(w.Incursion<=0) return "";
            var leader=Leader(w);
            if(leader==null) return "Сопровождение уходит к поезду";
            if(w.Incursion<=RetreatTime) return Name(leader.Kind)+" отступает к поезду";
            if(w.Incursion>EscortExit && w.Incursion<=EscortExit+RetreatTime && w.Beasts.Count>1)
                return "Малые машины уходят к поезду";
            return "Инфильтрация  ·  До отхода "+Mathf.CeilToInt(w.Incursion)+" с";
        }

        static void TrainTick(WorldState w,float dt)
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
                    if(escaped) Announce(w,"Машины отступили. Платформа снова принимает груз");
                }
                else if(w.Beasts.Count==0) w.Incursion=0;
                else if(before>EscortExit && w.Incursion<=EscortExit)
                {
                    if(w.Beasts.RemoveAll(b=>!Boss(b.Kind))>0)
                        Announce(w,"Сопровождение покинуло поле");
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
                Announce(w,"Поезд прибыл. Платформа принимает груз");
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
            var b=SpawnBeast(w,kind,new Vector3(x,Boss(kind)?1.1f:.6f,17f));
            b.Yaw=180;
            b.Aim=new Vector3(endX,0,Boss(kind)?12.7f:13.6f);
            b.Timer=duration;
        }

        // The final three seconds are a visible withdrawal, not another attack.
        // Both the entry motion and the exit have their entire state in the snapshot.
        static bool InTransit(WorldState w,Beast b,float dt)
        {
            bool leaving=w.Incursion>0 && (w.Incursion<=RetreatTime ||
                (!Boss(b.Kind) && w.Incursion<=EscortExit+RetreatTime));
            if(leaving)
            {
                b.Intent=Intent.Hunt;
                b.Timer=0;
                var exit=new Vector3(b.Pos.x<0?-10.5f:5.2f,0,17);
                var target=Route(b.Pos,exit);
                var delta=target-b.Pos;
                b.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                b.Pos=Vector3.MoveTowards(b.Pos,target,dt*(Boss(b.Kind)?9:12));
                return true;
            }
            if(b.Intent!=Intent.Hunt || b.Timer<=0) return false;
            b.Pos=Vector3.Lerp(b.Pos,b.Aim,dt/b.Timer);
            b.Timer=Mathf.Max(0,b.Timer-dt);
            return true;
        }
    }
}
