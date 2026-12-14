using UnityEngine;

namespace Vysota
{
    // Local, short-window speech activity detector. No recording is written to
    // disk and the audio samples are never part of a command or world snapshot.
    public sealed class SpeechGate
    {
        float noise=.0012f,rise,tail;
        public bool Active{get;private set;}
        public void Reset(){noise=.0012f;rise=tail=0;Active=false;}
        public bool Process(float[] pcm,int channels,int hz){
            int count=pcm.Length/channels;
            float dt=count/(float)hz;
            float high=0,low=0,previous=0,energy=0,raw=0,peak=0;
            float dc=Mathf.Exp(-2*Mathf.PI*115/hz),smooth=1-Mathf.Exp(-2*Mathf.PI*3600/hz);
            int crosses=0;
            for(int i=0;i<pcm.Length;i+=channels){
                float x=pcm[i];
                low+=smooth*(x-low);
                high=dc*(high+low-previous);previous=low;
                raw+=x*x;
                energy+=high*high;
                peak=Mathf.Max(peak,Mathf.Abs(high));
                if(i>0&&(pcm[i-channels]<0)!=(x<0))crosses++;
            }
            float rms=Mathf.Sqrt(energy/count);
            float zcr=crosses/(2*dt);
            bool voiced=rms>Mathf.Max(.0055f,noise*2.9f)&&energy>raw*.22f&&zcr>70&&zcr<3500&&peak<rms*10;
            if(!voiced||rms<noise)
                noise=Mathf.Lerp(noise,Mathf.Clamp(rms,.0005f,.012f),Mathf.Min(.13f,dt*1.5f));
            rise=voiced?Mathf.Min(.1f,rise+dt):0;
            tail=voiced&&(Active||rise>=.045f)?.155f:Mathf.Max(0,tail-dt);
            return Active=tail>0;
        }
    }
}
