using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    public sealed partial class OfficePresenter
    {
        // The header and numeric cells share a monospaced face.
        static string Columns(string a,string b,string c)=>a.PadLeft(7)+b.PadLeft(8)+c.PadLeft(8);
        void Platform(WorldState w,Worker p)
        {
            var b=w.Trade;
            bool near=Freight.Near(w,p);
            int due=Freight.Reward(w);
            List(Loc.Format("Freight.Order",w.Orders+1),Columns(Loc.Get("Simple.Person"),Loc.Get("FarmUI.Warehouse"),Loc.Get("Simple.Request")),6,
                Loc.Format("Freight.Previous",b.Departures,w.Orders,b.LastPay));
            int supplied=0,demand=0;
            for(int i=0;i<3;i++)
            {
                var id=PackInventory.Crop(i);
                int wanted=FarmCommands.Required(w,(Tool)i),here=b.Stored(id),held=p.Pack[id];
                supplied+=Min(wanted,here);demand+=wanted;
                Row(i,Loc.Item(id),Columns(held.ToString(),here.ToString(),wanted.ToString()),ItemIcon(id),wanted>here);
            }
            Row(3,Loc.Get("Freight.Mode"),Loc.Get(b.Hold?"FarmUI.Off":"FarmUI.On"),24,!b.Hold);
            Row(4,Loc.Get("Freight.Level"),Loc.Format("Freight.Stage",b.Level+1,GameRules.Current.Harvest.PlatformLimit+1),51);
            Row(5,Loc.Get("Freight.Calendar"),Date(WorldQuery.TrainDuration),52);
            string mode=Loc.Get(b.Hold?"Freight.OnlyHand":"Freight.AutoShort");
            if(selected==4)
            {
                var r=GameRules.Current.Harvest;
                bool max=b.Level>=r.PlatformLimit;
                Card(Loc.Get("Freight.Modern"),max?Loc.Get("Freight.Max"):Money(Freight.UpgradeCost(w)),51,
                    max?Loc.Format("Simple.EndPlatform",b.Capacity):Loc.Format("Freight.Increase",
                        b.Capacity,b.Capacity+(max?0:r.StoreStep),max?0:r.FreightStep,max?0:Freight.UpgradeWood(w),max?0:Freight.UpgradeIron(w)),
                    max?"":Loc.Get("Freight.Later"));
                Gauge(Loc.Format("Freight.Stage",b.Level+1,r.PlatformLimit+1),(b.Level+1f)/(r.PlatformLimit+1));
                if(!max)Command(0,Loc.Get("Freight.Improve")+Money(Freight.UpgradeCost(w)),Requests.UpgradePlatform(b.Level),true);
                Button(1,Loc.Get("Freight.OrderButton"),()=>Pick(0));
            }
            else
            {
                string help;
                if(selected<3)
                {
                    var id=PackInventory.Crop(selected);
                    int missing=Freight.Missing(w,selected);
                    int qty=FarmCommands.Required(w,(Tool)selected);
                    help=qty==0?Loc.Format("Simple.SkipCrop",Loc.Item(id)):
                        missing==0?Loc.Format("Simple.CropReady",Loc.Item(id)):
                        Loc.Format("Freight.NeedOnDock",Loc.Item(id),missing,p.Pack[id]);
                }
                else help=Loc.Format("Freight.Cycle",Date(GameRules.Current.Harvest.StopSeconds),Date(WorldQuery.TrainDuration));
                Card(Loc.Format("Freight.Engine",b.Engine+1,b.Level+1),
                    Loc.Get("Freight.Income")+Money(due),selected<3?ItemIcon(PackInventory.Crop(selected)):selected==5?52:51,
                    help+"\n\n"+mode,Loc.Get("Freight.How"));
                Gauge(Loc.Format("Freight.Collected",supplied,demand),supplied/(float)Max(1,demand));
                Command(0,Loc.Get("Freight.Put"),Requests.LoadOrder(b.Revision,false),!Freight.Standing(w)||!FarmCommands.Ready(w,p.Pack));
                Command(1,Loc.Get("Freight.Send"),Requests.LoadOrder(b.Revision,true),Freight.Full(w)||FarmCommands.Ready(w,p.Pack));
                Command(2,Loc.Get(b.Hold?"Freight.Resume":"Freight.Suspend"),Requests.SetAutoLoad(b.Hold));
                int choice=Min(selected,2);
                Button(3,Loc.Get("Freight.ViewStock"),()=>Switch(OfficeTab.Warehouse,0,choice));
            }
            if(!near)
            {
                Route(2,Freight.Warehouse(w),Loc.Get("FarmUI.Warehouse"));
                advice=Loc.Get("Trade.NotHere");
            }
            Bottom(w.Orders==0?Loc.Get("Freight.Grant"):
                Loc.Get("Freight.Guide"));
        }

        void Trade(WorldState w,Worker p)
        {
            var t=w.Trade;
            bool shop=tab==OfficeTab.Exchange;
            int count=Market.Goods.Count-(shop?0:1);
            List(Loc.Get(shop?"FarmUI.Market":"FarmUI.Warehouse"),
                shop?Columns(Loc.Get("Simple.Bid"),Loc.Get("Simple.Ask"),Loc.Get("Simple.Rate")):Loc.Get("Trade.PlaceColumns"),count);
            for(int i=selected/7*7;i<Min(count,(selected/7+1)*7);i++)
            {
                ItemId id=Market.Goods[i];
                int bid=Market.Price(t,id),ask=Market.Price(t,id,true),index=Market.Index(t,id);
                string label=shop?Columns(bid.ToString(),id==ItemId.Roe?"—":ask.ToString(),index+"%"):
                    p.Pack[id].ToString().PadLeft(4)+"          "+t.Stored(id).ToString().PadLeft(4);
                Row(i,Loc.Item(id),label,ItemIcon(id),shop?index>=120:t.Stored(id)>0);
            }
            var item=Market.Goods[selected];
            bool roe=item==ItemId.Roe;
            int own=Market.Count(w,p.Pack,item),stock=t.Stored(item);
            int reserve=(int)item<=3&&!t.Hold?Min(stock,FarmCommands.Required(w,(Tool)((int)item-1))):0;
            Amount(Market.MaxLot(w,p,item,shop));
            int bidLot=Market.Quote(t,item,quantity),askLot=Market.Quote(t,item,quantity,true);
            IServerCall Order(CounterAction op)=>Market.Request(w,op,item,quantity);
            string history=Loc.Format("Trade.Last",t.LastItem==ItemId.None?"—":Loc.Item(t.LastItem),
                t.LastAmount,t.LastTrade>0?"+":"",Money(t.LastTrade));
            if(shop)
            {
                var trend=t.Trend[(int)item];
                string change=trend>0?"+"+trend:trend.ToString();
                string forecast=roe?Loc.Format("Trade.RoeMarket",own,Market.Index(t,item,quantity),Date(t.MarketRemaining)):
                    Loc.Format("Trade.Available",t.Wanted(item),t.Available(item),own,stock,Date(t.MarketRemaining));
                Card(trend==0?Loc.Get("Trade.Stable"):Loc.Format("Trade.Rate",change),Loc.Item(item),ItemIcon(item),
                    forecast,roe?Loc.Get("Trade.OnlyRoe"):reserve>0?
                        Loc.Format("Trade.Protected",reserve,stock-reserve):Loc.Get("Trade.Lots"));
                Gauge(roe?Loc.Format("Trade.Offer",Market.Index(t,item)):
                    Loc.Format("Trade.Forecast",Market.Index(t,item,-quantity),Market.Index(t,item,quantity)),
                    (float)Market.Index(t,item)/GameRules.Current.Harvest.PriceCeiling);
                if(!roe)Command(0,Loc.Get("Trade.Buy")+Money(askLot),Order(CounterAction.Buy),true);
                Command(1,Loc.Get("Trade.Sell")+Money(bidLot),Order(CounterAction.Sell),true);
                if(!roe)
                {
                    Command(2,Loc.Get("Trade.ToStock"),Order(CounterAction.BuyToStore),own+stock==0&&quantity>1);
                    Command(3,Loc.Get("Trade.FromStock"),Order(CounterAction.SellStored));
                }
                Bottom(t.LastItem==ItemId.None?Loc.Get("Trade.How"):history);
            }
            else
            {
                Card(Loc.Get("Trade.Shared"),Loc.Item(item),ItemIcon(item),
                    Loc.Format("Trade.Stored",stock,reserve,own,p.Pack.Load,PackEconomy.PackCapacity(p.Pack),Money(Market.Price(t,item))),
                    Loc.Get("Trade.StoreInfo"));
                Gauge(Loc.Format("Trade.Space",t.Used,t.Capacity,t.Free),(float)t.Used/t.Capacity);
                Command(0,Loc.Get("Trade.In")+quantity,Order(CounterAction.Deposit),true);
                Command(1,Loc.Get("Trade.Out")+quantity,Order(CounterAction.Withdraw));
                Command(2,Loc.Get("Freight.Put"),Requests.LoadOrder(t.Revision,false));
                Button(3,Loc.Get("Trade.See"),()=>Switch(OfficeTab.Exchange,0,selected));
                Bottom(Loc.Get(t.Hold?"Freight.OnlyHand":"Freight.AutoShort"));
            }
            if(!(shop?Freight.Near(w,p):Freight.AtStore(w,p))||p.Activity!=0)
            {
                Route(2,Freight.Warehouse(w),Loc.Get("FarmUI.Warehouse"));
                advice=Loc.Get(shop?"Trade.Approach":"Trade.ByStore");
            }
        }
    }
}
