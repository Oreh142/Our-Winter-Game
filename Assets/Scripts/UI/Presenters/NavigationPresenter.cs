using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class NavigationPresenter
    {
        readonly StationUI owner;
        internal NavigationPresenter(StationUI owner) => this.owner = owner;

        static readonly string[] trades={"Полеводство","Рыбалка","Грузовая ветка","Трюки","Заготовка"};
        static readonly string[] gains={"Скорость роста","Скорость вываживания","Оплата заказов","Очки за трюки","Возврат ресурсов"};
        static float SkillBonus(int branch)
        {
            var r = GameRules.Current;
            return branch switch {0=>r.Cultivation.FieldMasteryBonus,1=>r.Progression.ReelBonus,
                2=>r.Progression.MaxSkill/(float)r.Progression.FreightDenominator,3=>r.Progression.TrickBonus,_=>r.Progression.RegrowthBonus};
        }

        static string TierDescription(int branch)
        {
            var r = GameRules.Current.Progression;
            return branch switch {0=>$"Поливалка +{r.MasteryReach:0.##} м",1=>$"Поклёвка -{r.BiteMastery:0.##} с",
                2=>$"Маяк +{r.MasteryReach:0.##} м",3=>$"Серия +{r.ComboMastery:0.##} с",_=>"Доп. ресурс"};
        }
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

        internal void NavigationHud(){
            route=((HUDView)owner.view).Route;
            trick=((HUDView)owner.view).Trick;
            stuntFill=((HUDView)owner.view).StuntFill;
        }
        internal void UpdateNavigation(WorldState w,Worker p){
            bool stunt=p.Tractor&&w.Tractor.Combo>0;
            HudPresenter.Active(trick,stunt);HudPresenter.Active(stuntFill,stunt);
            if(stunt){
                var t=w.Tractor;
                trick.text=t.Trick+"     "+t.Combo+"   ×"+t.Multiplier;
                stuntFill.rectTransform.sizeDelta=new Vector2(248*t.ComboTime/Progression.TrickTime(w),4);
            }
            bool show=p.RailSeat==0&&p.Seat==0&&!RescueLines.Guided(p)&&owner.game.Destination>=0&&!TrainIncursions.Incoming(w)&&w.Incursion<=0;
            HudPresenter.Active(route,show);
            if(!show)return;
            int id=owner.game.Destination;
            var diff=(id==0?SkyFishing.AirPad:IslandPlots.IslandPad(id))-p.Pos;
            float yaw=DeltaAngle(owner.game.View.transform.eulerAngles.y,Atan2(diff.x,diff.z)*Rad2Deg);
            float distance=new Vector2(diff.x,diff.z).magnitude;
            string dir=Abs(yaw)<10?"ВПЕРЁД":yaw<0?"<  ВЛЕВО":"ВПРАВО  >";
            route.text=IslandPlots.IslandName(id)+"    "+RoundToInt(distance)+" м     "+(distance<=4?"НА МЕСТЕ":dir);
        }

        public void ToggleAtlas(bool progress){
            if(owner.page==(progress?StationUI.Page.Ledger:StationUI.Page.Atlas)){owner.game.Resume();return;}
            if(progress)Ledger();else Atlas();
        }

        void BindDestination(AtlasView atlas, int id)
        {
            owner.BindButton(atlas.Destinations[id], IslandPlots.IslandName(id), () => owner.game.Navigate(id));
            seals[id] = atlas.Markers[id];
        }
        internal void Atlas(){
            owner.Sheet(StationUI.Page.Atlas,"УЧАСТКИ");
            registry=((AtlasView)owner.view).Registry;
            owner.BindButton(((AtlasView)owner.view).Ledger,"P    БРИГАДА",Ledger);
            for (int i = 0; i < seals.Length; i++) BindDestination((AtlasView)owner.view, i);
            chartCursor=((AtlasView)owner.view).ChartCursor.rectTransform;

            atlasHome=((AtlasView)owner.view).AtlasHome;
            for(int i=0;i<6;i++){
                int id=i+1;

                StationUI.BindText(((AtlasView)owner.view).IslandNames[i],IslandPlots.IslandName(id));
                StationUI.BindText(((AtlasView)owner.view).Perks[i],IslandPlots.IslandBonus(id));
                islandStatus[id]=((AtlasView)owner.view).IslandStatus[i];
                buyPlots[id]=owner.BindButton(((AtlasView)owner.view).BuyPlots[i],"",()=>{
                    var world=owner.game.Play.World;
                    if(IslandPlots.Owned(world,id))owner.game.Navigate(id);
                    else owner.game.Play.Do(new FarmCommand{Action=Verb.BuyIsland,Target=id});
                    ledgerAt=0;
                });
            }
            seasonNote=((AtlasView)owner.view).SeasonNote;
            atlasMask=-1;ledgerAt=0;LedgerTick(owner.game.Play.World,owner.game.Play.Me);
        }
        internal void Ledger(){
            owner.Sheet(StationUI.Page.Ledger,"БРИГАДА");
            owner.BindButton(((LedgerView)owner.view).Atlas,"M    УЧАСТКИ",Atlas);
            rank=((LedgerView)owner.view).Rank;
            xp=((LedgerView)owner.view).Xp;
            schoolPoints=((LedgerView)owner.view).SchoolPoints;
            xpFill=((LedgerView)owner.view).XpFill;

            for(int i=0;i<5;i++){
                int branch=i;

                StationUI.BindText(((LedgerView)owner.view).Trades[i],trades[i]);
                pathNumbers[i]=((LedgerView)owner.view).PathNumbers[i];
                pathLabels[i]=((LedgerView)owner.view).PathLabels[i];
                perks[i]=((LedgerView)owner.view).Perks[i];
                rungs[i]=((LedgerView)owner.view).Rungs[i];
                pathTasks[i]=((LedgerView)owner.view).PathTasks[i];
                taskFill[i]=((LedgerView)owner.view).TaskFill[i];
                upgrades[i]=owner.BindButton(((LedgerView)owner.view).Upgrades[i],"УЛУЧШИТЬ   +1",()=>{
                        bool ten=owner.game.Inputs?.Held(Control.Sprint)==true;
                        owner.game.Play.Do(new FarmCommand{Action=Verb.Study,Target=branch,Count=(byte)(ten?10:1)});ledgerAt=0;
                    });
            }
            points=((LedgerView)owner.view).Points;

            ledgerAt=0;ledgerLevel=-1;LedgerTick(owner.game.Play.World,owner.game.Play.Me);
        }
        public void LedgerTick(WorldState w,Worker p){
            if(owner.page!=StationUI.Page.Ledger&&owner.page!=StationUI.Page.Atlas)return;
            if(Time.unscaledTime<ledgerAt&&w.Islands==atlasMask&&w.Career.Level==ledgerLevel)return;
            ledgerAt=Time.unscaledTime+.18f;
            ledgerLevel=w.Career.Level;atlasMask=w.Islands;
            if(owner.page==StationUI.Page.Atlas){
                seasonNote.text=$"{WorldSeasons.SeasonName(w)}   {WorldSeasons.SeasonDay(w)}/{WorldSeasons.DaysPerSeason}    •    Поезд   {premiums[WorldSeasons.SeasonIndex(w)]}";
                registry.text="Касса    "+w.Money+" руб.     •     Карта № "+w.Seed;
                chartCursor.anchoredPosition=new Vector2(254+p.Pos.x*2.07f,-220+p.Pos.z*2.01f);
                atlasHome.text=owner.game.Destination<0?"Выберите название на карте для навигации.":"Курс   •   "+IslandPlots.IslandName(owner.game.Destination)+"    Нажмите ещё раз для отмены";
                for(int id=0;id<=6;id++){
                    bool ours=IslandPlots.Owned(w,id);
                    seals[id].color=owner.game.Destination==id?StationUI.Paper:ours?StationUI.Sky:StationUI.Amber;
                    if(id==0)continue;
                    int cost=IslandPlots.IslandPrice(id);
                    var b=buyPlots[id];
                    b.GetComponentInChildren<Text>().text=ours?(owner.game.Destination==id?"СНЯТЬ МЕТКУ":"МЕТКА"):"КУПИТЬ   "+cost+" р.";
                    islandStatus[id].text=ours?"Наш участок":"";
                    HudPresenter.EnableRecipe(b,ours||w.Money>=cost);
                }
            }else{
                var c=w.Career;
                int level=c.Level,free=Progression.Points(c),baseXP=Progression.RankCost(level);
                int need=Progression.RankCost(level+1)-baseXP;
                rank.text="Уровень "+level+"    •    "+Progression.RankTitle(level);
                schoolPoints.text="Свободно очков    "+free;
                xp.text=level==Progression.MaxRank?"Вершина достигнута":$"Опыт   {c.XP-baseXP} / {need}     •     Всего   {c.XP}";
                xpFill.rectTransform.sizeDelta=new Vector2(level==Progression.MaxRank?990:990f*(c.XP-baseXP)/need,10);
                for(int i=0;i<5;i++){
                    int grade=c.Skills[i],quota=Progression.Objective(w,i);
                    pathNumbers[i].text=$"{grade} / {Progression.MaxSkill}";
                    pathLabels[i].text=gains[i]+"   +"+(100f*SkillBonus(i)*grade/(float)Progression.MaxSkill).ToString("0.##")+"%";
                    int tier=Progression.Tier(grade);
                    var rules = GameRules.Current.Progression;
                    int next=tier switch{0=>rules.SkillOne,1=>rules.SkillTwo,2=>rules.SkillThree,_=>rules.SkillFour};
                    string bonus=tier==4?"Мастерство   4 / 4":$"На {next}   •   {TierDescription(i)}";
                    if(i==4&&tier<4)bonus+="  ×1 / "+(5-tier);
                    perks[i].text=bonus;
                    rungs[i].rectTransform.sizeDelta=new Vector2(276f*grade/Progression.MaxSkill,4);
                    pathTasks[i].text=$"№{c.Completed[i]+1}    {c.Orders[i]} / {quota}";
                    taskFill[i].rectTransform.sizeDelta=new Vector2(210f*c.Orders[i]/quota,5);
                    HudPresenter.EnableRecipe(upgrades[i],free>0&&grade<Progression.MaxSkill);
                }
                points.text="Выполнено нарядов    "+c.Contracts+"       /       "+
                    (level<Progression.MaxRank?"Следующее звание на уровне "+(level/50+1)*50+"     "+Progression.RankTitle((level/50+1)*50):"Все звания получены");
            }
        }
    }
}
