using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class StationUI
    {
        static readonly string[] trades={"Полеводство","Рыбалка","Грузовая ветка","Трюки","Заготовка"};
        static readonly string[] gains={"Скорость роста","Скорость вываживания","Оплата заказов","Очки за трюки","Возврат ресурсов"};
        static readonly int[] limits={35,36,50,50,60};
        static readonly int[] palette={0x80aa74,0xe2ad50,0xe46743,0x8ac8cf,0x488760,0xb87c5b,0x53c7b6};
        static readonly string[] tiers={"Поливалка +0,5 м","Поклёвка -0,15 с","Маяк +0,5 м","Серия +0,4 с","Доп. ресурс"};
        readonly Text[] perks=new Text[5],pathLabels=new Text[5],pathNumbers=new Text[5],pathTasks=new Text[5];
        readonly Text[] islandStatus=new Text[7];
        readonly Image[] seals=new Image[7],rungs=new Image[5],taskFill=new Image[5];
        readonly Button[] buyPlots=new Button[7],upgrades=new Button[5];
        Text registry,rank,schoolPoints,xp,route,points,trick,atlasHome,seasonNote;
        static readonly string[] premiums={"за заказ +2 руб.","за 2 ржи +1 руб.","за 2 свёклы +1 руб.","за 2 лунника +1 руб."};
        RectTransform chartCursor;
        Image xpFill,stuntFill;
        int atlasMask=-1,ledgerLevel=-1;
        float ledgerAt;

        void NavigationHud(){
            route=Shadow(Label(hud,"",0,22,490,25,16,Sky,true,TextAnchor.MiddleCenter,TC));
            trick=Shadow(Label(hud,"",0,94,720,42,27,Amber,true,TextAnchor.MiddleCenter,TC));
            stuntFill=Box(hud,0,142,248,4,Amber,TC);
        }
        void UpdateNavigation(WorldState w,Worker p){
            bool stunt=p.Tractor&&w.Tractor.Combo>0;
            Active(trick,stunt);Active(stuntFill,stunt);
            if(stunt){
                var t=w.Tractor;
                trick.text=t.Trick+"     "+t.Combo+"   ×"+t.Multiplier;
                stuntFill.rectTransform.sizeDelta=new Vector2(248*t.ComboTime/Farm.TrickTime(w),4);
            }
            bool show=p.RailSeat==0&&p.Seat==0&&!Farm.Guided(p)&&game.Destination>=0&&!Farm.Incoming(w)&&w.Incursion<=0;
            Active(route,show);
            if(!show)return;
            int id=game.Destination;
            var diff=(id==0?Farm.AirPad:Farm.IslandPad(id))-p.Pos;
            float yaw=DeltaAngle(game.View.transform.eulerAngles.y,Atan2(diff.x,diff.z)*Rad2Deg);
            float distance=new Vector2(diff.x,diff.z).magnitude;
            string dir=Abs(yaw)<10?"ВПЕРЁД":yaw<0?"<  ВЛЕВО":"ВПРАВО  >";
            route.text=Farm.IslandName(id)+"    "+RoundToInt(distance)+" м     "+(distance<=4?"НА МЕСТЕ":dir);
        }

        public void ToggleAtlas(bool progress){
            if(page==(progress?Page.Ledger:Page.Atlas)){game.Resume();return;}
            if(progress)Ledger();else Atlas();
        }

        void DrawIslet(Transform map,int id){
            var p=Farm.IslandCenter(id);
            float x=260+p.x*2.07f,y=226-p.z*2.01f;
            var node=Rect(map,"Участок "+id,x-40,y-29,80,58);
            Color grass=C(palette[id]);
            for(int j=-3;j<=3;j++){
                int k=Abs(j);
                float span=(k==3?36:k==2?58:k==1?70:78)*(id==0?1.16f:1);
                float a=40-span/2+(j%2)*3;
                Box(node,a,33+6*j,span,9,C(0x0f2429));
                Box(node,a,29+6*j,span,7,C(0x78563e));
                Box(node,a,23+6*j,span,7,Color.Lerp(grass,Ink,k*.058f));
            }
            if(id==0){
                Box(node,15,13,50,10,C(0xf3d992));Box(node,15,10,50,5,Rust);
                Box(node,48,9,5,13,TealColor());Box(node,20,4,22,7,Rust);
            }
            else{
                for(int j=0;j<3;j++){
                    float sx=18+21*j,sy=j==1?2:10;
                    Box(node,sx,sy,4,17,C(0x594831));
                    Box(node,sx-5,sy,14,10,Color.Lerp(grass,Paper,.38f));
                    Box(node,sx-2,sy-5,8,6,Color.Lerp(grass,Paper,.64f));
                }
            }
            var hit=ButtonAt(map,Farm.IslandName(id),x-73,y+18,146,29,()=>game.Navigate(id),false,13);
            seals[id]=Box(hit,0,0,4,29,Muted);
        }
        static Color TealColor()=>C(0x469b99);
        void Atlas(){
            var tr=Sheet(Page.Atlas,"УЧАСТКИ",636,1124);
            registry=Label(tr,"",300,31,455,31,17,Amber,true);
            ButtonAt(tr,"P    БРИГАДА",864,26,172,38,Ledger,false,15);
            var map=Box(tr,27,104,520,464,C(0x203e43)).rectTransform;
            for(int j=1;j<18;j++)Box(map,j*29,0,1,464,C(0x2d4e51));
            for(int j=1;j<16;j++)Box(map,0,j*29,520,1,C(0x2d4e51));
            Label(map,"С",249,5,22,22,14,Muted,true,TextAnchor.MiddleCenter);
            for(int i=0;i<=6;i++)DrawIslet(map,i);
            chartCursor=Box(map,0,0,12,12,Paper).rectTransform;
            Box(chartCursor,3,3,6,6,Rust);
            atlasHome=Label(tr,"",29,571,535,35,15,Sky);
            for(int i=0;i<6;i++){
                int id=i+1,y=104+79*i;
                var row=Box(tr,569,y,528,72,C(i%2==0?0x23373a:0x1d3033)).rectTransform;
                Box(row,0,0,5,72,C(palette[id]));
                Label(row,Farm.IslandName(id),19,9,244,26,18,Paper,true);
                Label(row,Farm.IslandBonus(id),19,37,307,25,15,Muted);
                islandStatus[id]=Label(row,"",234,10,110,23,14,Sky,false,TextAnchor.MiddleRight);
                buyPlots[id]=ButtonAt(row,"",355,14,160,44,()=>{
                    var world=game.Play.World;
                    if(Farm.Owned(world,id))game.Navigate(id);
                    else game.Play.Do(new FarmCommand{Action=Verb.BuyIsland,Target=id});
                    ledgerAt=0;
                },false,14).GetComponent<Button>();
            }
            seasonNote=Label(tr,"",570,575,532,28,15,Muted);
            atlasMask=-1;ledgerAt=0;LedgerTick(game.Play.World,game.Play.Me);
        }
        void Ledger(){
            var tr=Sheet(Page.Ledger,"БРИГАДА",636,1060);
            ButtonAt(tr,"M    УЧАСТКИ",794,25,180,38,Atlas,false,15);
            rank=Label(tr,"",242,28,532,34,20,Amber,true);
            xp=Label(tr,"",34,94,599,24,16,Paper);
            schoolPoints=Label(tr,"",654,94,371,24,17,Sky,true,TextAnchor.MiddleRight);
            Box(tr,34,128,990,10,Ink);xpFill=Box(tr,34,128,1,10,Amber);
            Label(tr,"НАВЫК",50,153,225,24,14,Muted,true);
            Label(tr,"ЭФФЕКТ",269,153,260,24,14,Muted,true);
            Label(tr,"НАРЯД НА ОПЫТ",590,153,260,24,14,Muted,true);
            int[] icons={0,11,16,20,9};
            Label(tr,"Shift   +10",846,153,170,24,14,Muted,true,TextAnchor.MiddleCenter);
            for(int i=0;i<5;i++){
                int branch=i;
                var row=Box(tr,34,187+i*69,990,63,C(i%2==0?0x23373a:0x1e3033)).rectTransform;
                Icon(row,icons[i],9,10,40);
                Label(row,trades[i],61,8,170,24,16,Paper,true);
                pathNumbers[i]=Label(row,"",61,32,174,21,14,Muted);
                pathLabels[i]=Label(row,"",235,4,316,21,16,Sky);
                perks[i]=Label(row,"",235,25,316,21,14,Muted);
                Box(row,235,50,276,4,Ink);rungs[i]=Box(row,235,50,1,4,Sky);
                pathTasks[i]=Label(row,"",556,8,234,23,15,Paper);
                Box(row,556,39,210,5,Ink);taskFill[i]=Box(row,556,39,1,5,Amber);
                upgrades[i]=ButtonAt(row,"УЛУЧШИТЬ   +1",803,11,171,41,
                    ()=>{
                        bool ten=UnityEngine.InputSystem.Keyboard.current?.leftShiftKey.isPressed==true;
                        game.Play.Do(new FarmCommand{Action=Verb.Study,Target=branch,Count=(byte)(ten?10:1)});ledgerAt=0;
                    },false,15).GetComponent<Button>();
            }
            points=Label(tr,"",34,539,990,28,15,Amber,true);
            Label(tr,"Каждый наряд даёт 25% опыта сверху. Каждый пятый в своей ветке приносит рубли и подкормку.",34,572,990,30,15,Muted);
            ledgerAt=0;ledgerLevel=-1;LedgerTick(game.Play.World,game.Play.Me);
        }
        public void LedgerTick(WorldState w,Worker p){
            if(page!=Page.Ledger&&page!=Page.Atlas)return;
            if(Time.unscaledTime<ledgerAt&&w.Islands==atlasMask&&w.Career.Level==ledgerLevel)return;
            ledgerAt=Time.unscaledTime+.18f;
            ledgerLevel=w.Career.Level;atlasMask=w.Islands;
            if(page==Page.Atlas){
                seasonNote.text=$"{Farm.SeasonName(w)}   {Farm.SeasonDay(w)}/{Farm.DaysPerSeason}    •    Поезд   {premiums[Farm.SeasonIndex(w)]}";
                registry.text="Касса    "+w.Money+" руб.     •     Карта № "+w.Seed;
                chartCursor.anchoredPosition=new Vector2(254+p.Pos.x*2.07f,-220+p.Pos.z*2.01f);
                atlasHome.text=game.Destination<0?"Выберите название на карте для навигации.":"Курс   •   "+Farm.IslandName(game.Destination)+"    Нажмите ещё раз для отмены";
                for(int id=0;id<=6;id++){
                    bool ours=Farm.Owned(w,id);
                    seals[id].color=game.Destination==id?Paper:ours?Sky:Amber;
                    if(id==0)continue;
                    int cost=Farm.IslandPrice(id);
                    var b=buyPlots[id];
                    b.GetComponentInChildren<Text>().text=ours?(game.Destination==id?"СНЯТЬ МЕТКУ":"МЕТКА"):"КУПИТЬ   "+cost+" р.";
                    islandStatus[id].text=ours?"Наш участок":"";
                    EnableRecipe(b,ours||w.Money>=cost);
                }
            }else{
                var c=w.Career;
                int level=c.Level,free=Farm.Points(c),baseXP=Farm.RankCost(level);
                int need=Farm.RankCost(level+1)-baseXP;
                rank.text="Уровень "+level+"    •    "+Farm.RankTitle(level);
                schoolPoints.text="Свободно очков    "+free;
                xp.text=level==Farm.MaxRank?"Вершина достигнута":$"Опыт   {c.XP-baseXP} / {need}     •     Всего   {c.XP}";
                xpFill.rectTransform.sizeDelta=new Vector2(level==Farm.MaxRank?990:990f*(c.XP-baseXP)/need,10);
                for(int i=0;i<5;i++){
                    int grade=c.Skills[i],quota=Farm.Objective(w,i);
                    pathNumbers[i].text=$"{grade} / {Farm.MaxSkill}";
                    pathLabels[i].text=gains[i]+"   +"+(limits[i]*grade/(float)Farm.MaxSkill).ToString("0.##")+"%";
                    int tier=Farm.Tier(grade);
                    int next=tier switch{0=>10,1=>50,2=>100,_=>200};
                    string bonus=tier==4?"Мастерство   4 / 4":$"На {next}   •   {tiers[i]}";
                    if(i==4&&tier<4)bonus+="  ×1 / "+(5-tier);
                    perks[i].text=bonus;
                    rungs[i].rectTransform.sizeDelta=new Vector2(276f*grade/Farm.MaxSkill,4);
                    pathTasks[i].text=$"№{c.Completed[i]+1}    {c.Orders[i]} / {quota}";
                    taskFill[i].rectTransform.sizeDelta=new Vector2(210f*c.Orders[i]/quota,5);
                    EnableRecipe(upgrades[i],free>0&&grade<Farm.MaxSkill);
                }
                points.text="Выполнено нарядов    "+c.Contracts+"       /       "+
                    (level<1000?"Следующее звание на уровне "+(level/50+1)*50+"     "+Farm.RankTitle((level/50+1)*50):"Все звания получены");
            }
        }
    }
}
