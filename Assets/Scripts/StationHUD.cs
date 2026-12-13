using UnityEngine;
using UnityEngine.UI;
using LitMotion;

namespace Vysota
{
    public sealed partial class StationUI
    {
        Text health,water,day,command,bossName,location,death,flightKeys,flightMeter,focus,selection,capacity,overage,balance,order,goal,packCost,sale;
        Image life,jar,bossHealth,pull,tension,used;
        readonly Text[] items=new Text[5],tags=new Text[8],counters=new Text[3];
        readonly Image[] slots=new Image[5];
        readonly Button[] recipes=new Button[5];
        Button improve,trade;
        readonly Button[] mounts=new Button[2];
        Text alert,rideKey,photoKeys;
        RectTransform crosshair;
        RectTransform strip,prompt,bossPanel,wipe,vitals,manifest,flying,meters;
        float showName;
        readonly Color[] crops={C(0xf3bd51),C(0xff7854),C(0x95dbd9),C(0x86c3e8),C(0xf9e8b1)};
        readonly Tool[] tools={Tool.Bread,Tool.Sickle,Tool.Fertilizer,Tool.Sprinkler,Tool.Beacon};

        public void Hud()
        {
            Remove(ref home);Remove(ref hud);Remove(ref toast);
            hud=Fill(Canvas,"Смена");
            day=Shadow(Label(hud,"",23,14,349,23,15,Paper,true));
            NavigationHud();
            vitals=Rect(hud,"Здоровье и вода",17,39,163,54);
            Icon(vitals,13,0,0,24);Icon(vitals,14,0,22,24);
            Box(vitals,27,8,88,9,Ink);Box(vitals,27,30,88,9,Ink);
            life=Box(vitals,29,10,84,5,C(0xff6540));
            jar=Box(vitals,29,32,84,5,Sky);
            health=Shadow(Label(vitals,"",121,0,45,22,14,Paper,true));
            water=Shadow(Label(vitals,"",121,22,45,22,14,Paper,true));
            manifest=Rect(hud,"Заказ", -19,15,252,36,TR);
            Icon(manifest,16,0,2,29);
            for(int i=0;i<3;i++){
                Icon(manifest,i,34+i*72,3,27);
                counters[i]=Shadow(Label(manifest,"",62+i*72,3,44,27,15,Paper,true));
            }
            bossPanel=Rect(hud,"Цель",0,17,290,48,TC);
            bossName=Shadow(Label(bossPanel,"",0,0,290,24,18,Paper,true,TextAnchor.MiddleCenter));
            Box(bossPanel,0,30,290,10,Ink);
            bossHealth=Box(bossPanel,2,32,286,6,Rust);
            CreateStormHud();
            bossPanel.gameObject.SetActive(false);
            alert=Shadow(Label(hud,"",0,62,760,25,15,Amber,true,TextAnchor.MiddleCenter,TC));
            crosshair=Rect(hud,"Прицел",0,0,7,7,Mid);
            Box(crosshair,0,0,7,7,Ink,Mid);Box(crosshair,0,0,4,4,Paper,Mid);
            photoKeys=Shadow(Label(hud,"A / D   Подвинуться     Мышь   Ракурс     Колесо   Зум     F3   Снимок     F2   Скрыть     E   Встать",0,-24,970,32,16,Paper,true,TextAnchor.MiddleCenter,BC));
            strip=Rect(hud,"Пояс",0,-19,286,52,BC);
            for(int i=0;i<5;i++){
                var t=slots[i]=Box(strip,58*i,0,52,52,Soot);
                Bevel(t.transform,52,52);
                Box(t.transform,1,47,50,3,crops[i]);
                Icon(t.transform,i,7,3,38);
                Shadow(Label(t.transform,(i+1).ToString(),4,2,15,14,11,Paper,true));
                items[i]=Shadow(Label(t.transform,"",12,28,36,19,14,Paper,true,TextAnchor.MiddleRight));
            }
            selection=Shadow(Label(strip,"",0,-35,480,25,15,Paper,true,TextAnchor.MiddleCenter,TC));
            Icon(strip,8,-57,9,32);
            Shadow(Label(strip,"TAB",-65,37,48,15,11,Paper,true,TextAnchor.MiddleCenter));
            rideKey=Shadow(Label(strip,"",298,14,270,23,14,Sky,true));
            overage=Shadow(Label(strip,"",-170,14,110,22,14,Amber,true,TextAnchor.MiddleRight));
            flying=Rect(hud,"Полёт",0,-18,850,100,BC);
            flightKeys=Shadow(Label(flying,"",0,70,850,25,15,Paper,true,TextAnchor.MiddleCenter));
            flightMeter=Shadow(Label(hud,"",23,39,325,26,15,Sky,true));
            meters=Box(flying,562,8,280,44,Soot).rectTransform;
            Bevel(meters,280,44);
            Box(meters,12,9,256,11,Ink);Box(meters,12,26,256,9,Ink);
            pull=Box(meters,12,9,1,11,Sky);tension=Box(meters,12,26,1,9,Amber);
            Box(meters,199,23,2,15,Paper);
            focus=Shadow(Label(hud,"",0,0,1,1,23,Sky,true,TextAnchor.MiddleCenter,Mid));
            prompt=Box(hud,0,77,752,30,C(0x111c20,.72f),Mid).rectTransform;
            command=Shadow(Center(prompt,"",16,Paper,true));
            location=Shadow(Label(hud,"",0,0,1,1,15,Amber,true,TextAnchor.MiddleCenter,Mid));
            for(int i=0;i<tags.Length;i++)
                tags[i]=Shadow(Label(hud,"",0,0,1,1,14,Sky,true,TextAnchor.MiddleCenter,Mid));
            wipe=Fill(hud,"Обморок");
            var overlay=wipe.gameObject.AddComponent<Image>();overlay.color=C(0x280e0b,.84f);overlay.raycastTarget=false;
            death=Center(wipe,"",30,Paper,true);
            wipe.gameObject.SetActive(false);
            Fade(hud);
        }
        static Text Shadow(Text label)
        {
            var shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectDistance=new Vector2(1,-2);shadow.effectColor=C(0x0d1113,.98f);return label;
        }
        public void Pulse(int index)
        {
            if(index<0||index>=slots.Length||!slots[index])return;
            showName=Time.unscaledTime+1.52f;
            var t=slots[index].rectTransform;
            LMotion.Create(1.12f,1f,.19f).WithEase(Ease.OutCubic).Bind(f=>{if(t)t.localScale=Vector3.one*f;});
        }
        static void Active(Component c,bool show){if(c.gameObject.activeSelf!=show)c.gameObject.SetActive(show);}
        public void Refresh(WorldState w,Worker p,string hint)
        {
            string time=w.Time<65?"РАССВЕТ":w.Phase==Phase.Day?"ДЕНЬ":w.Phase==Phase.Sunset?"ЗАКАТ":"НОЧЬ";
            day.text=$"{Farm.SeasonName(w)} {Farm.SeasonDay(w)}   {time}  {w.Day:00}   {Mathf.FloorToInt(w.Time/60):00}:{Mathf.FloorToInt(w.Time%60):00}";
            bool sitting=p.Seat!=0,rail=p.RailSeat!=0,foot=!p.Flying&&!sitting&&!rail&&!p.Tractor&&!Farm.Guided(p);
            Active(photoKeys,sitting);Active(day,!sitting&&!rail);Active(crosshair,!sitting&&!rail&&!p.Tractor&&!Farm.Guided(p));
            string signal=Farm.Alert(w);
            alert.text=rail?"":signal;
            alert.color=Farm.Incoming(w)||w.Incursion>0?C(0xffae63):Paper;
            Active(vitals,foot);Active(manifest,foot&&signal.Length==0);Active(strip,foot);Active(flying,p.Flying||p.Tractor);Active(flightMeter,p.Flying||p.Tractor);
            if(foot){
                rideKey.text=w.Tamed!=0?"G   "+(Farm.Favourite(w,p)==MountKind.Whale?"Китолёт":"Искра"):"";
                health.text=p.Hp.ToString();water.text=p.Water.ToString();
                life.rectTransform.sizeDelta=new Vector2(p.Hp*.84f,5);
                jar.rectTransform.sizeDelta=new Vector2(p.Water*84f/Farm.WaterCapacity,5);
                int n=(int)game.Selected;
                for(int i=0;i<5;i++){
                    if(i<3){
                        int need=Farm.Required(w,(Tool)i);
                        counters[i].text=need>0?w.Harvest[i]+"/"+need:"–";
                        counters[i].color=need>0&&w.Harvest[i]>=need?Sky:Paper;
                        items[i].text=w.Seeds[i].ToString();
                    }
                    else items[i].text=(i==3?w.Workshop.Sprinklers:w.Workshop.Beacons).ToString();
                    slots[i].color=n==i?C(0xaa5429):Soot;
                    slots[i].rectTransform.anchoredPosition=new Vector2(i*58,n==i?7:0);
                }
                selection.text=Time.unscaledTime<showName?Farm.Name(game.Selected)+((game.Selected is Tool.Sprinkler or Tool.Beacon)&&Farm.MachineStock(w,game.Selected)==0?"   Tab   Станки":""):"";
                overage.text=Farm.PackUsed(w)>=Farm.PackCapacity(w)?"Полон":"";
            }else if(p.Tractor){
                var t=w.Tractor;
                flightMeter.text="Трактор    "+Mathf.RoundToInt(game.TractorSpeed*3.6f)+" км/ч";
                flightKeys.text="Очки   "+t.Score+"      Рекорд   "+t.Best+"      Q + A/D   Винт      Q + Shift   Сальто";
                Active(meters,false);
            }else if(p.Flying){
                bool landed=Farm.Grounded(p);
                bool riding=Farm.Riding(p);
                string role=riding?(p.Ride==MountKind.Whale?"Китолёт":"Искра"):
                    (p.Passenger?"Пассажир":"Пилот")+"  №"+p.Car;
                flightMeter.text=$"{p.Pos.y:0} м   {game.AirSpeed*3.6f:0} км/ч   {role}";
                string exit=landed?(riding?"G   Слезть":"F   Выйти"):riding?(w.Phase==Phase.Night?"ЛКМ   Удочка":""):"X   Выпрыгнуть";
                flightKeys.text=p.Hook!=0?"ПКМ   Смотать леску":
                    p.Passenger?("Мышь   Обзор     ЛКМ   Рыбалка     "+exit):
                    landed&&!riding?"W / S   Ход     A / D   Руль     Ctrl   Тормоз     Пробел   Взлёт     "+exit:
                    (game.ShowFlightKeys||landed?"WASD   Полёт     Shift   Газ     Пробел / Ctrl   Высота     "+exit:"Ctrl   Снизиться     "+exit);
                Active(meters,p.Hook!=0&&p.Bite<=0);
                pull.rectTransform.sizeDelta=new Vector2(256*p.Pull,11);
                tension.rectTransform.sizeDelta=new Vector2(256*p.Tension,9);
                tension.color=p.Tension>.73f?C(0xff4b27):Amber;
            }
            if(p.Tractor){prompt.anchoredPosition=new Vector2(0,-Canvas.rect.height*.5f+72);}
            else prompt.anchoredPosition=new Vector2(0,-77);
            if(command.text!=hint){
                command.text=hint;
                prompt.sizeDelta=new Vector2(Mathf.Clamp(command.preferredWidth+28,85,1160),30);
            }
            command.color=p.Tension>.73f?C(0xff7343):Paper;
            Active(prompt,!string.IsNullOrEmpty(hint));
            if(page==Page.Garage&&count)GarageStatus(w,p);
            if(page==Page.Recipes&&capacity)UpdateBag(w,p);
            var boss=w.Beasts.Find(b=>Farm.Boss(b.Kind));
            Active(bossPanel,boss!=null&&foot);
            if(boss!=null){
                bossName.text=Farm.Name(boss.Kind).ToUpperInvariant()+"   "+boss.Hp;
                bossHealth.rectTransform.sizeDelta=new Vector2(286f*boss.Hp/boss.MaxHp,6);
                StormHud(boss);
            }
            Active(wipe,p.Hp<=0);
            if(p.Hp<=0)death.text="ВОЗВРАЩЕНИЕ НА ПОЛЕ     "+Mathf.CeilToInt(p.Respawn);
        }
        void Pin(Text tag,Vector3 world,string text)
        {
            Vector3 uv=game.View.WorldToViewportPoint(world);
            bool show=uv.z>1.9f&&uv.x>.075f&&uv.x<.925f&&uv.y>.16f&&uv.y<.86f;
            Active(tag,show);
            if(!show)return;
            tag.text=text;
            tag.rectTransform.anchoredPosition=Vector2.Scale(new Vector2(uv.x-.5f,uv.y-.5f),Canvas.rect.size);
        }
        public void Animate(WorldState w,Worker p)
        {
            if(!hud)return;
            UpdateNavigation(w,p);
            if(p.Seat!=0||p.RailSeat!=0||p.Tractor||Farm.Guided(p)){
                Active(location,false);Active(focus,false);
                foreach(var tag in tags)Active(tag,false);
                return;
            }
            bool depot=Farm.CanDispatch(w);
            int slot=!p.Flying&&w.Phase!=Phase.Day?FarmGame.NearbyCar(w,p,1000):0;
            int region=Farm.IslandAt(p.Pos);
            if(!p.Flying&&(depot||p.Water==0)&&game.Destination<0)
                Pin(location,(depot?Farm.Depot:Farm.IslandWell(Mathf.Max(region,0)))+Vector3.up*(depot?2.35f:2.93f),depot?"ПОЧТА":"КОЛОДЕЦ");
            else if(slot!=0&&game.Destination<0&&Vector3.Distance(p.Pos,w.Cars[slot-1].Pos)>4.35f)
                Pin(location,w.Cars[slot-1].Pos+Vector3.up*2.5f,"ЖИГУЛИ №"+slot);
            else Active(location,false);
            if(p.Flying&&p.Hook==0&&game.FocusFish>0)Pin(focus,Farm.FishAt(w,game.FocusFish),"[     ]");
            else Active(focus,false);
            int n=0;
            foreach(var other in w.Workers)
                if(other.Id!=p.Id&&other.FallTime==0&&other.Hp>0&&n<tags.Length&&!(p.Car!=0&&other.Car==p.Car)&&(!other.Passenger||Farm.Driver(w,other.Car)==null))
                    Pin(tags[n++],other.Pos+Vector3.up*(Farm.Riding(other)?4.22f:other.Flying?2.52f:1.96f),other.Name);
            for(;n<tags.Length;n++)Active(tags[n],false);
        }
        public void SetVisible(bool show)
        {
            if(hud)Active(hud,show&&page==Page.None);
            if(!show&&toast)Active(toast,false);
        }
        public void ToggleCraft()
        {
            if(page==Page.Recipes||page==Page.Garage||page==Page.Workshop)game.Resume();
            else if(page==Page.None)Recipes();
        }
        void Recipes()
        {
            var tr=Sheet(Page.Recipes,"РЮКЗАК",622,1048);
            capacity=Label(tr,"",206,24,106,40,20,Sky,true);
            Box(tr,315,39,184,11,Ink);used=Box(tr,315,39,1,11,Sky);
            ButtonAt(tr,"H   ГАРАЖ",517,26,103,38,Garage,false,14);
            ButtonAt(tr,"B   ЗАГОНЫ",626,26,116,38,ToggleHatchery,false,14);
            Icon(tr,15,752,27,32);balance=Label(tr,"",795,24,169,40,19,Amber,true);

            BuildPack(tr);
            Icon(tr,8,35,344,36);
            packCost=Label(tr,"",83,344,433,37,16,Amber);
            improve=ButtonAt(tr,"",34,389,234,48,()=>game.Craft(Tool.Pack),true,15).GetComponent<Button>();
            trade=ButtonAt(tr,"",280,389,234,48,game.Sell,false,14).GetComponent<Button>();
            sale=trade.GetComponentInChildren<Text>();
            Box(tr,535,98,1,338,C(0x53665e));
            Label(tr,"СНАРЯЖЕНИЕ",560,94,210,26,16,Paper,true);
            ButtonAt(tr,"СТАНКИ",835,85,179,36,ToggleWorkshop,true,15);
            string[] desc={"+45 ОЗ","+9 урона","4 посева",$"Радиус {Farm.Irrigation(game.Play.World):0.#} м",$"Радиус {Farm.BeaconRange(game.Play.World):0.#} м"};
            for(int i=0;i<5;i++){
                int y=128+64*i;Tool t=tools[i];
                if(i>0)Box(tr,560,y-6,454,1,C(0x3a4947));
                Icon(tr,(int)t,560,y+4,44);
                Label(tr,Farm.Name(t),618,y,121,28,17,Paper,true);
                Label(tr,desc[i],759,y,127,28,14,Sky);
                var need=Label(tr,Farm.Cost(t),618,y+25,277,25,14,Amber);
                if(i>=3)assembled[i-3]=need;
                recipes[i]=ButtonAt(tr,i<3?"СОЗДАТЬ":"ВЫБРАТЬ",903,y+4,111,43,()=>{
                    if(t>=Tool.Bread)game.Craft(t);else{game.Select(t);game.Resume();}
                },i<3,13).GetComponent<Button>();
            }
            Box(tr,34,453,980,1,C(0x607067));
            for(int i=0;i<2;i++){
                MountKind kind=(MountKind)(i+1);
                var choice=ButtonAt(tr,"",i==0?34:560,469,i==0?480:454,48,
                    ()=>game.Companion(kind,!Farm.Tamed(game.Play.World,kind)),false,16);
                mounts[i]=choice.GetComponent<Button>();
                Icon(choice,11+i,14,5,38);
            }
            Box(tr,34,533,980,1,C(0x607067));
            order=Label(tr,"",34,543,980,30,17,Paper,true);
            goal=Label(tr,"",34,573,980,26,16,Muted);
            packGhost.SetAsLastSibling();
            UpdateBag(game.Play.World,game.Play.Me);
        }
        static void EnableRecipe(Button button,bool enable)
        {
            button.interactable=enable;
            button.GetComponentInChildren<Text>().color=enable?Paper:C(0xbac1ae);
        }
        readonly Text[] assembled=new Text[2];
        void UpdateBag(WorldState w,Worker p)
        {
            int space=Farm.PackCapacity(w),load=Farm.PackUsed(w);
            capacity.text=load+" / "+space;
            used.rectTransform.sizeDelta=new Vector2(184f*Mathf.Clamp01((float)load/space),10);
            used.color=load>=space?Rust:Sky;
            balance.text=w.Money+" руб.";
            DrawPack(w);
            packCost.text=Farm.PackCost(w);
            improve.GetComponentInChildren<Text>().text=w.PackLevel>=Farm.MaxPack?"ОБЪЁМ МАКСИМАЛЕН":
                "СШИТЬ НА "+(w.PackLevel==0?48:72)+" МЕСТ";
            EnableRecipe(improve,Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.Craft,Tool=Tool.Pack}));
            sale.text="ПРОДАТЬ ИЗЛИШКИ\n+"+Farm.PackSale(w)+" руб.";
            EnableRecipe(trade,Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.Sell}));
            for(int i=0;i<3;i++)EnableRecipe(recipes[i],Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.Craft,Tool=tools[i]}));
            for(int i=0;i<2;i++){
                int available=i==0?w.Workshop.Sprinklers:w.Workshop.Beacons;
                assembled[i].text="Сборочный стол   ·   Готово  "+available;
                EnableRecipe(recipes[i+3],available>0&&!p.Flying);
            }
            for(int i=0;i<2;i++){
                var kind=(MountKind)(i+1);
                bool trained=Farm.Tamed(w,kind);
                var verb=trained?Verb.Mount:Verb.Tame;
                mounts[i].GetComponentInChildren<Text>().text=(i==0?"ИСКРА":"КИТОЛЁТ")+(trained?"   /   ОСЕДЛАТЬ":"   /   ПРИРУЧИТЬ ×1");
                EnableRecipe(mounts[i],Farm.Preview(w,p.Id,new FarmCommand{Action=verb,Target=i+1}));
            }
            order.text=$"Рейс {w.Orders+1:00}    {Farm.Order(w)}";
            goal.text=p.Flying?"Приземлитесь и нажмите F для выхода":Farm.Goal(w);
        }
    }
}
