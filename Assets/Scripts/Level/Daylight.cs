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
            float t=Repeat(time,Farm.DayLength);
            float morning=t>Farm.DayLength-50?t-Farm.DayLength:t;
            Dawn=Ramp(-44,-1,morning)*(1-Ramp(22,92,morning));
            Night=Ramp(Farm.SunsetAt+25,Farm.NightAt+8,t)*(1-Ramp(Farm.DayLength-42,Farm.DayLength,t));
            Dusk=Ramp(Farm.SunsetAt-27,Farm.SunsetAt+30,t)*(1-Ramp(Farm.SunsetAt+30,Farm.NightAt+8,t));
            Warm=Max(Dawn,Dusk);
            float height=Lerp(.39f,.105f,Dusk);
            height=Lerp(height,Lerp(.052f,.214f,Ramp(-8,63,morning)),Dawn);
            height=Lerp(height,.247f,Night);
            float azimuth=Lerp(-.22f,.34f-.32f*Ramp(-24,90,morning),Dawn);
            Source=new Vector3(azimuth,height,1).normalized;
        }
    }
}
