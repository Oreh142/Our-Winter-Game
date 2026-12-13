using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        MountKind plannedPen;
        public void ResetPenTool()
        {
            plannedPen=MountKind.Car;
            level?.HidePenPlan();
        }
        internal void BeginPenTool(MountKind kind)
        {
            Resume();
            plannedPen=kind;
            art.HideHands=false;
            art.HidePreview();
            uiRefresh=0;
        }
        string PenHint(WorldState w,Worker p)
        {
            if(plannedPen==MountKind.Car)return null;
            if(p.Hp<=0||p.Flying||p.Tractor||p.Seat!=0||p.RailSeat!=0||Farm.Guided(p))
            {
                ResetPenTool();return null;
            }
            art.HidePreview();
            var mouse=Mouse.current;
            if(mouse!=null&&mouse.rightButton.wasPressedThisFrame)
            {
                ResetPenTool();uiRefresh=0;return "";
            }
            var t=cam.transform;
            if(t.forward.y>=-.02f)
            {
                level.HidePenPlan();
                return "Наведите на землю   ·   ПКМ   Отмена";
            }
            var point=Farm.Snap(t.position-t.forward*(t.position.y/t.forward.y));
            var cmd=new FarmCommand{Action=Verb.BuildPen,Target=(int)plannedPen,Point=point};
            bool valid=Farm.Preview(w,p.Id,cmd);
            if((p.Pos-point).sqrMagnitude<=144)level.PreviewPen(point,valid);
            else level.HidePenPlan();
            if(valid&&mouse!=null&&mouse.leftButton.wasPressedThisFrame)
            {
                session.Do(cmd);
                sound.Click();
                ResetPenTool();
                uiRefresh=0;
                return "";
            }
            return (valid?"ЛКМ   ":"")+Farm.Hint(w,p.Id,cmd)+"   ·   ПКМ   Отмена";
        }
    }

    public sealed partial class StationUI
    {
        const int PetDots=1+Farm.PenLimit*Farm.PenPlaces;
        sealed class FishCard
        {
            public Text Stock,Available;
            public Button Tame,Build;
            public RectTransform Fish;
            public readonly Image[] Dots=new Image[PetDots];
        }
        readonly FishCard[] fishCards=new FishCard[2];
        Text yardMaterials,yardCost,roeCount,roeCycle,yardLevel,yardNearby;
        Button roeSale,roeFeed,yardRemove;
        Image roeProgress;
        float refreshYard,confirmUntil;
        int confirmPen;

        public void ToggleHatchery()
        {
            if(page==Page.Hatchery){game.Resume();return;}
            if(page!=Page.None&&page!=Page.Recipes)return;
            var tr=Sheet(Page.Hatchery,"ПИТОМНИК",630,1000);
            confirmPen=0;refreshYard=0;
            yardMaterials=Label(tr,"",326,25,569,40,17,Amber,false,TextAnchor.MiddleRight);
            for(int n=0;n<2;n++)
            {
                var kind=(MountKind)(n+1);
                var info=fishCards[n]=new FishCard();
                Color stripe=n==0?Amber:Sky;
                var panel=Box(tr,34+475*n,101,457,210,C(0x243536)).rectTransform;
                Bevel(panel,457,210);
                Box(panel,0,0,457,4,stripe);
                Box(panel,17,18,80,74,C(0x1a282c));
                info.Fish=Icon(panel,11+n,19,16,76).rectTransform;
                Label(panel,Farm.PetName(kind),114,17,155,34,23,Paper,true);
                info.Stock=Label(panel,"",246,18,189,33,16,stripe,true,TextAnchor.MiddleRight);
                info.Available=Label(panel,"",115,56,323,34,15,Muted);
                for(int i=0;i<PetDots;i++)
                    info.Dots[i]=Box(panel,17+i*25,109,21,11,Ink);
                info.Tame=ButtonAt(panel,"ПРИРУЧИТЬ  ×1",17,143,187,48,
                    ()=>SendYard(Verb.Stock,(int)kind),true,15).GetComponent<Button>();
                info.Build=ButtonAt(panel,"СТРОИТЬ ЗАГОН   +2",215,143,224,48,
                    ()=>game.BeginPenTool(kind),false,15).GetComponent<Button>();
            }
            yardCost=Label(tr,"",34,318,929,35,16,Muted);
            Box(tr,34,363,932,1,C(0x607067));
            var tray=Box(tr,34,387,75,72,C(0x2e3c38)).rectTransform;
            Bevel(tray,75,72);
            for(int i=0;i<6;i++)
            {
                int x=11+i%3*17+(i<3?4:0),y=16+i/3*17;
                Box(tray,x+3,y,10,16,C(0xaf4128));
                Box(tray,x,y+3,16,10,C(0xaf4128));
                Box(tray,x+2,y+2,12,10,C(i%2==0?0xee7e30:0xff9a40));
                Box(tray,x+4,y+3,5,4,Paper);
            }
            roeCount=Label(tr,"",128,383,400,31,19,Paper,true);
            Box(tr,128,425,355,10,Ink);
            roeProgress=Box(tr,128,425,1,10,Amber);
            roeCycle=Label(tr,"",128,440,430,28,15,Sky);
            roeSale=ButtonAt(tr,"",548,393,192,59,()=>SendYard(Verb.SellRoe),true,15).GetComponent<Button>();
            roeFeed=ButtonAt(tr,"",751,393,215,59,()=>SendYard(Verb.FeedRoe),false,15).GetComponent<Button>();
            yardLevel=Label(tr,"",34,478,932,35,16,Muted);
            Box(tr,34,525,932,1,C(0x607067));
            yardNearby=Label(tr,"",34,542,664,34,16,Paper);
            Label(tr,"Вылетевшие рыбы сохраняют место, но не дают икры.",34,574,664,28,14,Muted);
            yardRemove=ButtonAt(tr,"",706,549,260,45,AskRemove,false,15).GetComponent<Button>();
            HatcheryTick(game.Play.World);
        }

        void SendYard(Verb verb,int target=0)
        {
            game.Play.Do(new FarmCommand{Action=verb,Target=target});
            confirmPen=0;refreshYard=0;
        }
        void AskRemove()
        {
            var pen=Farm.ClosestPen(game.Play.World,game.Play.Me);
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
            if(game.Play?.Me!=null&&game.Play.Me.Hp<=0)game.ResetPenTool();
            if(page!=Page.Hatchery||game.Play?.Me==null||!yardCost)return;
            for(int i=0;i<2;i++)
                fishCards[i].Fish.anchoredPosition=new Vector2(19,-16+Sin(Time.unscaledTime*2+i*2)*3);
            if(Time.unscaledTime<refreshYard)return;
            refreshYard=Time.unscaledTime+.11f;
            var h=w.Nursery;
            var p=game.Play.Me;
            bool canWork=!p.Flying&&!p.Tractor&&p.Seat==0&&Farm.Grounded(p)&&p.Hp>0;
            bool affordable=Farm.PenAffordable(w);
            bool canBuild=canWork&&affordable&&h.Pens.Count<Farm.PenLimit;
            bool Allowed(Verb verb,int target=0)=>Farm.Preview(w,p.Id,new FarmCommand{Action=verb,Target=target});
            yardMaterials.text=$"Дерево  {w.Wood}     Железо  {w.Iron}     {w.Money} руб.";
            for(int i=0;i<2;i++)
            {
                var kind=(MountKind)(i+1);
                int total=Farm.CountPets(w,kind),home=Farm.AtHome(w,kind),space=Farm.PetCapacity(w,kind);
                int caught=i==0?w.SmallFish:w.BigFish;
                var card=fishCards[i];
                card.Stock.text=$"МЕСТА   {total} / {space}";
                card.Available.text=$"Дома {home}   Летят {total-home}   Улов {caught}";
                for(int j=0;j<PetDots;j++)
                {
                    var dot=card.Dots[j];
                    dot.color=j<home?(i==0?Amber:Sky):j<total?C(0x99ad94):j<space?C(0x62726a):Ink;
                }
                card.Tame.GetComponentInChildren<Text>().text=total==space?"НЕТ МЕСТ":caught==0?"НУЖЕН УЛОВ":"ПРИРУЧИТЬ  ×1";
                EnableRecipe(card.Tame,Allowed(Verb.Stock,i+1));
                EnableRecipe(card.Build,canBuild);
            }
            yardCost.text=!canWork?"Для строительства встаньте на землю":h.Pens.Count>=Farm.PenLimit?
                "Все загоны построены":"Новый загон    100 руб.   ·   6 дерева   ·   3 железа       ЛКМ поставить   /   ПКМ отменить";
            yardCost.color=canBuild?Muted:Amber;
            float daily=Farm.DailyRoe(w);
            bool full=h.Roe>=Farm.RoeCapacity;
            roeCount.text=$"ИКРА    {h.Roe} / {Farm.RoeCapacity}     ·     5 руб. за шт.";
            roeProgress.rectTransform.sizeDelta=new Vector2(355*(full?1:h.Progress),10);
            roeCycle.text=full?"Сборник полон":daily<=0?"Нужна рыба в загоне":
                $"До сбора {CeilToInt((1-h.Progress)*Farm.DayLength/daily)} с   ·   {daily:0.#} шт. за день";
            roeSale.GetComponentInChildren<Text>().text="ПРОДАТЬ ВСЁ\n+"+(h.Roe*Farm.RoePrice)+" руб.";
            roeFeed.GetComponentInChildren<Text>().text=h.Rank>=Farm.BroodRanks?"УЛУЧШЕНО":
                "УЛУЧШИТЬ\n−"+Farm.FeedCost(w)+" икры";
            EnableRecipe(roeSale,Allowed(Verb.SellRoe));
            EnableRecipe(roeFeed,Allowed(Verb.FeedRoe));
            yardLevel.text=$"Питомник   {h.Rank} / {Farm.BroodRanks}     ·     Каждый уровень даёт +15% икры. Предел фермы — 10 шт. в день.";
            var nearest=Farm.ClosestPen(w,p);
            bool remove=nearest!=null&&Allowed(Verb.DismantlePen,nearest.Id);
            yardNearby.text=nearest==null?(h.Pens.Count==0?"Ищите ровное поле 6 × 6 м к северу от грядок.":"Для разборки подойдите к построенному загону."):
                Farm.PetName(nearest.Kind)+"   ·   "+(remove?"Загон можно разобрать":"Загон нужен для ваших рыб");
            bool confirm=remove&&nearest.Id==confirmPen&&Time.unscaledTime<confirmUntil;
            yardRemove.GetComponentInChildren<Text>().text=confirm?"ЕЩЁ РАЗ ДЛЯ РАЗБОРКИ":"РАЗОБРАТЬ   +50 руб.";
            EnableRecipe(yardRemove,remove);
        }
    }
}
