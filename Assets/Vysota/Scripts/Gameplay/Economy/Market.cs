using System;
using System.Collections.Generic;

namespace Vysota
{
    public enum CounterAction : byte { Deposit=1, Withdraw, Buy, Sell, BuyToStore, SellStored }

    // A price is marginal. Walking a lot one unit at a time gives the same result as
    // one bulk request. Buying steps down supply before the spread is applied.
    public static class Market
    {
        public static readonly IReadOnlyList<ItemId> Goods = Array.AsReadOnly(new[] {
            ItemId.Rye,ItemId.Beet,ItemId.Moon,ItemId.Wood,ItemId.Iron,ItemId.Spark,ItemId.Whale,
            ItemId.Flour,ItemId.Syrup,ItemId.Feed,ItemId.Lure,ItemId.Straw,ItemId.Fertilizer,
            ItemId.RyeSeed,ItemId.BeetSeed,ItemId.MoonSeed,ItemId.Boards,ItemId.Frame,ItemId.Plate,ItemId.Drive,
            ItemId.Sapling,ItemId.Roe
        });
        static HarvestRules Rules => GameRules.Current.Harvest;
        public static bool Storable(ItemId id)=>id!=ItemId.Roe&&Base(id)>0&&id is not (ItemId.Fry or ItemId.School);
        public static int Base(ItemId id)
        {
            var e=GameRules.Current.Economy;
            return id switch
            {
                ItemId.Rye=>e.RyePrice, ItemId.Beet=>e.BeetPrice, ItemId.Moon=>e.MoonPrice,
                ItemId.Wood=>e.WoodPrice, ItemId.Iron=>e.IronPrice, ItemId.Spark=>e.SparkPrice, ItemId.Whale=>e.WhalePrice,
                ItemId.Roe=>GameRules.Current.Fishing.RoePrice, ItemId.Flour=>Rules.FlourPrice,
                ItemId.Syrup=>Rules.SyrupPrice, ItemId.Feed=>Rules.FeedPrice, ItemId.Lure=>Rules.LurePrice,
                ItemId.Straw=>Rules.StrawPrice, ItemId.Fry=>Rules.FryPrice, ItemId.School=>Rules.SchoolPrice,
                ItemId.Plate or ItemId.Boards or ItemId.Sapling or ItemId.Fertilizer=>1,
                ItemId.Frame=>4,ItemId.Drive=>5,
                ItemId.RyeSeed or ItemId.BeetSeed or ItemId.MoonSeed=>1,
                _=>0
            };
        }

        // Quantities in Supply and Demand are deviations from a neutral open market.
        public static int Index(FarmTrade board,ItemId id,int added=0)
        {
            if(Base(id)==0)return 0;
            int shortage=board.Demand[(int)id]-board.Supply[(int)id]-added;
            return Math.Clamp(100+shortage*Rules.MarketImpact, Rules.PriceFloor, Rules.PriceCeiling);
        }
        public static int Price(FarmTrade board,ItemId id,bool buying=false,int offset=0)
        {
            int basis=Base(id);
            if(basis==0)return 0;
            int rate=Index(board,id,buying?-offset-1:offset);
            int bid=Math.Max(1,(basis*rate+50)/100);
            return buying ? bid+Math.Max(1,(bid*Rules.Spread+99)/100) : bid;
        }
        public static int Quote(FarmTrade board,ItemId id,int count,bool buying=false)
        {
            if(count<=0||Base(id)==0)return 0;
            // Past the price clamp the remaining stock is valued in one step.
            long total=0;
            for(int i=0;i<count;i++)
            {
                int unit=Price(board,id,buying,i);
                if(i>Rules.BaseSupply+Rules.PriceCeiling+4096 ||
                    Index(board,id,buying?-i-1:i)==(buying?Rules.PriceCeiling:Rules.PriceFloor))
                {
                    total+=(long)(count-i)*unit;
                    break;
                }
                total+=unit;
            }
            return (int)Math.Min(int.MaxValue,total);
        }
        internal static void Record(FarmTrade board,ItemId id,int quantity)
        {
            if(quantity==0)return;
            int i=(int)id;
            int before=Index(board,id);
            board.Supply[i]=(int)Math.Clamp((long)board.Supply[i]+quantity,-Rules.BaseSupply,Rules.BaseSupply*3);
            board.Trend[i]=Index(board,id)-before;
            board.Revision++;
        }
        static int Roll(int seed,int period,int item,int salt)
        {
            uint x=unchecked((uint)(seed*797+period*9199+item*131+salt*107));
            x=unchecked((x^(x>>16))*0x7feb352du);
            x=unchecked((x^(x>>15))*0x846ca68bu);
            return (int)((x^(x>>16))%25)-12;
        }
        internal static void Tick(WorldState w,float dt)
        {
            var t=w.Trade;
            t.MarketRemaining-=dt;
            while(t.MarketRemaining<=0)
            {
                t.MarketRemaining+=Rules.PriceSeconds;
                t.Period++;
                int favoured=WorldSeasons.SeasonIndex(w);
                for(int i=1;i<FarmTrade.Slots;i++)
                {
                    var id=(ItemId)i;
                    if(Base(id)==0)continue;
                    int before=Index(t,id);
                    int season=(i==favoured||favoured==0&&id is ItemId.Wood or ItemId.Feed)?9:0;
                    int request=i<=3?FarmCommands.Required(w,(Tool)(i-1))/2:0;
                    int wanted=Roll(w.Seed,t.Period,i,1)+season+request;
                    t.Demand[i]=Math.Clamp(t.Demand[i]/3+wanted,-Rules.BaseSupply/2,Rules.BaseSupply);
                    int resupply=Roll(w.Seed,t.Period,i,2)-t.Demand[i]/3;
                    t.Supply[i]=Math.Clamp(t.Supply[i]*2/3+resupply,-Rules.BaseSupply+1,Rules.BaseSupply*3);
                    t.Trend[i]=Index(t,id)-before;
                }
                t.Revision++;
            }
        }

