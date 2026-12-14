using System;
using UnityEngine;

namespace Vysota
{
    sealed class FanVoice
    {
        readonly SpeechGate gate=new();
        AudioClip loop;
        float[] pcm;
        string device;
        float retry,lastRead,opened;
        int last;
        public string Status{get;private set;}=Loc.Get("Mic.Waiting");
        public void Stop(){
            if(loop){
                try{Microphone.End(device);}catch(Exception){}
                UnityEngine.Object.Destroy(loop);
            }
            loop=null;device=null;pcm=null;last=0;gate.Reset();
        }
        bool Failed(string message,float now){
            Stop();retry=now+6;Status=message;return false;
        }
        public bool Tick(bool listen){
            if(!listen){if(loop)Stop();retry=0;Status=Loc.Get("Mic.Off");return false;}
            float now=Time.realtimeSinceStartup;
            if(now<retry)return false;
            try{
                if(!loop){
                    var inputs=Microphone.devices;
                    if(inputs.Length==0)return Failed(Loc.Get("Mic.Missing"),now);
                    device=null; // Follow the OS default input device.
                    Microphone.GetDeviceCaps(device,out int lo,out int hi);
                    int hz=hi<=0?16000:Mathf.Clamp(16000,Mathf.Max(8000,lo),hi);
                    loop=Microphone.Start(device,true,1,hz);
                    if(!loop)return Failed(Loc.Get("Mic.Denied"),now);
                    pcm=new float[loop.channels*(loop.frequency/32)];
                    opened=lastRead=now;
                    Status=Loc.Get("Mic.Connecting");
                }
                if(now-lastRead<.029f)return gate.Active;
                int pos=Microphone.GetPosition(device);
                int span=pcm.Length/loop.channels;
                if(pos<0||pos==last||pos<span&&last==0){
                    if(now-lastRead>.5f&&now-opened>1)return Failed(Loc.Get("Mic.CheckAccess"),now);
                    return now-lastRead<.2f&&gate.Active;
                }
                int offset=(pos+loop.samples-span)%loop.samples;
                if(!loop.GetData(pcm,offset))return Failed(Loc.Get("Mic.NoSignal"),now);
                lastRead=now;last=pos;
                bool active=gate.Process(pcm,loop.channels,loop.frequency);
                Status=active?Loc.Get("Mic.Voice"):Loc.Get("Mic.Silence");
                return active;
            }catch(Exception){return Failed(Loc.Get("Mic.Denied"),now);}
        }
    }
}
