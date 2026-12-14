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
        int lot;
        public void ToggleGarage()
        {
            if(owner.page==StationUI.Page.Garage||owner.page==StationUI.Page.Tuning)owner.game.Resume();
            else if(owner.page==StationUI.Page.None||owner.page==StationUI.Page.Pause||owner.page==StationUI.Page.Recipes)Garage();
        }
        void CycleLot(int dir){
            var w=owner.game.Play.World;
            for(int j=0;j<=IslandPlots.IslandCount;j++){
                lot=(lot+dir+IslandPlots.IslandCount+1)%(IslandPlots.IslandCount+1);
                if(IslandPlots.Owned(w,lot))break;
            }
            GarageStatus(w,owner.game.Play.Me);
        }
        internal void Garage()
        {
            owner.Sheet(StationUI.Page.Garage,"ГАРАЖ");
            identity=((GarageView)owner.view).Identity;
            count=((GarageView)owner.view).Count;
            lot=IslandPlots.IslandAt(owner.game.Play.Me.Pos);
            if(!IslandPlots.Owned(owner.game.Play.World,lot))lot=0;

            owner.BindButton(((GarageView)owner.view).PreviousLot,"<",()=>CycleLot(-1));
            locationName=((GarageView)owner.view).LocationName;
            owner.BindButton(((GarageView)owner.view).NextLot,">",()=>CycleLot(1));

            for(int i=0;i<8;i++){
                int index=i+1;

                StationUI.BindText(((GarageView)owner.view).Numbers[i],index.ToString("00"));
                parking[i]=((GarageView)owner.view).Parking[i];
                tuneCar[i]=owner.BindButton(((GarageView)owner.view).TuneCar[i],"ТЮНИНГ",()=>owner.TuningScreen.OpenTuning(index));
                sendHome[i]=owner.BindButton(((GarageView)owner.view).SendHome[i],"ПЕРЕГНАТЬ",()=>owner.game.Play.Do(new FarmCommand{Action=Verb.Recall,Target=index,Count=(byte)lot}));
            }
            purchase=owner.BindButton(((GarageView)owner.view).Purchase,"КУПИТЬ «ЖИГУЛИ»    /    "+CrewActions.CarPrice+" руб.",()=>owner.game.Play.Do(new FarmCommand{Action=Verb.BuyCar}));
            price=((GarageView)owner.view).Price;
            hood=owner.BindButton(((GarageView)owner.view).Hood,"КАПЮШОН",()=>owner.game.Skin(false));
            fan=owner.BindButton(((GarageView)owner.view).Fan,"ВЕНТИЛЯТОР",()=>owner.game.Skin(true));
            account=((GarageView)owner.view).Account;
            voiceToggle=owner.BindButton(((GarageView)owner.view).VoiceToggle,"",owner.game.ToggleVoice);
            micName=voiceToggle.GetComponentInChildren<Text>();

            GarageStatus(owner.game.Play.World,owner.game.Play.Me);
        }
        internal void GarageStatus(WorldState w,Worker p)
        {
            count.text="Машин "+w.Cars.Count+"    Работников "+w.Workers.Count;
            identity.text="Касса бригады    "+w.Money+" руб.";
            locationName.text=IslandPlots.IslandName(lot);
            for(int i=0;i<8;i++){
                var pilot=CrewActions.Driver(w,i+1);
                var guest=CrewActions.Passenger(w,i+1);
                bool owned=i<w.Cars.Count;
                var c=owned?w.Cars[i]:null;
                bool auto=owned&&c.Auto;
                bool empty=owned&&pilot==null&&guest==null&&!auto;
                var label=parking[i];
                label.color=owned?StationUI.Paper:StationUI.C(0x889792);
                string address=owned?IslandPlots.IslandName(c.BaseIsland):"";
                label.text=!owned?"—":auto?"Автопилот  ·  "+address:
                    empty?IslandPlots.IslandName(IslandPlots.IslandAt(c.Pos))+"   "+Mathf.RoundToInt(Vector3.Distance(c.Pos,p.Pos))+" м":
                    pilot==null?"Ждёт водителя":(CrewActions.Grounded(pilot)?"На земле":"В полёте")+(guest==null?"   1/2":"   2/2");
                HudPresenter.Active(tuneCar[i],owned);
                HudPresenter.Active(sendHome[i],empty);
                if(empty)HudPresenter.EnableRecipe(sendHome[i],w.Tractor.TowCar!=i+1&&
                    !(c.BaseIsland==lot&&(lot==0?Vector3.Distance(c.Pos,CrewActions.Parking(i+1))<.25f:IslandGarages.InParking(c.Pos)&&IslandPlots.IslandAt(c.Pos)==lot)));
            }
            HudPresenter.EnableRecipe(purchase,FarmCommands.Preview(w,p.Id,new FarmCommand{Action=Verb.BuyCar}));
            price.text=w.Cars.Count>=w.Workers.Count?"Лимит покупки — по машине на участника.":
                w.Money<CrewActions.CarPrice?"До покупки не хватает "+(CrewActions.CarPrice-w.Money)+" руб.":"Машина останется у фермы после выхода.";
            HudPresenter.EnableRecipe(hood,p.Fan);HudPresenter.EnableRecipe(fan,!p.Fan);
            account.text=p.Fan?"Вентилятор   ·   "+owner.game.VoiceStatus:"Надет капюшон";
            micName.text=owner.game.VoiceOn?"МИКРОФОН    ВКЛ":"МИКРОФОН    ВЫКЛ";
            micName.color=owner.game.VoiceOn?StationUI.Sky:StationUI.Muted;
        }
    }
}