        public static bool Purchase(CounterAction op)=>op is CounterAction.Buy or CounterAction.BuyToStore;
        public static bool Sale(CounterAction op)=>op is CounterAction.Sell or CounterAction.SellStored;
        public static int Count(WorldState w,IInventoryView bag,ItemId item) =>
            item==ItemId.Roe?w.Nursery.Roe:bag[item];
        public static int Amount(WorldState w,CounterAction op,ItemId item,int quantity)=>
            Purchase(op)||Sale(op)?Quote(w.Trade,item,quantity,Purchase(op)):0;
        public static IServerCall Request(WorldState w,CounterAction op,ItemId item,int quantity) =>
            Requests.Exchange(op,item,quantity,Amount(w,op,item,quantity),w.Trade.Revision);

        static bool Fits(Worker p,ItemId item,int n)=>
            p.Pack.Load+(long)n*Items.Get(item).Weight<=PackEconomy.PackCapacity(p.Pack)&&
            p.Pack.CanExchange(default,stackalloc ItemStack[]{new(item,n)});

        // One lot selector serves several buttons. "Max" must leave at least one enabled
        // whenever a trade or transfer is possible. Ignore the distance for remote planning.
        public static int MaxLot(WorldState w,Worker p,ItemId item,bool trading)
        {
            var t=w.Trade;
            int owned=Count(w,p.Pack,item);
            if(item==ItemId.Roe)return trading?Math.Min(owned,Rules.MaxOrder):0;
            if(!Storable(item))return 0;
            int selling=trading?Math.Max(owned,Milling.Free(w,item)):Math.Min(owned,t.Free);
            int min=Math.Min(selling,Rules.MaxOrder);
            int max=Math.Min(Rules.MaxOrder,trading?t.Available(item):t.Stored(item));
            while(min<max)
            {
                int n=(min+max+1)/2;
                if((!trading||Quote(t,item,n,true)<=w.Money)&&(trading&&n<=t.Free||Fits(p,item,n)))min=n;
                else max=n-1;
            }
            return min;
        }

        [ServerRpc]
        internal static RpcResult Exchange(RpcContext ctx,CounterAction operation,ItemId item,int quantity,int quote,int revision)
        {
            var w=ctx.World;
            var p=ctx.Player;
            var board=w.Trade;
            bool handling=operation is CounterAction.Withdraw or CounterAction.Deposit;
            if(handling?!Freight.AtStore(w,p):!Freight.Near(w,p))
                return RpcResult.Reject(Loc.Get(handling?"Trade.ByStore":"Trade.NotHere"));
            bool roe=item==ItemId.Roe, buy=Purchase(operation),sell=Sale(operation);
            bool into=operation is CounterAction.Deposit or CounterAction.BuyToStore;
            bool from=operation is CounterAction.Withdraw or CounterAction.SellStored;
            if((!roe&&!Storable(item))||roe&&operation!=CounterAction.Sell||quantity<=0||quantity>Rules.MaxOrder||
                !buy&&!sell&&!into&&!from)
                return RpcResult.Reject(Loc.Get("Trade.Invalid"));
            int sum=Amount(w,operation,item,quantity);
            if(quote!=sum||revision!=board.Revision)
                return RpcResult.Reject(Loc.Get("Trade.Changed"));
            if(buy&&board.Available(item)<quantity)return RpcResult.Reject(Loc.Get("Trade.Short"));
            if(into&&board.Free<quantity)return RpcResult.Reject(Loc.Format("Trade.Full",board.Free));
            if(buy&&w.Money<sum)return RpcResult.Reject(Loc.Format("Trade.Cost",sum-w.Money));
            if(sell&&w.Money>int.MaxValue-sum)return RpcResult.Reject(Loc.Get("Trade.CashLimit"));
            if(from&&board.Stored(item)<quantity)return RpcResult.Reject(Loc.Get("Trade.NoStock"));
            if(operation==CounterAction.SellStored&&quantity>Milling.Free(w,item))
                return RpcResult.Reject(Loc.Get("Trade.Reserved"));
            if(!buy&&!from&&Count(w,p.Pack,item)<quantity)return RpcResult.Reject(Loc.Get("Trade.NoItem"));
            bool give=!sell&&!into;
            if(give&&!Fits(p,item,quantity))return RpcResult.Reject(Loc.Get("Pack.FreeSlot"));
            if(ctx.IsPreview)return RpcResult.Allow(Loc.Format("Trade.Preview",Loc.Item(item),quantity,sum));
            if(give)p.Pack.TryAdd(item,quantity);
            if(!buy&&!from)
            {
                if(roe)w.Nursery.Roe-=quantity;
                else p.Pack.TryRemove(item,quantity);
            }
            if(from||into)board.Stock[(int)item]+=into?quantity:-quantity;
            int delta=buy?-sum:sum;
            w.Money+=delta;
            if(buy||sell)
            {
                Record(board,item,buy?-quantity:quantity);
                board.LastItem=item;board.LastTrade=delta;board.LastAmount=quantity;
            }
            else board.Revision++;
            return RpcResult.Success(Loc.Format("Trade.Receipt",Loc.Item(item),quantity,w.Money));
        }
    }
}
