using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class StationUI
    {
        readonly Text[] parking=new Text[8];
        readonly Button[] sendHome=new Button[8];
        Button purchase,hood,fan;
        Text count,price,account,identity;
        public void ToggleGarage()
        {
            if(page==Page.Garage)game.Resume();
            else if(page==Page.None||page==Page.Pause||page==Page.Recipes)Garage();
        }
        void Garage()
        {
            var tr=Sheet(Page.Garage,"ГАРАЖ",622,902);
            identity=Label(tr,"",184,28,568,33,17,Sky);
            Label(tr,"АВТОПАРК",34,99,180,32,19,Amber,true);
            count=Label(tr,"",212,100,338,30,16,Paper);
            Box(tr,545,102,1,482,C(0x506363));
            for(int i=0;i<8;i++){
                int index=i+1, y=147+42*i;
                Box(tr,34,y,485,38,C(i%2==0?0x223235:0x1e2c2e));
                Label(tr,index.ToString("00"),47,y,45,38,16,Sky,true);
                parking[i]=Label(tr,"",92,y,270,38,15,Paper);
                sendHome[i]=ButtonAt(tr,"НА СТОЯНКУ",371,y+3,143,32,
                    ()=>game.Play.Do(new FarmCommand{Action=Verb.Recall,Target=index}),false,13).GetComponent<Button>();
            }
            purchase=ButtonAt(tr,"КУПИТЬ «ЖИГУЛИ»    /    "+Farm.CarPrice+" руб.",34,504,485,48,
                ()=>game.Play.Do(new FarmCommand{Action=Verb.BuyCar}),true,17).GetComponent<Button>();
            price=Label(tr,"",34,558,490,33,15,Muted);
            Label(tr,"ОБЛИК",573,99,253,32,19,Amber,true);
            hood=ButtonAt(tr,"КАПЮШОН",573,147,294,46,()=>game.Skin(false)).GetComponent<Button>();
            fan=ButtonAt(tr,"ВЕНТИЛЯТОР",573,201,294,46,()=>game.Skin(true)).GetComponent<Button>();
            account=Label(tr,"",573,252,296,35,15,Sky);
            Box(tr,573,305,294,1,C(0x506363));
            Label(tr,"ЭКИПАЖ",573,326,294,32,19,Amber,true);
            Label(tr,"F    За руль или выйти\nQ    Сесть пассажиром\nWASD    Ехать и рулить",573,364,298,82,16,Paper);
            Label(tr,"Первая машина стоит у поля.\nОстальные — за грядками,\nна южной стоянке.\n\nИз машины можно выйти\nтолько после посадки.",573,453,298,140,15,Muted);
            GarageStatus(game.Play.World,game.Play.Me);
        }
        void GarageStatus(WorldState w,Worker p)
        {
            count.text="Машин "+w.Cars.Count+"    Работников "+w.Workers.Count;
            identity.text="Касса бригады    "+w.Money+" руб.";
            for(int i=0;i<8;i++){
                var pilot=Farm.Driver(w,i+1);
                var guest=Farm.Passenger(w,i+1);
                bool owned=i<w.Cars.Count;
                bool auto=owned&&w.Cars[i].Auto;
                bool empty=owned&&pilot==null&&guest==null&&!auto;
                bool home=empty&&Vector3.Distance(w.Cars[i].Pos,Farm.Parking(i+1))<.25f;
                var label=parking[i];
                label.color=owned?Paper:C(0x889792);
                label.text=!owned?"—":auto?"Автопилот   •   На базу":empty? (home?(i==0?"У поля":"На южной стоянке"):
                    "На острове   "+Mathf.RoundToInt(Vector3.Distance(w.Cars[i].Pos,p.Pos))+" м") :
                    pilot==null?"Ждёт водителя":(Farm.Grounded(pilot)?"На земле":"В полёте")+(guest==null?"   1/2":"   2/2");
                Active(sendHome[i],empty&&!home);
            }
            EnableRecipe(purchase,Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.BuyCar}));
            price.text=w.Cars.Count>=w.Workers.Count?"Лимит покупки — по машине на участника.":
                w.Money<Farm.CarPrice?"До покупки не хватает "+(Farm.CarPrice-w.Money)+" руб.":"Машина останется у фермы после выхода.";
            EnableRecipe(hood,p.Fan);EnableRecipe(fan,!p.Fan);
            account.text=p.Fan?"Надет вентилятор":"Надет капюшон";
        }
    }
}
