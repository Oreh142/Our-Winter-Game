using UnityEngine;

namespace Vysota
{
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
