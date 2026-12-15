#if VYSOTA_QA && !UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            internal IEnumerator VacuumFight(bool record)
            {
                Start();
                int old=Time.captureFramerate;
                Time.captureFramerate=24;
                using var track=record?new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(path,"audio.f32"))):null;
                if(record)
                {
                    Check(AudioSettings.speakerMode==AudioSpeakerMode.Stereo&&AudioRenderer.Start(),"capture stereo");
                    Debug.Log("VACUUM REVIEW rate "+AudioSettings.outputSampleRate);
                }
                try
                {
                    w.Day=WorldSeasons.DaysPerSeason+1;
                    var here=new V(-8,0,6.6f);
                    Stand(here,0,6);
                    w.Orders=3;
                    w.Orders=TrainIncursions.NextInfected(w);
                    w.BossOrder=w.Orders-1;
                    w.Dispatch=.25f;
                    int frame=0;
                    void Record()
                    {
                        if(!record)return;
                        c.visual.SavePhoto(System.IO.Path.Combine(path,$"boss-{frame++:D4}.png"));
                        using var pcm=new Unity.Collections.NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame()*2,
                            Unity.Collections.Allocator.Temp);
                        Check(AudioRenderer.Render(pcm),"capture audio");
                        for(int sample=0;sample<pcm.Length;sample++)track.Write(pcm[sample]);
                    }
                    for(int i=0;i<38;i++){yield return null;Record();}
                    var b=w.Beasts.First(x=>x.Kind==BeastKind.Vacuum);
                    w.Beasts.RemoveAll(x=>x!=b);
                    for(int i=0;i<12&&b.Intent!=Intent.Windup;i++)yield return null;
                    Check(b.Intent==Intent.Windup,"no intake");
                    for(int i=0;i<16;i++){yield return null;Record();}
                    Check(p.Pos.z>here.z+.08f,"suction movement");
                    Shot("01-intake");
                    Panorama("02-boss",b.Pos+new V(4.25f,2.72f,-6.5f),b.Pos+V.up*1.12f,35);
                    Panorama("02-cotton",b.Pos+new V(-3.25f,2.3f,-7.16f),b.Pos+V.up*1.09f,34);
                    float fov=c.cam.fieldOfView;
                    void Orbit(V offset,V aim,float lens)
                    {
                        c.art.HideHands=true;
                        c.art.Tick(w,p.Id,0,0);
                        ui.hud.gameObject.SetActive(false);
                        if(ui.toast)ui.toast.gameObject.SetActive(false);
                        c.cam.transform.SetPositionAndRotation(b.Pos+offset,Quaternion.LookRotation(aim-offset));
                        c.cam.fieldOfView=lens;
                        Record();
                        ui.hud.gameObject.SetActive(true);
                        c.art.HideHands=false;
                        c.cam.fieldOfView=fov;
                    }
                    Press(Key.D,Key.LeftShift);
                    for(int i=0;i<36;i++)
                    {
                        if(i==19)Press();
                        yield return null;
                        if(record)Orbit(new V(-4.9f+i*.068f,2.41f,-6.85f-i*.02f),V.up*1.16f,33);
                    }
                    Check(p.Hp==100&&b.Intent==Intent.Recover,"sidestep");
                    Stand(here,0,12);
                    b.Hp=b.MaxHp*2/3;
                    b.Timer=.16f;
                    for(int i=0;i<38;i++){yield return null;Record();}
                    Check(b.Intent==Intent.Windup&&VacuumCombat.Warning(b)==0,"no wave");
                    Shot("03-wave");
                    for(int i=0;i<6;i++){yield return null;Record();}
                    Panorama("04-ring",b.Pos+new V(5,6,-8),b.Pos+V.up*.4f,58);
                    Press(Key.Space);
                    yield return null;Press();Record();
                    for(int i=0;i<7;i++){yield return null;Record();}
                    Check(p.Pos.y>.38f&&p.Hp==100,"jump "+p.Pos+" "+p.Hp);
                    Shot("05-jump");
                    for(int i=0;i<21;i++){yield return null;Record();}
                    Check(p.Hp==100&&b.Intent==Intent.Recover,"clear wave");
                    b.Hp=b.MaxHp/3;
                    b.Timer=.14f;
                    for(int i=0;i<27;i++){yield return null;Record();}
                    Shot("06-spin");
                    for(int i=0;i<102;i++)
                    {
                        yield return null;
                        if(record)Orbit(new V(5-i*.052f,7+i*.029f,-9),V.up*.6f,63);
                        if(i==30)Panorama("07-cyclone",b.Pos+new V(4,9,-10),b.Pos+V.up*.6f,66);
                    }
                    c.art.HideHands=false;
                    Check(VacuumCombat.Overheated(b),"motor cooldown");
                    Stand(b.Pos+V.back*3.25f,0,6);
                    for(int i=0;i<10;i++){yield return null;Record();}
                    Shot("08-stunned");
                    Panorama("09-filter",b.Pos+new V(-4.38f,3.4f,-6.85f),b.Pos+V.up*1.12f,37);
                    p.HoldItem(ItemId.Sickle);
                    for(int i=0;i<32;i++)
                    {
                        yield return null;
                        if(record)Orbit(new V(3+i*.052f,3.3f,-7.4f),V.up*1.1f,35);
                    }
                    b.Hp=1;
                    yield return null;
                    Pointer(Vector2.zero,true);
                    yield return null;Record();
                    Pointer(Vector2.zero,false);
                    for(int i=0;i<24;i++){yield return null;Record();}
                    Check(w.Bosses==1&&!GameObject.Find("Vacuum")&&!GameObject.Find("Airflow"),"fight cleanup");
                    Shot("10-clear");
                    Debug.Log("VACUUM REVIEW frames "+frame);
                }
                finally{if(record)AudioRenderer.Stop();Time.captureFramerate=old;}
                c.End(false);yield return null;
            }
        }
    }
}
#endif
