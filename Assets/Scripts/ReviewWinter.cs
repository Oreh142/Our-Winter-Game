#if VYSOTA_QA
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        Transform FanBlades(){
            foreach(var part in scenery.GetComponentsInChildren<Transform>())
                if(part.name=="Лопасти"&&part.parent&&part.parent.name.Contains("Ветерок"))return part;
            return null;
        }
        IEnumerator SeatTest(bool host){
            yield return new WaitForSecondsRealtime(.5f);
            Begin(Mode.Socket,host,false,"127.0.0.1:37486");
            if(host){
                var farm=session.World;
                farm.Time=54;farm.Money=2500;farm.Tamed=1;farm.SmallFish=2;
                farm.Wood=9;farm.Iron=6;
                StandAt(new Vector3(0,0,5),0);
                session.Do(new FarmCommand{Action=Verb.BuildPen,Target=1,Point=new Vector3(0,0,9)});
                session.Do(new FarmCommand{Action=Verb.Stock,Target=1});
                session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=1});
                session.Do(new FarmCommand{Action=Verb.Recall,Count=1,Target=1});
                session.Do(CarParts.Command(1,CarParts.Paint,1));
                Skin(true);
            }
            yield return Until(()=>session.Me!=null&&session.World.Workers.Count==2,"seat connect");
            if(!host)Skin(false);
            var initial=session.World;
            bool sync=initial.Cars[0].Style.Current(CarParts.Paint)==1&&initial.Cars[0].BaseIsland==1&&
                initial.Nursery.Pens.Count==1&&Farm.CountPets(initial,MountKind.Spark)==2;
            Debug.Log($"QA shared tuning, pens, lot={sync}");
            if(!sync){Application.Quit(40);yield break;}
            StandAt(Farm.Bench(1)+new Vector3(host?-.56f:.56f,0,2.25f),180,25);
            yield return new WaitForSecondsRealtime(.57f);
            yield return Tap(Key.E);
            yield return Until(()=>session.World.Workers[0].Seat==1&&session.World.Workers[1].Seat==2,"two friends");
            if(host){
                yield return new WaitForSecondsRealtime(1.1f);
                session.Do(new FarmCommand{Action=Verb.Voice,Target=1});
                yield return new WaitForSecondsRealtime(.38f);
                yield return Tap(Key.A);
            }
            yield return Until(()=>session.World.Workers[0].Speaking&&session.World.Workers[0].SlideLeft>0,"push");
            var rotor=FanBlades();
            if(!rotor){Debug.LogError("QA no fan");Application.Quit(41);yield break;}
            float angle=rotor.localEulerAngles.z;
            yield return Until(()=>session.World.Workers[0].SlideLeft<Farm.BumpDuration*(1-Farm.ContactAt),"lean");
            if(host)yield return Snap("110-push",.02f);
            bool running=Mathf.Abs(Mathf.DeltaAngle(angle,rotor.localEulerAngles.z))>3;
            yield return Until(()=>session.World.Workers[0].SlideLeft<.65f,"reaction");
            bool reaction=false;
            foreach(var part in scenery.GetComponentsInChildren<Transform>())
                if(part.name=="Недовольство"&&part.localScale.x>.2f)reaction=true;
            if(host)yield return Snap("133-protest",.02f);
            yield return Until(()=>session.World.Workers[0].SlideLeft==0,"return");
            bool fixedSeats=session.World.Workers[0].Seat==1&&session.World.Workers[1].Seat==2;
            if(host)session.Do(new FarmCommand{Action=Verb.Voice,Target=0});
            yield return Until(()=>!session.World.Workers[0].Speaking,"stop voice");
            yield return null;
            float stopped=rotor.localEulerAngles.z;
            yield return new WaitForSecondsRealtime(.41f);
            bool still=Mathf.Abs(Mathf.DeltaAngle(stopped,rotor.localEulerAngles.z))<.01f;
            if(!host){
                yield return Snap("111-friends",.18f);
                yield return Tap(Key.E);
            }else{
                yield return Until(()=>session.World.Workers[1].Seat==0,"friend stood up");
                yield return Tap(Key.A);
                yield return Until(()=>session.Me.Seat==2&&session.Me.SlideLeft<.47f,"slide");
                yield return Snap("112-shuffle",.01f);
            }
            yield return Until(()=>session.World.Workers[0].Seat==2&&session.World.Workers[0].SlideLeft<=0,"swap complete");
            Debug.Log($"QA seat fixed={fixedSeats} protest={reaction} running={running} silent={still} newSeat={session.World.Workers[0].Seat}");
            yield return new WaitForSecondsRealtime(host?1.5f:.4f);
            End(false);Application.Quit(fixedSeats&&reaction&&running&&still?0:42);
        }

        IEnumerator ParkingTest(){
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            var w=session.World;
            var p=session.Me;
            w.Money=2500;w.Time=35;
            Farm.Join(w,42,"Водитель");
            session.Do(new FarmCommand{Action=Verb.BuyCar});
            session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=2});
            session.Do(CarParts.Command(1,CarParts.Paint,2));
            session.Do(CarParts.Command(2,CarParts.Paint,4));
            yield return new WaitForSecondsRealtime(.45f);
            yield return Tap(Key.H);
            yield return new WaitForSecondsRealtime(.38f);
            void Press(string name,int index=0){
                foreach(var button in ui.Canvas.GetComponentsInChildren<Button>()){
                    if(button.GetComponentInChildren<Text>()?.text==name&&index--==0){button.onClick.Invoke();return;}
                }
                Debug.LogError("QA no button "+name);
            }
            Press(">");Press("ПЕРЕГНАТЬ",0);Press("ПЕРЕГНАТЬ",1);
            yield return Snap("113-lot",.46f);
            yield return Tap(Key.H);
            yield return Until(()=>w.Cars[0].BaseIsland==2&&w.Cars[1].BaseIsland==2,"garage island");
            art.HideHands=true;
            StandAt(Farm.IslandPad(2)+Vector3.back*8.25f,0,5);
            yield return Snap("114-parking",.57f);
            bool ok=w.Cars[0].Pos==Farm.IslandParking(2,0)&&w.Cars[1].Pos==Farm.IslandParking(2,1);
            Debug.Log("QA garage two bays="+ok);
            End(false);Application.Quit(ok?0:43);
        }

        IEnumerator BenchFilm(){
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;Begin(Mode.Solo,true,false);
            var w=session.World;var p=session.Me;
            w.Time=46;
            Skin(true);
            StandAt(Farm.Bench(1)+new Vector3(-.56f,0,2.25f),180,25);
            yield return new WaitForSecondsRealtime(.5f);
            yield return Tap(Key.E);
            var q=Farm.Join(w,51,"Механик");
            q.Pos=Farm.Bench(1);
            Farm.Apply(w,q.Id,new FarmCommand{Action=Verb.Sit,Target=2});
            yield return new WaitForSecondsRealtime(.68f);
            art.HideHands=true;
            Time.captureDeltaTime=1f/30;
            RenderForTest();
            var rgb=new Texture2D(copy.width,copy.height,TextureFormat.RGB24,false);
            // Exercise the same local detector as the live microphone without opening any audio device.
            var gate=new SpeechGate();var voiced=new float[500];var quiet=new float[500];
            for(int i=0;i<voiced.Length;i++)voiced[i]=.07f*Mathf.Sin(i*.0864f)+.03f*Mathf.Sin(i*.34f);
            bool seen=false;
            using(var stream=File.Create(Path.Combine(output,"bench.rgb"))){
                for(int f=0;f<264;f++){
                    bool active=gate.Process(f>=28&&f<68||f>=103&&f<137||f>=174&&f<217?voiced:quiet,1,16000);
                    if(p.Speaking!=active)session.Do(new FarmCommand{Action=Verb.Voice,Target=active?1:0});
                    if(f==39||f==160)Hold(Key.A);
                    if(f==96)Hold(Key.D);
                    if(f==195)Hold(Key.D);
                    if(f==41||f==98||f==162||f==197)Hold();
                    if(f==86)Farm.Apply(w,q.Id,new FarmCommand{Action=Verb.Slide,Target=-1});
                    if(f==133)Farm.Apply(w,q.Id,new FarmCommand{Action=Verb.Sit});
                    if(f==134)q.Yaw=132;
                    if(f>133&&f<156)q.Pos+=new Vector3(.12f,0,-.06f);
                    if(f==156)Farm.Leave(w,q.Id);
                    yield return null;
                    if(p.SlideLeft>0&&p.SlideFrom==p.Seat)seen=true;
                    RenderForTest();
                    RenderTexture.active=copy;
                    rgb.ReadPixels(new Rect(0,0,copy.width,copy.height),0,0,false);RenderTexture.active=null;
                    var data=rgb.GetRawTextureData();stream.Write(data,0,data.Length);
                }
            }
            Time.captureDeltaTime=0;Destroy(rgb);
            bool ok=seen&&p.Seat==1&&!p.Speaking;
            Debug.Log("QA bench film="+ok);
            End(false);Application.Quit(ok?0:44);
        }
    }
}
#endif
