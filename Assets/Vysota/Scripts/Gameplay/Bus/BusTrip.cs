using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // One vehicle. Nearby joins share the incoming run. A departure has only a
    // visual stand-in, never a live worker, inventory or transport connection.
    [Serializable, ReplicatedEntity]
    public sealed partial class BusTrip
    {
        [EntityId] public int Id;
        [Replicated] private float _Elapsed, _Yaw, _Facing;
        [Replicated] private Vector3 _Stop;
        [Replicated] private bool _Pickup, _Fan;
        [Replicated] private int _Passengers;
        [NonSerialized] public string Profile;

        public const float Floor=.87f, StopX=4.55f, VerticalPhase=.17f;
        public const float PodX=2.96f, PodZ=2.72f, PodRadius=1.22f;
        public float Landing => Pickup ? GameRules.Current.Transport.BusPickup : GameRules.Current.Transport.BusArrival;
        public float Close => Landing+(Pickup?7.85f:ExitTime(Passengers)+.16f);
        public float Takeoff => Close+.65f;
        public float Duration => Takeoff+GameRules.Current.Transport.BusDeparture;
        public Quaternion Heading => Quaternion.Euler(0,Yaw,0);
        public Vector3 Park => Stop-Heading*Vector3.right*StopX;
        public static float ExitTime(int order) => 3.56f+Max(0,order-1)*.87f;

        public static BusTrip Active(WorldState w) => w.BusRuns.Count==0?null:w.BusRuns[0];

        public static void Arrive(WorldState w,Worker p)
        {
            // A reconnect retires its own stand-in even with a different TCP id.
            w.BusRuns.RemoveAll(run=>run.Pickup&&run.Profile==p.Profile);
            var trip=w.BusRuns.Find(run=>!run.Pickup&&run.Elapsed<run.Landing*.8f&&run.Passengers<TransportRules.BusCapacity);
            if(trip==null)
            {
                trip=new BusTrip{Id=++w.NextId,Stop=BusPier.Stop,Yaw=BusPier.Heading};
                // Never leave a new guest waiting through a backlog of pickups.
                w.BusRuns.Insert(Min(1,w.BusRuns.Count),trip);
            }
            int seat=1;
            while(w.Workers.Exists(q=>q.OnBus&&q.ActivitySlot==seat))seat++;
            p.Enter(trip.Id,++trip.Passengers,seat,Access.Bus);
            p.Yaw=trip.Yaw+78;
            p.Pitch=13;
            var active=Active(w);
            p.Pos=active.Rider(p,active.Elapsed).Position;
        }

        public static void Depart(WorldState w,Worker p)
        {
            // Nobody to collect on the ground if the guest never disembarked.
            if(p.OnBus)
            {
                if(!w.Workers.Exists(other=>other!=p&&other.OnBus&&other.OwnerId==p.OwnerId))
                    w.BusRuns.RemoveAll(run=>run.Id==p.OwnerId&&run.Elapsed<run.Landing);
                return;
            }
            w.BusRuns.Add(new BusTrip {Id=++w.NextId,Stop=BusPier.Stop,Yaw=BusPier.Heading,
                Pickup=true,Facing=BusPier.Heading-90,Fan=p.Fan,Profile=p.Profile});
        }

        internal static void Tick(WorldState w,float dt)
        {
            var trip=Active(w);
            if(trip==null)return;
            trip.Elapsed+=dt;
            if(trip.Elapsed>=trip.Duration)
            {
                w.BusRuns.RemoveAt(0);
                trip=Active(w);
                if(trip==null)return;
            }
            foreach(var p in w.Workers)
            {
                if(!p.OnBus)continue;
                p.Pos=trip.Rider(p,trip.Elapsed).Position;
                if(p.OwnerId==trip.Id&&trip.Elapsed>=trip.Landing+ExitTime(p.ActivityAction))
                {
                    p.Exit();
                }
            }
        }

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
        public float Door(float time)=>Ease(Landing,Landing+.56f,time)-Ease(Close,Takeoff,time);

        // The simulation, the body rig and the first-person view all sample this path.
        public Pose Vehicle(float time)
        {
            float approach=Clamp01(1-time/Landing),depart=InverseLerp(Takeoff,Duration,time);
            // Clear the parked vehicles vertically before accelerating. On the
            // way in, finish braking above the stop and settle straight down.
            float phase=approach+depart;
            float speed=InverseLerp(VerticalPhase,1,phase);
            float distance=speed*speed, direction=depart>0?1:-1;
            float lift=SmoothStep(0,1,phase*2.48f);
            float bend=Sin(distance*PI);
            var offset=new Vector3(-16*bend-13*distance,8*lift+18*distance,108*distance*direction);
            // Turn into the tangent of the curved path, easing back to the stop heading.
            float heading=-direction*Atan2(16*PI*Cos(distance*PI)+13,108)*Rad2Deg;
            var bank=Quaternion.Euler((depart>0?-7:5)*speed,heading*.7f*Ease(0,.48f,speed),-3*bend);
            return new Pose(Park+Heading*offset,Heading*bank);
        }

        // Eight passenger seats flank the aisle. The guards use the space by the door.
        public static Vector3 Seat(int seat)
        {
            int row=(seat-1)/2;
            return new Vector3((seat%2==1?1:-1)*.99f,Floor,row==3?1.24f:-1.24f*(row+1));
        }

        public readonly struct PassengerPose
        {
            public readonly Vector3 Position;
            public readonly Quaternion Rotation;
            public readonly float Sit,Walk;
            public PassengerPose(Vector3 pos,Quaternion rotation,float sit,float walk)
            {
                Position=pos;Rotation=rotation;Sit=sit;Walk=walk;
            }
        }

        public static float StepHeight(float x) =>
            Floor-.29f*Ease(1.14f,1.54f,x)-.29f*Ease(1.54f,1.94f,x)-.29f*Ease(1.94f,2.34f,x);

        public PassengerPose Rider(Worker p,float time)
        {
            var bus=Vehicle(time);
            float t=p.OwnerId==Id?time-Landing-(p.ActivityAction-1)*.87f:0;
            var seat=Seat(p.ActivitySlot);
            float rise=Ease(.1f,.63f,t), aisle=Ease(.4f,1.05f,t);
            float forward=Ease(.91f,1.87f,t);
            float across=InverseLerp(1.74f,3.56f,t);
            float x=Lerp(seat.x,0,aisle)+StopX*across;
            float z=seat.z*(1-forward);
            // Leave room between passengers and keep the save recovery point clear.
            float side=((p.ActivitySlot+1)/2)*(p.ActivitySlot%2==0?-1:1)*.86f;
            z+=side*Ease(2.62f,3.56f,t);
            float yaw=Lerp(0,seat.z>0?180:0,aisle);
            yaw=Lerp(yaw,90,Ease(1.45f,1.97f,t));
            yaw-=Atan2(side,2.35f)*Rad2Deg*Ease(2.51f,2.94f,t);
            return new PassengerPose(bus.position+bus.rotation*new Vector3(x,StepHeight(x),z),
                bus.rotation*Quaternion.Euler(0,yaw,0),1-rise,Ease(.4f,.8f,t)*(1-Ease(3.45f,3.56f,t)));
        }
    }
}
