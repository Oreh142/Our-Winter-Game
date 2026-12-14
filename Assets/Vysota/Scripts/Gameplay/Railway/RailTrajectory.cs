using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class RailTrajectory
    {
        public const float Track = 20.7f;
        public static float TrackOffset => Track-WorldQuery.Depot.z;
        public static FarmAnchor Station(WorldState w,int depot) => FarmObject.Placement(w,depot).Frame;
        // All rail formulas share the original platform's local coordinate frame.
        public static Vector3 Place(FarmAnchor station,Vector3 point) => station.World(point-WorldQuery.Depot);
        public static Vector3 Relative(FarmAnchor station,Vector3 point) => station.Local(point)+WorldQuery.Depot;
        public const float Platform = 1.75f;
        public static float Turn => WorldQuery.TrainDuration/3f;
        public static float Span => GameRules.Current.Transport.Span;
        public static float AccelerationFactor => Span/(Turn*Turn);
        public static Vector3 At(float elapsed)
        {
            // Two tangent straight runs, joined behind the far cloud bank. No
            // discontinuous position, including the invisible part of the journey.
            float t=Clamp(elapsed,0,WorldQuery.TrainDuration);
            float distance=Min(t,WorldQuery.TrainDuration-t);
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
