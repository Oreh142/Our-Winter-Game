using System;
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

    sealed class FanVoice
    {
        readonly SpeechGate gate=new();
        AudioClip loop;
        float[] pcm;
        string device;
        float retry,lastRead,opened;
        int last;
        public string Status{get;private set;}="Ожидание";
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
            if(!listen){if(loop)Stop();retry=0;Status="Выключен";return false;}
            float now=Time.realtimeSinceStartup;
            if(now<retry)return false;
            try{
                if(!loop){
                    var inputs=Microphone.devices;
                    if(inputs.Length==0)return Failed("Нет микрофона",now);
                    device=null; // Follow the OS default input device.
                    Microphone.GetDeviceCaps(device,out int lo,out int hi);
                    int hz=hi<=0?16000:Mathf.Clamp(16000,Mathf.Max(8000,lo),hi);
                    loop=Microphone.Start(device,true,1,hz);
                    if(!loop)return Failed("Нет доступа",now);
                    pcm=new float[loop.channels*(loop.frequency/32)];
                    opened=lastRead=now;
                    Status="Подключение";
                }
                if(now-lastRead<.029f)return gate.Active;
                int pos=Microphone.GetPosition(device);
                int span=pcm.Length/loop.channels;
                if(pos<0||pos==last||pos<span&&last==0){
                    if(now-lastRead>.5f&&now-opened>1)return Failed("Проверьте доступ",now);
                    return now-lastRead<.2f&&gate.Active;
                }
                int offset=(pos+loop.samples-span)%loop.samples;
                if(!loop.GetData(pcm,offset))return Failed("Нет сигнала",now);
                lastRead=now;last=pos;
                bool active=gate.Process(pcm,loop.channels,loop.frequency);
                Status=active?"Есть голос":"Тишина";
                return active;
            }catch(Exception){return Failed("Нет доступа",now);}
        }
    }

    public sealed partial class FarmClient
    {
        readonly FanVoice voice=new();
        bool sentSpeech;
        public bool VoiceOn{get;private set;}
        public string VoiceStatus=>voice.Status;
        public void ToggleVoice(){
            VoiceOn=!VoiceOn;
            if(!VoiceOn)voice.Stop();
#if !VYSOTA_QA
            PlayerPrefs.SetInt("owg.mic",VoiceOn?1:0);PlayerPrefs.Save();
#endif
        }
        void OnApplicationFocus(bool focused){
            if(focused)return;
            voice.Stop();
            if(sentSpeech&&session?.Me is Worker p)SendSpeech(p,false);
        }
        void UpdateVoice(Worker p){
#if !VYSOTA_QA
            SendSpeech(p,voice.Tick(VoiceOn&&p.Fan&&p.Hp>0&&Application.isFocused));
#endif
        }
        void SendSpeech(Worker p,bool active){
            if(active==sentSpeech)return;
            sentSpeech=active;
            if(p.Fan&&p.Hp>0)session.Do(new FarmCommand{Action=Verb.Voice,Target=active?1:0});
        }
    }
}
