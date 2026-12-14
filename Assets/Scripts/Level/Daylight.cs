using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public readonly struct Daylight
    {
        public readonly float Dawn, Night, Dusk, Warm;
        public readonly Vector3 Source;
        public const float Postcard=24;
        static float Ramp(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public Daylight(float time)
        {
            float t=Repeat(time,WorldQuery.DayLength);
            float morning=t>WorldQuery.DayLength-50?t-WorldQuery.DayLength:t;
            Dawn=Ramp(-44,-1,morning)*(1-Ramp(22,92,morning));
            Night=Ramp(WorldQuery.SunsetAt+25,WorldQuery.NightAt+8,t)*(1-Ramp(WorldQuery.DayLength-42,WorldQuery.DayLength,t));
            Dusk=Ramp(WorldQuery.SunsetAt-27,WorldQuery.SunsetAt+30,t)*(1-Ramp(WorldQuery.SunsetAt+30,WorldQuery.NightAt+8,t));
            Warm=Max(Dawn,Dusk);
            float height=Lerp(.39f,.105f,Dusk);
            height=Lerp(height,Lerp(.052f,.214f,Ramp(-8,63,morning)),Dawn);
            height=Lerp(height,.247f,Night);
            float azimuth=Lerp(-.22f,.34f-.32f*Ramp(-24,90,morning),Dawn);
            Source=new Vector3(azimuth,height,1).normalized;
        }
    }
}
