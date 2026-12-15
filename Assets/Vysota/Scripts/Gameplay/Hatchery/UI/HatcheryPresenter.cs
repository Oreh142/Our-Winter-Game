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

        int PetDots=>((HatcheryView)owner.view).ResidentDots.Length/2;
        internal sealed class FishCard
        {
            public Text Stock,Available;
            public Button Tame,Build;
            public RectTransform Fish;
            public Image[] Dots;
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
            owner.Sheet(StationUI.Page.Hatchery,Loc.Get("Hatchery.Title"));
            confirmPen=0;refreshYard=0;
            yardMaterials=((HatcheryView)owner.view).YardMaterials;
            for(int n=0;n<2;n++)
            {
                var kind=(MountKind)(n+1);
                var info=fishCards[n]=new FishCard {Dots=new Image[PetDots]};

                var icon=((HatcheryView)owner.view).FishIcons[n];
                icon.sprite=owner.Stamp(Items.Get(n==0?ItemId.Spark:ItemId.Whale).Icon);
                info.Fish=icon.rectTransform;
                StationUI.BindText(((HatcheryView)owner.view).Species[n],FishBreeding.PetName(kind));
                info.Stock=((HatcheryView)owner.view).Stocks[n];
                info.Available=((HatcheryView)owner.view).Capacity[n];
                for(int i=0;i<PetDots;i++)
                    info.Dots[i]=((HatcheryView)owner.view).ResidentDots[n*PetDots+i];
                info.Tame=owner.BindButton(((HatcheryView)owner.view).StockFish[n],Loc.Get("Hatchery.TameOne"),()=>SendYard(Requests.Stock((int)kind)));
                info.Build=owner.BindButton(((HatcheryView)owner.view).BuildPens[n],Loc.Format("Hatchery.BuildPen", FishBreeding.PenPlaces),()=>owner.WorkshopScreen.Catalog(kind==MountKind.Spark?ItemId.SparkPen:ItemId.WhalePen));
            }
            yardCost=((HatcheryView)owner.view).YardCost;
            roeCount=((HatcheryView)owner.view).RoeCount;

            roeProgress=((HatcheryView)owner.view).RoeProgress;
            roeCycle=((HatcheryView)owner.view).RoeCycle;
            roeSale=owner.BindButton(((HatcheryView)owner.view).RoeSale,"",()=>SendYard(Requests.SellRoe()));
            roeFeed=owner.BindButton(((HatcheryView)owner.view).RoeFeed,"",()=>SendYard(Requests.FeedRoe()));
            yardLevel=((HatcheryView)owner.view).YardLevel;

            yardNearby=((HatcheryView)owner.view).YardNearby;

            yardRemove=owner.BindButton(((HatcheryView)owner.view).YardRemove,"",AskRemove);
            HatcheryTick(owner.game.Play.World);
        }

        void SendYard(IServerCall request)
        {
            owner.game.Play.Do(request);
            confirmPen=0;refreshYard=0;
        }
        void AskRemove()
        {
            var pen=FishBreeding.ClosestPen(owner.game.Play.World,owner.game.Play.Me);
            if(pen==null)return;
            if(confirmPen==pen.Id&&Time.unscaledTime<confirmUntil)
                SendYard(Requests.DismantlePen(pen.Id));
            else
            {
                confirmPen=pen.Id;
                confirmUntil=Time.unscaledTime+3;
                refreshYard=0;
            }
        }
        public void HatcheryTick(WorldState w)
        {
            if(owner.page!=StationUI.Page.Hatchery||owner.game.Play?.Me==null||!yardCost)return;
            for(int i=0;i<2;i++)
                fishCards[i].Fish.anchoredPosition=new Vector2(19,-16+Sin(Time.unscaledTime*2+i*2)*3);
            if(Time.unscaledTime<refreshYard)return;
            refreshYard=Time.unscaledTime+.11f;
            var h=w.Nursery;
            var p=owner.game.Play.Me;
            bool canWork=!p.Flying&&!p.Tractor&&p.Seat==0&&CrewActions.Grounded(w,p)&&p.Hp>0;
            bool canBuild=canWork&&h.Pens.Count<FishBreeding.PenLimit;
            bool Allowed(IServerCall request)=>FarmCommands.Preview(w,p.Id,request);
            yardMaterials.text=Loc.Format("Hatchery.Materials", p.Pack[ItemId.Wood], p.Pack[ItemId.Iron], w.Money);
            for(int i=0;i<2;i++)
            {
                var kind=(MountKind)(i+1);
                int total=FishBreeding.CountPets(w,kind),home=FishBreeding.AtHome(w,kind),space=FishBreeding.PetCapacity(w,kind);
                int caught=p.Pack[i==0?ItemId.Spark:ItemId.Whale];
                var card=fishCards[i];
                card.Stock.text=Loc.Format("Hatchery.Slots", total, space);
                card.Available.text=Loc.Format("Hatchery.FishCount", home, total-home, caught);
                for(int j=0;j<PetDots;j++)
                {
                    var dot=card.Dots[j];
                    dot.gameObject.SetActive(space<=PetDots);
                    dot.color=j<home?(i==0?StationUI.Amber:StationUI.Sky):j<total?StationUI.C(0x99ad94):j<space?StationUI.C(0x62726a):StationUI.Ink;
                }
                card.Tame.GetComponentInChildren<Text>().text=total==space?Loc.Get("Hatchery.Full"):caught==0?Loc.Get("Hatchery.CatchRequired"):Loc.Get("Hatchery.TameOne");
                HudPresenter.EnableRecipe(card.Tame,Allowed(Requests.Stock(i+1)));
                HudPresenter.EnableRecipe(card.Build,canBuild);
            }
            yardCost.text=!canWork?Loc.Get("Hatchery.StandOnGround"):h.Pens.Count>=FishBreeding.PenLimit?
                Loc.Get("Pen.Max"):Loc.Get("Hatchery.PenCost");
            yardCost.color=canBuild?StationUI.Muted:StationUI.Amber;
            float daily=FishBreeding.DailyRoe(w);
            bool full=h.Roe>=FishBreeding.RoeCapacity;
            roeCount.text=Loc.Format("Hatchery.RoeCount", h.Roe, FishBreeding.RoeCapacity);
            roeProgress.rectTransform.sizeDelta=new Vector2(355*(full?1:h.Progress),10);
            roeCycle.text=full?Loc.Get("Hatchery.StorageFull"):daily<=0?Loc.Get("Hatchery.NeedFish"):
                Loc.Format("Hatchery.NextHarvest", CeilToInt((1-h.Progress)*WorldQuery.DayLength/daily), daily);
            roeSale.GetComponentInChildren<Text>().text=Loc.Get("Hatchery.SellAll")+Market.Quote(w.Trade,ItemId.Roe,h.Roe)+Loc.Get("Units.Rubles");
            roeFeed.GetComponentInChildren<Text>().text=h.Rank>=FishBreeding.BroodRanks?Loc.Get("Hatchery.Upgraded"):
                Loc.Get("Hatchery.UpgradeCost")+FishBreeding.FeedCost(w)+Loc.Get("Hatchery.Roe");
            HudPresenter.EnableRecipe(roeSale,Allowed(Requests.SellRoe()));
            HudPresenter.EnableRecipe(roeFeed,Allowed(Requests.FeedRoe()));
            yardLevel.text=Loc.Format("Hatchery.Level", h.Rank, FishBreeding.BroodRanks);
            var nearest=FishBreeding.ClosestPen(w,p);
            bool remove=nearest!=null&&Allowed(Requests.DismantlePen(nearest.Id));
            yardNearby.text=nearest==null?(h.Pens.Count==0?Loc.Get("Hatchery.SearchHint"):Loc.Get("Hatchery.RemoveHint")):
                FishBreeding.PetName(nearest.Kind)+"    "+(remove?Loc.Get("Hatchery.CanRemove"):Loc.Get("Hatchery.NeedPen"));
            bool confirm=remove&&nearest.Id==confirmPen&&Time.unscaledTime<confirmUntil;
            yardRemove.GetComponentInChildren<Text>().text=confirm?Loc.Get("Hatchery.ConfirmRemoval"):Loc.Get("Hatchery.Dismantle");
            HudPresenter.EnableRecipe(yardRemove,remove);
        }
    }
}
