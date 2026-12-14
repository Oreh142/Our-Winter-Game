using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class HatcheryPresenter
    {
        readonly StationUI owner;
        internal HatcheryPresenter(StationUI owner) => this.owner = owner;

        static int PetDots=>1+FishBreeding.PenLimit*FishBreeding.PenPlaces;
        internal sealed class FishCard
        {
            public Text Stock,Available;
            public Button Tame,Build;
            public RectTransform Fish;
            public readonly Image[] Dots=new Image[PetDots];
        }
        internal readonly FishCard[] fishCards=new FishCard[2];
        Text yardMaterials,yardCost,roeCount,roeCycle,yardLevel,yardNearby;
        internal Button roeSale,roeFeed,yardRemove;
        Image roeProgress;
        float refreshYard,confirmUntil;
        int confirmPen;

        public void ToggleHatchery()
        {
            if(owner.page==StationUI.Page.Hatchery){owner.game.Resume();return;}
            if(owner.page!=StationUI.Page.None&&owner.page!=StationUI.Page.Recipes)return;
            owner.Sheet(StationUI.Page.Hatchery,"ПИТОМНИК");
            confirmPen=0;refreshYard=0;
            yardMaterials=((HatcheryView)owner.view).YardMaterials;
            for(int n=0;n<2;n++)
            {
                var kind=(MountKind)(n+1);
                var info=fishCards[n]=new FishCard();

                info.Fish=((HatcheryView)owner.view).FishIcons[n].rectTransform;
                StationUI.BindText(((HatcheryView)owner.view).Species[n],FishBreeding.PetName(kind));
                info.Stock=((HatcheryView)owner.view).Stocks[n];
                info.Available=((HatcheryView)owner.view).Capacity[n];
                for(int i=0;i<PetDots;i++)
                    info.Dots[i]=((HatcheryView)owner.view).ResidentDots[n*PetDots+i];
                info.Tame=owner.BindButton(((HatcheryView)owner.view).StockFish[n],"ПРИРУЧИТЬ  ×1",()=>SendYard(Verb.Stock,(int)kind));
                info.Build=owner.BindButton(((HatcheryView)owner.view).BuildPens[n],$"СТРОИТЬ ЗАГОН   +{FishBreeding.PenPlaces}",()=>owner.game.BeginPenTool(kind));
            }
            yardCost=((HatcheryView)owner.view).YardCost;
            roeCount=((HatcheryView)owner.view).RoeCount;

            roeProgress=((HatcheryView)owner.view).RoeProgress;
            roeCycle=((HatcheryView)owner.view).RoeCycle;
            roeSale=owner.BindButton(((HatcheryView)owner.view).RoeSale,"",()=>SendYard(Verb.SellRoe));
            roeFeed=owner.BindButton(((HatcheryView)owner.view).RoeFeed,"",()=>SendYard(Verb.FeedRoe));
            yardLevel=((HatcheryView)owner.view).YardLevel;

            yardNearby=((HatcheryView)owner.view).YardNearby;

            yardRemove=owner.BindButton(((HatcheryView)owner.view).YardRemove,"",AskRemove);
            HatcheryTick(owner.game.Play.World);
        }

        void SendYard(Verb verb,int target=0)
        {
            owner.game.Play.Do(new FarmCommand{Action=verb,Target=target});
            confirmPen=0;refreshYard=0;
        }
        void AskRemove()
        {
            var pen=FishBreeding.ClosestPen(owner.game.Play.World,owner.game.Play.Me);
            if(pen==null)return;
            if(confirmPen==pen.Id&&Time.unscaledTime<confirmUntil)
                SendYard(Verb.DismantlePen,pen.Id);
            else
            {
                confirmPen=pen.Id;
                confirmUntil=Time.unscaledTime+3;
                refreshYard=0;
            }
        }
        public void HatcheryTick(WorldState w)
        {
            if(owner.game.Play?.Me!=null&&owner.game.Play.Me.Hp<=0)owner.game.ResetPenTool();
            if(owner.page!=StationUI.Page.Hatchery||owner.game.Play?.Me==null||!yardCost)return;
            for(int i=0;i<2;i++)
                fishCards[i].Fish.anchoredPosition=new Vector2(19,-16+Sin(Time.unscaledTime*2+i*2)*3);
            if(Time.unscaledTime<refreshYard)return;
            refreshYard=Time.unscaledTime+.11f;
            var h=w.Nursery;
            var p=owner.game.Play.Me;
            bool canWork=!p.Flying&&!p.Tractor&&p.Seat==0&&CrewActions.Grounded(p)&&p.Hp>0;
            bool affordable=FishBreeding.PenAffordable(w,p.Pack);
            bool canBuild=canWork&&affordable&&h.Pens.Count<FishBreeding.PenLimit;
            bool Allowed(Verb verb,int target=0)=>FarmCommands.Preview(w,p.Id,new FarmCommand{Action=verb,Target=target});
            yardMaterials.text=$"Дерево  {p.Pack[ItemId.Wood]}     Железо  {p.Pack[ItemId.Iron]}     {w.Money} руб.";
            for(int i=0;i<2;i++)
            {
                var kind=(MountKind)(i+1);
                int total=FishBreeding.CountPets(w,kind),home=FishBreeding.AtHome(w,kind),space=FishBreeding.PetCapacity(w,kind);
                int caught=p.Pack[i==0?ItemId.Spark:ItemId.Whale];
                var card=fishCards[i];
                card.Stock.text=$"МЕСТА   {total} / {space}";
                card.Available.text=$"Дома {home}   Летят {total-home}   Улов {caught}";
                for(int j=0;j<PetDots;j++)
                {
                    var dot=card.Dots[j];
                    dot.color=j<home?(i==0?StationUI.Amber:StationUI.Sky):j<total?StationUI.C(0x99ad94):j<space?StationUI.C(0x62726a):StationUI.Ink;
                }
                card.Tame.GetComponentInChildren<Text>().text=total==space?"НЕТ МЕСТ":caught==0?"НУЖЕН УЛОВ":"ПРИРУЧИТЬ  ×1";
                HudPresenter.EnableRecipe(card.Tame,Allowed(Verb.Stock,i+1));
                HudPresenter.EnableRecipe(card.Build,canBuild);
            }
            yardCost.text=!canWork?"Для строительства встаньте на землю":h.Pens.Count>=FishBreeding.PenLimit?
                "Все загоны построены":"Новый загон    100 руб.   ·   6 дерева   ·   3 железа       ЛКМ поставить   /   ПКМ отменить";
            yardCost.color=canBuild?StationUI.Muted:StationUI.Amber;
            float daily=FishBreeding.DailyRoe(w);
            bool full=h.Roe>=FishBreeding.RoeCapacity;
            roeCount.text=$"ИКРА    {h.Roe} / {FishBreeding.RoeCapacity}     ·     5 руб. за шт.";
            roeProgress.rectTransform.sizeDelta=new Vector2(355*(full?1:h.Progress),10);
            roeCycle.text=full?"Сборник полон":daily<=0?"Нужна рыба в загоне":
                $"До сбора {CeilToInt((1-h.Progress)*WorldQuery.DayLength/daily)} с   ·   {daily:0.#} шт. за день";
            roeSale.GetComponentInChildren<Text>().text="ПРОДАТЬ ВСЁ\n+"+(h.Roe*FishBreeding.RoePrice)+" руб.";
            roeFeed.GetComponentInChildren<Text>().text=h.Rank>=FishBreeding.BroodRanks?"УЛУЧШЕНО":
                "УЛУЧШИТЬ\n−"+FishBreeding.FeedCost(w)+" икры";
            HudPresenter.EnableRecipe(roeSale,Allowed(Verb.SellRoe));
            HudPresenter.EnableRecipe(roeFeed,Allowed(Verb.FeedRoe));
            yardLevel.text=$"Питомник   {h.Rank} / {FishBreeding.BroodRanks}     ·     Каждый уровень даёт +15% икры. Предел фермы — 10 шт. в день.";
            var nearest=FishBreeding.ClosestPen(w,p);
            bool remove=nearest!=null&&Allowed(Verb.DismantlePen,nearest.Id);
            yardNearby.text=nearest==null?(h.Pens.Count==0?"Ищите ровное поле 6 × 6 м к северу от грядок.":"Для разборки подойдите к построенному загону."):
                FishBreeding.PetName(nearest.Kind)+"   ·   "+(remove?"Загон можно разобрать":"Загон нужен для ваших рыб");
            bool confirm=remove&&nearest.Id==confirmPen&&Time.unscaledTime<confirmUntil;
            yardRemove.GetComponentInChildren<Text>().text=confirm?"ЕЩЁ РАЗ ДЛЯ РАЗБОРКИ":"РАЗОБРАТЬ   +50 руб.";
            HudPresenter.EnableRecipe(yardRemove,remove);
        }
    }
}
