using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class GaragePresenter
    {
        readonly StationUI owner;
        internal GaragePresenter(StationUI owner) => this.owner = owner;

        readonly Text[] parking=new Text[8];
        readonly Button[] sendHome=new Button[8],tuneCar=new Button[8];
        Button purchase,hood,fan,voiceToggle;
        internal Text count,price,account,identity,locationName,micName;
        public void ToggleGarage()
        {
            if(owner.page==StationUI.Page.Garage||owner.page==StationUI.Page.Tuning)owner.game.Resume();
            else if(owner.page==StationUI.Page.None||owner.page==StationUI.Page.Pause||owner.page==StationUI.Page.Recipes)Garage();
        }
        internal void Garage()
        {
            owner.Sheet(StationUI.Page.Garage,Loc.Get("Garage.Title"));
            var garage=(GarageView)owner.view;
            owner.BindButton(garage.Farm,Loc.Get("TractorShop.OpenFleet"),
                ()=>owner.Office.Open(OfficeTab.Machines,0,(int)owner.game.Play.World.Works.Tool));
            garage.Tip.text=Loc.Get("TractorShop.Here");
            identity=garage.Identity;
            count=((GarageView)owner.view).Count;
            locationName=((GarageView)owner.view).LocationName;

            for(int i=0;i<8;i++){
                int index=i+1;

                StationUI.BindText(((GarageView)owner.view).Numbers[i],index.ToString("00"));
                parking[i]=((GarageView)owner.view).Parking[i];
                tuneCar[i]=owner.BindButton(((GarageView)owner.view).TuneCar[i],Loc.Get("Garage.Tune"),()=>owner.TuningScreen.OpenTuning(index));
                sendHome[i]=owner.BindButton(((GarageView)owner.view).SendHome[i],Loc.Get("Garage.Relocate"),()=>owner.game.Play.Rpc.Recall(index, 0));
            }
            purchase=owner.BindButton(((GarageView)owner.view).Purchase,Loc.Get("Garage.Buy")+CrewActions.CarPrice+Loc.Get("Units.Rubles"),()=>owner.game.Play.Rpc.BuyCar());
            price=((GarageView)owner.view).Price;
            hood=owner.BindButton(((GarageView)owner.view).Hood,Loc.Get("Garage.Hood"),()=>owner.game.Skin(false));
            fan=owner.BindButton(((GarageView)owner.view).Fan,Loc.Get("Garage.Fan"),()=>owner.game.Skin(true));
            account=((GarageView)owner.view).Account;
            voiceToggle=owner.BindButton(((GarageView)owner.view).VoiceToggle,"",owner.game.ToggleVoice);
            micName=voiceToggle.GetComponentInChildren<Text>();

            GarageStatus(owner.game.Play.World,owner.game.Play.Me);
        }
        internal void GarageStatus(WorldState w,Worker p)
        {
            var view=(GarageView)owner.view;
            float height=506-42*(8-Mathf.Clamp(w.Cars.Count,4,8));
            view.Panel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            view.Shadow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height+10);
            count.text=Loc.Get("Garage.Cars")+w.Cars.Count+Loc.Get("Simple.Of")+w.Layout.Bays.Count+Loc.Get("Garage.Workers")+w.Workers.Count;
            identity.text=Loc.Get("Garage.Money")+w.Money+Loc.Get("Units.Rubles");
            locationName.text=IslandPlots.Home;
            for(int i=0;i<8;i++){
                var pilot=CrewActions.Driver(w,i+1);
                var guest=CrewActions.Passenger(w,i+1);
                bool owned=i<w.Cars.Count;
                HudPresenter.Active(((GarageView)owner.view).Lines[i],owned);
                var c=owned?w.Cars[i]:null;
                bool auto=owned&&c.Auto;
                bool empty=owned&&pilot==null&&guest==null&&!auto;
                var label=parking[i];
                label.color=owned?StationUI.Paper:StationUI.C(0x889792);
                string address=owned?IslandPlots.Home:"";
                label.text=!owned?"—":auto?Loc.Get("Garage.Autopilot")+address:
                    empty?(IslandPlots.IslandAt(c.Pos)==0?IslandPlots.Home:Loc.Get("Garage.Sky"))+"   "+Mathf.RoundToInt(Vector3.Distance(c.Pos,p.Pos))+Loc.Get("Units.Metres"):
                    pilot==null?Loc.Get("Garage.WaitDriver"):(CrewActions.Grounded(w,pilot)?Loc.Get("Garage.OnGround"):Loc.Get("Garage.Airborne"))+Loc.Format("Simple.Seats",guest==null?1:2);
                HudPresenter.Active(tuneCar[i],owned);
                HudPresenter.Active(sendHome[i],empty);
                if(empty)HudPresenter.EnableRecipe(sendHome[i],w.Tractor.TowCar!=i+1&&
                    Vector3.Distance(c.Pos,w.Layout.Bays[i].Pos)>=.25f);
            }
            HudPresenter.EnableRecipe(purchase,FarmCommands.Preview(w,p.Id,Requests.BuyCar()));
            price.text=w.Cars.Count>=w.Layout.Bays.Count?Loc.Get("Garage.Full"):w.Cars.Count>=w.Workers.Count?Loc.Get("Garage.Limit"):
                w.Money<CrewActions.CarPrice?Loc.Get("Garage.Short")+(CrewActions.CarPrice-w.Money)+Loc.Get("Units.Rubles"):Loc.Get("Garage.Persistent");
            HudPresenter.EnableRecipe(hood,p.Fan);HudPresenter.EnableRecipe(fan,!p.Fan);
            account.text=p.Fan?Loc.Get("Garage.FanStatus")+owner.game.VoiceStatus:Loc.Get("Garage.HoodOn");
            micName.text=owner.game.VoiceOn?Loc.Get("Garage.MicOn"):Loc.Get("Garage.MicOff");
            micName.color=owner.game.VoiceOn?StationUI.Sky:StationUI.Muted;
        }
    }
}
