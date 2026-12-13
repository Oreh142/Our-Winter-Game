using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        int seat;
        float photoYaw,photoPitch,photoDistance,seatLock;
        public string PhotoFolder=>Path.Combine(Application.persistentDataPath,"Photos");

        string BenchAim(WorldState w,Worker p,int bench,float x,Keyboard k,Mouse m)
        {
            art.HidePreview();
            int first=2*bench-1;
            var sit=new FarmCommand{Action=Verb.Sit,Target=x<Farm.Bench(bench).x?first:first+1};
            if(!Farm.Preview(w,p.Id,sit)){
                sit.Target=sit.Target==first?first+1:first;
                if(!Farm.Preview(w,p.Id,sit))return Farm.Hint(w,p.Id,sit);
            }
            if(Time.unscaledTime>=seatLock&&(k.eKey.wasPressedThisFrame||m.rightButton.wasPressedThisFrame)){
                seatLock=Time.unscaledTime+.32f;
                session.Do(sit);
            }
            return "E   Сесть на скамью";
        }
        void BenchState(Worker p)
        {
            if(seat==p.Seat)return;
            if(seat>0&&p.Seat>0){seat=p.Seat;return;}
            seat=p.Seat;
            walk=swing=0;
            art.HidePreview();art.HideHands=false;
            seatLock=Time.unscaledTime+.29f;
            if(seat!=0){
                body.enabled=false;
                photoYaw=seat<=2?180:0;photoPitch=6;photoDistance=3.22f;
            }else if(!p.Flying)Teleport(p);
            uiRefresh=0;
        }
        float previousContact;
        void BenchInput(Worker p,Keyboard k,Mouse m,bool play)
        {
            if(!play||k==null||m==null)return;
            var pusher=p.Bumped!=0?p:Farm.BumpingNeighbour(session.World,p);
            float current=pusher?.SlideLeft??0;
            float contact=Farm.BumpDuration*(1-Farm.ContactAt);
            if(previousContact>contact&&current<=contact&&current>0){sound.Grab();sound.Creak();}
            previousContact=current;
            var look=Application.isFocused?Vector2.ClampMagnitude(m.delta.ReadValue(),256)*Sensitivity:Vector2.zero;
            photoYaw=Repeat(photoYaw+look.x,360);
            photoPitch=Clamp(photoPitch-look.y,-9,62);
            photoDistance=Clamp(photoDistance-Sign(m.scroll.y.ReadValue())*(Abs(m.scroll.y.ReadValue())>.01f?.28f:0),1.56f,6.4f);
            int side=(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame?1:0)-
                     (k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame?1:0);
            if(side!=0&&Time.unscaledTime>=seatLock&&p.SlideLeft<=0){
                // Follow screen left/right, even if the photo camera orbits behind the bench.
                if(Cos(photoYaw*Deg2Rad)<0)side=-side;
                session.Do(new FarmCommand{Action=Verb.Slide,Target=side});
                seatLock=Time.unscaledTime+.18f;
            }
            if(Time.unscaledTime>=seatLock&&(k.eKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)){
                seatLock=Time.unscaledTime+.32f;
                session.Do(new FarmCommand{Action=Verb.Sit});
            }
        }
        void Photograph()
        {
            ui.SetVisible(false);
            try{
                var dir=PhotoFolder;
                var file=DateTime.Now.ToString("'Our Winter Game-'yyyy-MM-dd-HHmmss-fff")+".png";
#if VYSOTA_QA
                if(!string.IsNullOrEmpty(output)){
                    dir=output;
                    file=session.Host?"52-friends.png":"53-guests.png";
                }
#endif
                Directory.CreateDirectory(dir);
                visual.SavePhoto(Path.Combine(dir,file));
                sound.Click();
                ui.Toast("Снимок сохранён   ·   Esc → Фотографии");
            }catch(Exception e){ui.Toast("Не удалось сохранить снимок   ·   "+e.Message);}
            finally{ui.SetVisible(!art.HideHands);}
        }
        public void OpenPhotos()
        {
            try{
                Directory.CreateDirectory(PhotoFolder);
                Application.OpenURL(new Uri(PhotoFolder+Path.DirectorySeparatorChar).AbsoluteUri);
            }catch(Exception e){ui.Toast(e.Message);}
        }
        public void Skin(bool fan)
        {
            session.Do(new FarmCommand{Action=Verb.Skin,Target=fan?1:0});
#if !VYSOTA_QA
            PlayerPrefs.SetInt("vysota.fan",fan?1:0);
            PlayerPrefs.Save();
#endif
            uiRefresh=0;
        }
        public static int NearbyCar(WorldState w,Worker p,float range=4.35f)
        {
            int closest=0;
            float distance=range*range;
            for(int i=1;i<=w.Cars.Count;i++){
                if(w.Cars[i-1].Auto)continue;
                var pilot=Farm.Driver(w,i);
                if(pilot!=null&&!Farm.Grounded(pilot))continue;
                var pos=pilot?.Pos??w.Cars[i-1].Pos;
                var d=(p.Pos-pos).sqrMagnitude;
                if(d>distance)continue;
                distance=d;closest=i;
            }
            return closest;
        }
        string CarAim(WorldState w,Worker p,int slot,Keyboard k,Mouse m)
        {
            art.HidePreview();
            if(w.Cars[slot-1].Auto)return "Автопилот   ·   Дождитесь посадки";
            bool drive=Farm.Driver(w,slot)==null,ride=Farm.Passenger(w,slot)==null;
            if(!drive&&!ride)return "Жигули №"+slot+"   ·   Оба места заняты";
            if(Time.unscaledTime>=flightLock){
                bool board=k.eKey.wasPressedThisFrame||m.rightButton.wasPressedThisFrame;
                bool second=k.qKey.wasPressedThisFrame||(!drive&&ride&&board);
                if(second||k.fKey.wasPressedThisFrame||board){
                    flightLock=Time.unscaledTime+.35f;
                    session.Do(new FarmCommand{Action=second?Verb.Passenger:Verb.Flight,Target=slot});
                }
            }
            return (drive?"F   За руль     ":"")+(ride?"Q   Пассажир     ":"")+"H   Гараж";
        }
    }
}
