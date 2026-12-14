using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class CrewController
    {
        readonly FarmClient client;
        internal CrewController(FarmClient client) => this.client = client;

        internal int seat;
        internal float photoYaw,photoPitch,photoDistance,seatLock;
        public string PhotoFolder=>Path.Combine(Application.persistentDataPath,"Photos");

        internal string BenchAim(WorldState w,Worker p,int bench,float x)
        {
            client.art.HidePreview();
            int first=2*bench-1;
            var sit=new FarmCommand{Action=Verb.Sit,Target=x<CrewActions.Bench(bench).x?first:first+1};
            if(!FarmCommands.Preview(w,p.Id,sit)){
                sit.Target=sit.Target==first?first+1:first;
                var alternate=FarmCommands.Evaluate(w,p.Id,sit);
                if(!alternate.Allowed)return alternate.Hint;
            }
            if(Time.unscaledTime>=seatLock&&(client.Inputs.Pressed(Control.Interact)||client.Inputs.Pressed(Control.Secondary))){
                seatLock=Time.unscaledTime+.32f;
                client.session.Do(sit);
            }
            return "E   Сесть на скамью";
        }
        internal void BenchState(Worker p)
        {
            if(seat==p.Seat)return;
            if(seat>0&&p.Seat>0){seat=p.Seat;return;}
            seat=p.Seat;
            client.walk=client.swing=0;
            client.art.HidePreview();client.art.HideHands=false;
            seatLock=Time.unscaledTime+.29f;
            if(seat!=0){
                client.body.enabled=false;
                photoYaw=seat<=2?180:0;photoPitch=6;photoDistance=3.22f;
            }else if(!p.Flying)client.Teleport(p);
            client.uiRefresh=0;
        }
        float previousContact;
        internal void BenchInput(Worker p,bool play)
        {
            if(!play)return;
            var pusher=p.Bumped!=0?p:BenchSeats.BumpingNeighbour(client.session.World,p);
            float current=pusher?.SlideLeft??0;
            float contact=BenchSeats.BumpDuration*(1-BenchSeats.ContactAt);
            if(previousContact>contact&&current<=contact&&current>0){client.sound.Grab();client.sound.Creak();}
            previousContact=current;
            var look=Application.isFocused?Vector2.ClampMagnitude(client.Inputs.Vector(Control.Look),256)*client.Sensitivity:Vector2.zero;
            photoYaw=Repeat(photoYaw+look.x,360);
            photoPitch=Clamp(photoPitch-look.y,-9,62);
            photoDistance=Clamp(photoDistance-Sign(client.Inputs.Vector(Control.Scroll).y)*(Abs(client.Inputs.Vector(Control.Scroll).y)>.01f?.28f:0),1.56f,6.4f);
            int side=(client.Inputs.Pressed(Control.Right)||client.Inputs.Pressed(Control.SlideRight)?1:0)-
                     (client.Inputs.Pressed(Control.Left)||client.Inputs.Pressed(Control.SlideLeft)?1:0);
            if(side!=0&&Time.unscaledTime>=seatLock&&p.SlideLeft<=0){
                // Follow screen left/right, even if the photo camera orbits behind the bench.
                if(Cos(photoYaw*Deg2Rad)<0)side=-side;
                client.session.Do(new FarmCommand{Action=Verb.Slide,Target=side});
                seatLock=Time.unscaledTime+.18f;
            }
            if(Time.unscaledTime>=seatLock&&(client.Inputs.Pressed(Control.Interact)||client.Inputs.Pressed(Control.Jump))){
                seatLock=Time.unscaledTime+.32f;
                client.session.Do(new FarmCommand{Action=Verb.Sit});
            }
        }
        internal void Photograph()
        {
            client.ui.HudScreen.SetVisible(false);
            try{
                var dir=PhotoFolder;
                var file=DateTime.Now.ToString("'Our Winter Game-'yyyy-MM-dd-HHmmss-fff")+".png";
#if VYSOTA_QA
                if(!string.IsNullOrEmpty(client.output)){
                    dir=client.output;
                    file=client.session.Host?"52-friends.png":"53-guests.png";
                }
#endif
                Directory.CreateDirectory(dir);
                client.visual.SavePhoto(Path.Combine(dir,file));
                client.sound.Click();
                client.ui.Toast("Снимок сохранён   ·   Esc → Фотографии");
            }catch(Exception e){client.ui.Toast("Не удалось сохранить снимок   ·   "+e.Message);}
            finally{client.ui.HudScreen.SetVisible(!client.art.HideHands);}
        }
        public void OpenPhotos()
        {
            try{
                Directory.CreateDirectory(PhotoFolder);
                Application.OpenURL(new Uri(PhotoFolder+Path.DirectorySeparatorChar).AbsoluteUri);
            }catch(Exception e){client.ui.Toast(e.Message);}
        }
        public void Skin(bool fan)
        {
            client.session.Do(new FarmCommand{Action=Verb.Skin,Target=fan?1:0});
#if !VYSOTA_QA
            PlayerPrefs.SetInt("vysota.fan",fan?1:0);
            PlayerPrefs.Save();
#endif
            client.uiRefresh=0;
        }
        internal string CarAim(WorldState w,Worker p,int slot)
        {
            client.art.HidePreview();
            if(w.Cars[slot-1].Auto)return "Автопилот   ·   Дождитесь посадки";
            bool drive=CrewActions.Driver(w,slot)==null,ride=CrewActions.Passenger(w,slot)==null;
            if(!drive&&!ride)return "Жигули №"+slot+"   ·   Оба места заняты";
            if(Time.unscaledTime>=client.FlightControls.flightLock){
                bool board=client.Inputs.Pressed(Control.Interact)||client.Inputs.Pressed(Control.Secondary);
                bool second=client.Inputs.Pressed(Control.AlternateSeat)||(!drive&&ride&&board);
                if(second||client.Inputs.Pressed(Control.Board)||board){
                    client.FlightControls.flightLock=Time.unscaledTime+.35f;
                    client.session.Do(new FarmCommand{Action=second?Verb.Passenger:Verb.Flight,Target=slot});
                }
            }
            return (drive?"F   За руль     ":"")+(ride?"Q   Пассажир     ":"")+"H   Гараж";
        }
    }
}
