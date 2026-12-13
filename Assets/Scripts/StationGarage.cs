using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class StationUI
    {
        readonly Text[] parking=new Text[8];
        readonly Button[] sendHome=new Button[8],tuneCar=new Button[8];
        Button purchase,hood,fan,voiceToggle;
        Text count,price,account,identity,locationName,micName;
        int lot;
        public void ToggleGarage()
        {
            if(page==Page.Garage||page==Page.Tuning)game.Resume();
            else if(page==Page.None||page==Page.Pause||page==Page.Recipes)Garage();
        }
        void CycleLot(int dir){
            var w=game.Play.World;
            for(int j=0;j<=Farm.IslandCount;j++){
                lot=(lot+dir+Farm.IslandCount+1)%(Farm.IslandCount+1);
                if(Farm.Owned(w,lot))break;
            }
            GarageStatus(w,game.Play.Me);
        }
        void Garage()
        {
            var tr=Sheet(Page.Garage,"ГАРАЖ",628,1038);
            identity=Label(tr,"",191,28,343,33,18,Amber,true);
            count=Label(tr,"",531,28,406,33,16,Muted,false,TextAnchor.MiddleRight);
            lot=Farm.IslandAt(game.Play.Me.Pos);
            if(!Farm.Owned(game.Play.World,lot))lot=0;
            Label(tr,"Перегнать на стоянку",34,99,227,33,17,Paper,true);
            ButtonAt(tr,"<",297,95,44,38,()=>CycleLot(-1));
            locationName=Label(tr,"",343,95,254,38,17,Sky,true,TextAnchor.MiddleCenter);
            ButtonAt(tr,">",599,95,44,38,()=>CycleLot(1));
            Box(tr,669,100,1,496,C(0x506363));
            for(int i=0;i<8;i++){
                int index=i+1, y=149+42*i;
                Box(tr,34,y,610,38,C(i%2==0?0x223235:0x1e2c2e));
                Label(tr,index.ToString("00"),47,y,42,38,16,Sky,true);
                parking[i]=Label(tr,"",90,y,279,38,15,Paper);
                tuneCar[i]=ButtonAt(tr,"ТЮНИНГ",379,y+3,111,32,()=>OpenTuning(index),false,14).GetComponent<Button>();
                sendHome[i]=ButtonAt(tr,"ПЕРЕГНАТЬ",496,y+3,141,32,
                    ()=>game.Play.Do(new FarmCommand{Action=Verb.Recall,Target=index,Count=(byte)lot}),false,13).GetComponent<Button>();
            }
            purchase=ButtonAt(tr,"КУПИТЬ «ЖИГУЛИ»    /    "+Farm.CarPrice+" руб.",34,501,610,48,
                ()=>game.Play.Do(new FarmCommand{Action=Verb.BuyCar}),true,17).GetComponent<Button>();
            price=Label(tr,"",34,560,615,33,15,Muted);
            hood=ButtonAt(tr,"КАПЮШОН",699,99,304,44,()=>game.Skin(false)).GetComponent<Button>();
            fan=ButtonAt(tr,"ВЕНТИЛЯТОР",699,153,304,44,()=>game.Skin(true)).GetComponent<Button>();
            account=Label(tr,"",699,201,304,32,15,Sky);
            voiceToggle=ButtonAt(tr,"",699,249,304,44,game.ToggleVoice,false,16).GetComponent<Button>();
            micName=voiceToggle.GetComponentInChildren<Text>();
            Label(tr,"С вентилятором лопасти крутятся,\nпока вы говорите. Звук остаётся\nна этом компьютере.",699,303,309,70,15,Muted);
            Box(tr,699,389,304,1,C(0x506363));
            Label(tr,"F   Водитель      Q   Пассажир\nX   Выпрыгнуть в полёте",699,405,310,61,15,Paper);
            Label(tr,"У каждого купленного участка\nдве стоянки P рядом с буквой H.\nПерегоните свободную машину\nна нужный остров. Туда же\nвернётся автопилот.",699,474,306,112,15,Muted);
            GarageStatus(game.Play.World,game.Play.Me);
        }
        void GarageStatus(WorldState w,Worker p)
        {
            count.text="Машин "+w.Cars.Count+"    Работников "+w.Workers.Count;
            identity.text="Касса бригады    "+w.Money+" руб.";
            locationName.text=Farm.IslandName(lot);
            for(int i=0;i<8;i++){
                var pilot=Farm.Driver(w,i+1);
                var guest=Farm.Passenger(w,i+1);
                bool owned=i<w.Cars.Count;
                var c=owned?w.Cars[i]:null;
                bool auto=owned&&c.Auto;
                bool empty=owned&&pilot==null&&guest==null&&!auto;
                var label=parking[i];
                label.color=owned?Paper:C(0x889792);
                string address=owned?Farm.IslandName(c.BaseIsland):"";
                label.text=!owned?"—":auto?"Автопилот  ·  "+address:
                    empty?Farm.IslandName(Farm.IslandAt(c.Pos))+"   "+Mathf.RoundToInt(Vector3.Distance(c.Pos,p.Pos))+" м":
                    pilot==null?"Ждёт водителя":(Farm.Grounded(pilot)?"На земле":"В полёте")+(guest==null?"   1/2":"   2/2");
                Active(tuneCar[i],owned);
                Active(sendHome[i],empty);
                if(empty)EnableRecipe(sendHome[i],w.Tractor.TowCar!=i+1&&
                    !(c.BaseIsland==lot&&(lot==0?Vector3.Distance(c.Pos,Farm.Parking(i+1))<.25f:Farm.InParking(c.Pos)&&Farm.IslandAt(c.Pos)==lot)));
            }
            EnableRecipe(purchase,Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.BuyCar}));
            price.text=w.Cars.Count>=w.Workers.Count?"Лимит покупки — по машине на участника.":
                w.Money<Farm.CarPrice?"До покупки не хватает "+(Farm.CarPrice-w.Money)+" руб.":"Машина останется у фермы после выхода.";
            EnableRecipe(hood,p.Fan);EnableRecipe(fan,!p.Fan);
            account.text=p.Fan?"Вентилятор   ·   "+game.VoiceStatus:"Надет капюшон";
            micName.text=game.VoiceOn?"МИКРОФОН    ВКЛ":"МИКРОФОН    ВЫКЛ";
            micName.color=game.VoiceOn?Sky:Muted;
        }
    }
}
