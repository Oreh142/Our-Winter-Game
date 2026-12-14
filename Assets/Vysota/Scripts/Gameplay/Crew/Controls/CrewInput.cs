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
        internal CrewController(FarmClient client)
        {
            this.client=client;
            client.Interactions.Register<ParkedCar>(CarActions);
        }

        string CarActions(WorldState w,Worker p,InteractionTarget target,RaycastHit hit)
        {
            int car=target.Id;
            if(car<=0||car>w.Cars.Count)return "";
            if(w.Cars[car-1].Auto)return Loc.Get("Crew.WaitPilot");
            bool driver=CrewActions.Driver(w,car)==null;
            bool passenger=CrewActions.Passenger(w,car)==null;
            if(!driver&&!passenger)return Loc.Get("Crew.NoSeats");
            var input=client.Interactions;
            string hint=driver?input.Offer(w,p,Requests.Flight(car,default),Control.Interact,1):"";
            if(passenger)hint+=(driver?"     ":"")+input.Offer(w,p,Requests.Passenger(car),driver?Control.Secondary:Control.Interact,2);
            return hint;
        }

        public string PhotoFolder=>Path.Combine(Application.persistentDataPath,"Photos");

        internal void Photograph()
        {
            client.ui.HudScreen.SetVisible(false);
            try{
                var dir=PhotoFolder;
                var file=DateTime.Now.ToString("'Our Winter Game-'yyyy-MM-dd-HHmmss-fff")+".png";
                Directory.CreateDirectory(dir);
                client.visual.SavePhoto(Path.Combine(dir,file));
                client.sound.Click();
                client.ui.Toast(Loc.Get("Photo.Saved"));
            }catch(Exception e){client.ui.Toast(Loc.Get("Photo.Failed")+e.Message);}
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
            client.session.Rpc.Skin(fan?1:0);
#if !VYSOTA_QA
            PlayerPrefs.SetInt("vysota.fan",fan?1:0);
            PlayerPrefs.Save();
#endif
            client.uiRefresh=0;
        }
    }
}
