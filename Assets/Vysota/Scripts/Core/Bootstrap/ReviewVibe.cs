#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            void PointWheel(int slot)
            {
                float a=(slot-1)*Mathf.PI/3;
                InputSystem.QueueStateEvent(mouse,new MouseState{delta=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*120});
            }

            IEnumerable VibeReel()
            {
                int previous=Time.captureFramerate;
                Time.captureFramerate=24;
                try
                {
                    int frame=0;
                    void Record()=>c.visual.SavePhoto(System.IO.Path.Combine(path,$"social-{frame++:D4}.png"));
                    Stand(new V(0,0,-5),178,8);
                    yield return wait;
                    for(int i=1;i<=6;i++)
                    {
                        Press(Key.G);
                        yield return null;
                        PointWheel(i);
                        for(int k=0;k<(i==1?28:10);k++){yield return null;Record();}
                        Press();
                        for(int k=0;k<(i<=4?29:i==5?54:89);k++)
                        {
                            if(i==3&&k==19)Press(Key.W);
                            yield return null;
                            Check(p.Emote==i,"clip "+i);
                            Record();
                        }
                        if(i==3){Press();yield return wait;}
                        if(i<6){Act(Requests.PerformEmote(0));yield return null;}
                        if(i==6)
                        {
                            Press(Key.W);
                            for(int k=0;k<13;k++){yield return null;Record();}
                            Check(p.Emote==0,"clip step");
                            Press();
                        }
                    }
                    Stand(new V(0,0,-5));
                    w.CapyClock=GameRules.Current.World.CapyFirst;
                    yield return null;yield return null;
                    w.CapyClock=GameRules.Current.World.CapyFlight-3.5f;
                    var at=w.CapySpot;
                    var dir=-at.normalized;
                    Stand(at+dir*3.8f,Quaternion.LookRotation(-dir).eulerAngles.y,10);
                    yield return null;
                    for(int i=0;i<142;i++)
                    {
                        yield return null;
                        ui.hud.gameObject.SetActive(false);
                        if(ui.toast)ui.toast.gameObject.SetActive(false);
                        c.art.HideHands=true;
                        var aim=GameObject.Find("Capybara express").transform.position+V.up*.61f;
                        var eye=aim+Quaternion.Euler(0,Mathf.Lerp(-18,14,i/141f),0)*dir*Mathf.Lerp(4.7f,3.21f,i/141f)+V.up*Mathf.Lerp(-.21f,.55f,i/141f);
                        c.cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                        c.cam.fieldOfView=43;
                        if(i>0)Record();
                    }
                    var clip=GameObject.Find("Floating radio").GetComponent<AudioSource>().clip;
                    var data=new float[clip.samples];
                    Check(clip.GetData(data,0),"radio data");
                    var raw=new byte[data.Length*4];
                    System.Buffer.BlockCopy(data,0,raw,0,raw.Length);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(path,"radio.f32"),raw);
                    Debug.Log("VIBE REVIEW frames "+frame);
                }
                finally{Time.captureFramerate=previous;}
            }

            internal IEnumerator Vibe()
            {
                Start();
                w.Day=WorldSeasons.DaysPerSeason*2+1;
                if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-vibe-clip")>=0)
                {
                    foreach(var step in VibeReel())yield return step;
                    c.End(false);yield return null;yield break;
                }
                Stand(new V(0,0,-5),178,8);
                yield return wait;
                Press(Key.G);yield return null;yield return null;
                Check(c.wheelOpen&&c.wheelChoice==0,"idle wheel");
                Shot("01-rest");
                Press(Key.G,Key.Escape);yield return null;Press();yield return wait;
                Check(!c.wheelOpen&&!ui.Blocked&&p.Emote==0,"cancel without pause");
                for(int i=1;i<=6;i++)
                {
                    Stand(new V(0,0,-5),178,8);
                    yield return wait;
                    Press(Key.G);yield return null;yield return null;
                    PointWheel(i);yield return null;yield return null;
                    Check(c.wheelOpen&&c.wheelChoice==i,"wheel choice "+i+" got "+c.wheelChoice+" "+c.wheelVector);
                    if(i==1||i==5)Shot("02-wheel"+i);
                    Press();yield return wait;
                    Check(!c.wheelOpen&&p.Emote==i,"release "+i+" got "+p.Emote);
                    Shot("03-pose"+i);
                    yield return wait;
                    Shot("04-pose"+i);
                    var before=p.Pos;
                    Press(Key.W);yield return wait;
                    Check((before-p.Pos).sqrMagnitude>.01f&&p.Emote==(i>4?0:i),"move "+i);
                    if(i==3||i==6)Shot("05-step"+i);
                    Press();yield return wait;
                    if(i<=4)Act(Requests.PerformEmote(0));
                }
                Stand(new V(0,0,-5),178,8);
                yield return wait;
                Press(Key.G,Key.W);yield return null;yield return null;
                PointWheel(4);yield return null;
                Press(Key.W);yield return wait;
                Check(p.Emote==4&&p.Pos.z<-5.05f,"gesture selected while walking");
                Press(Key.G);yield return null;Press();yield return wait;
                Check(p.Emote==0,"tap to finish");
                Press(Key.G,Key.W);yield return null;yield return null;
                PointWheel(5);yield return null;
                Press(Key.W);yield return wait;
                Check(p.Emote==0,"cannot start moving dance");
                Press();yield return wait;
                Pad(GamepadButton.East);yield return null;yield return null;
                InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=new Vector2(.85f,.5f)}.WithButton(GamepadButton.East));
                yield return null;yield return null;
                Check(c.wheelChoice==2,"stick select");
                Shot("06-pad");
                PadUp();yield return wait;
                Check(p.Emote==2,"release stick and button");
                yield return new WaitForSecondsRealtime(GameRules.Current.World.GestureSeconds);
                Check(!CrewEmotes.Playing(p)&&!GameObject.Find("Foreman"),"timeout and cleanup");
                Stand(new V(0,0,-5));
                w.CapyClock=GameRules.Current.World.CapyFirst;
                yield return wait;
                var guests=GameObject.Find("Capybara express");
                Check(guests&&CapyVisits.Visiting(w),"arrival");
                var at=w.CapySpot;
                var dir=-at.normalized;
                w.CapyClock=GameRules.Current.World.CapyFlight*.53f;yield return null;yield return null;
                Panorama("07-fly",guests.transform.position+dir*4+V.up*.22f,guests.transform.position+V.up*.62f,48);
                w.CapyClock=GameRules.Current.World.CapyFlight+2;yield return wait;
                var head=guests.transform.Find("Sky tube/Guest/Head");
                var orientation=head.rotation;
                Panorama("08-guests",at+dir*3.55f+V.up*1.44f,at+V.up*.795f,43);
                yield return wait;
                Check(Quaternion.Angle(head.rotation,orientation)>1,"bobbing");
                var eye=at+dir*3.8f;
                Stand(eye,Quaternion.LookRotation(-dir).eulerAngles.y,12);
                yield return wait;Shot("09-field");
                var audio=GameObject.Find("Floating radio").GetComponent<AudioSource>();
                Check(audio.loop&&audio.isPlaying&&(c.Music==0||audio.volume>0),"nearby tune");
                c.sound.Volume(0,c.Effects);
                Check(audio.volume==0,"muted tune");
                c.sound.Volume(c.Music,c.Effects);
                w.CapyClock=CapyVisits.Length-3;yield return wait;
                Check(guests.transform.position.y>3,"ascent");
                w.CapyClock=CapyVisits.Length;yield return wait;
                yield return wait;
                Check(!guests.activeInHierarchy&&!audio.isPlaying,"depart");
                w.CapyClock=GameRules.Current.World.CapyFirst;yield return wait;
                Check(guests==GameObject.Find("Capybara express"),"reuse");
                c.End(false);yield return null;
                Check(!guests,"dispose");
            }
        }
    }
}
#endif
