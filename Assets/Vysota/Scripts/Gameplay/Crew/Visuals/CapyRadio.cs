using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // Four bars of electric keys, muted bass and a brushed offbeat.
    internal static class CapyRadio
    {
        const int Rate=24000,Beat=11340;
        internal const float Phase=PI*Rate/Beat;
        public static AudioClip Loop()
        {
            var samples=new float[Beat*16];
            var noise=new System.Random(659);
            int[,] notes={{45,60,64,67,71},{50,60,64,66,69},{43,59,62,66,69},{40,59,62,67,71}};
            void Pluck(int start,int note,float gain,int length,float decay)
            {
                float omega=2*PI*440*Pow(2,(note-69)/12f)/Rate;
                for(int i=0;i<length;i++)
                {
                    float x=omega*i;
                    float env=gain*Min(1,i/134f)*Exp(-decay*i/Rate)*Min(1,(length-i)/800f);
                    samples[(start+i)%samples.Length]+=env*(Sin(x)+.25f*Sin(2.003f*x)+.12f*Sin(3*x));
                }
            }
            for(int bar=0;bar<4;bar++)
            {
                int start=bar*4*Beat;
                Pluck(start,notes[bar,0],.27f,Beat*2,3.2f);
                Pluck(start+Beat*5/2,notes[bar,0]+7,.19f,Beat,5);
                for(int k=1;k<5;k++)
                {
                    Pluck(start+Beat/2+k*257,notes[bar,k],.086f,Beat*3,3.3f);
                    Pluck(start+Beat*3+k*151,notes[bar,k],.052f,Beat,6);
                }
                Pluck(start+Beat*2,notes[bar,bar%2+2]+12,.082f,Beat,6);
                Pluck(start+Beat*7/2,notes[bar,4]+12,.05f,Beat,7);
            }
            for(int i=0;i<samples.Length;i++)
            {
                float t=(i%Beat)/(float)Rate;
                float kick=.29f*Sin(2*PI*54*t+3*(1-Exp(-62*t)))*Exp(-18*t);
                float brush=(float)(noise.NextDouble()-.5)*(.17f*Exp(-53*Abs(t-.247f))+
                    (i/Beat%2!=0?.15f*Exp(-30*t):0));
                samples[i]=Clamp(samples[i]+kick+brush,-.96f,.96f);
            }
            var clip=AudioClip.Create("Island swing",samples.Length,1,Rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
