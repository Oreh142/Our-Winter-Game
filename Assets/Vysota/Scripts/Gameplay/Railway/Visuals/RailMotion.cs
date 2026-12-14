using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // The network supplies the remaining trip duration, not a sequence of positions.
    // A new peer samples once. Later snapshots adjust the local clock rate, never its position.
    public sealed class RailMotion
    {
        int trip=-1;
        float last=-1,rate=1,goal=1;
        public float Elapsed {get;private set;}
        public Vector3 Position=>RailTrajectory.At(Elapsed);
        public float Speed=>2*Min(RailTrajectory.Turn,Min(Elapsed,WorldQuery.TrainDuration-Elapsed))*RailTrajectory.AccelerationFactor*rate;
        public void Tick(int order,float remaining,float dt,bool host)
        {
            float sample=Clamp(WorldQuery.TrainDuration-remaining,0,WorldQuery.TrainDuration);
            if(trip!=order||host){
                trip=order;Elapsed=sample;last=remaining;rate=goal=1;
                return;
            }
            if(dt<=0)return;
            if(remaining!=last){
                last=remaining;
                goal=Clamp(1+(sample-Elapsed-dt)*1.65f,.86f,1.14f);
            }
            // Coast through short gaps. A long outage brings the train to a stop.
            // Leave room for the 12 Hz sample interval on either side of a half-second stall.
            float horizon=sample+1.12f;
            float ease=Clamp01((horizon-Elapsed)*3.5f);
            rate=MoveTowards(rate,goal*ease,dt*2.6f);
            Elapsed=Min(WorldQuery.TrainDuration,Min(horizon,Elapsed+dt*rate));
        }
    }
}
