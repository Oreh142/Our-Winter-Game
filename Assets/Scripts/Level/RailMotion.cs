using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // The network supplies the remaining trip duration, not a sequence of positions.
    // A new peer samples once. Later snapshots adjust the local clock rate, never its position.
    public sealed class RailMotion
    {
        public const float Track=20.7f, Platform=1.75f;
        const float Turn=Farm.TrainDuration/3f, Span=256f;
        int trip=-1;
        float last=-1,rate=1,goal=1;
        public float Elapsed {get;private set;}
        public Vector3 Position=>At(Elapsed);
        public float Speed=>Min(32,2*Min(Elapsed,Farm.TrainDuration-Elapsed)*Span/(Turn*Turn))*rate;
        public void Tick(int order,float remaining,float dt,bool host)
        {
            float sample=Clamp(Farm.TrainDuration-remaining,0,Farm.TrainDuration);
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
            Elapsed=Min(Farm.TrainDuration,Min(horizon,Elapsed+dt*rate));
        }
        public static Vector3 At(float elapsed)
        {
            // Two tangent straight runs, joined behind the far cloud bank. No
            // discontinuous position, including the invisible part of the journey.
            float t=Clamp(elapsed,0,Farm.TrainDuration);
            float distance=Min(t,Farm.TrainDuration-t);
            if(distance<=Turn){
                float x=Span*distance*distance/(Turn*Turn);
                return new Vector3(Platform+(t<Turn*1.5f?x:-x),0,Track);
            }
            float u=(t-Turn)/Turn;
            float side=Span*(1+2*u-12*u*u+8*u*u*u);
            float loop=Sin(PI*u);
            return new Vector3(Platform+side,0,Track+350*loop*loop);
        }
    }
}
