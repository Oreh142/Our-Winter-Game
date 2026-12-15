using System;
using UnityEngine;

namespace Vysota
{
    public static class Freight
    {
        static HarvestRules Rules => GameRules.Current.Harvest;
        public static Vector3 Warehouse(FarmAnchor station)=>station.World(new Vector3(3.45f,0,-1.35f));
        public static Vector3 Warehouse(WorldState w)=>Warehouse(RailTrajectory.Station(w,w.DispatchDepot));
        public static bool Near(WorldState w,Worker p)
        {
            foreach(var station in w.Layout.Stations)
                if(Farm.Near(p.Pos,station.Pos,4.8f)||Farm.Near(p.Pos,Warehouse(station),5.3f))return true;
            return false;
        }
        // A barn is another door to the same stock. Only the station trades, upgrades and dispatches.
        public static bool AtStore(WorldState w,Worker p)
        {
            if(Near(w,p))return true;
            foreach(var b in w.Works.Buildings)
                if(b.Kind==BuildingKind.Barn&&IslandPlan.Distance(b,p.Pos)<3.6f)return true;
            return false;
        }
        public static bool Standing(WorldState w)=>w.Dispatch<=0&&w.Incursion<=0;
        public static bool Full(WorldState w)
        {
            for(int i=0;i<3;i++)
                if(w.Trade.Stored(PackInventory.Crop(i))<FarmCommands.Required(w,(Tool)i))return false;
            return true;
        }
        public static int Missing(WorldState w,int crop)=>
            Math.Max(0,FarmCommands.Required(w,(Tool)crop)-w.Trade.Stored(PackInventory.Crop(crop)));
        public static int Reward(WorldState w,bool apply=false)
        {
            var e=GameRules.Current.Economy;
            int rye=FarmCommands.Required(w,Tool.Rye),beet=FarmCommands.Required(w,Tool.Beet),moon=FarmCommands.Required(w,Tool.Moon);
            int reward=Math.Max(e.FreightFloor+Math.Min(e.FreightGrowthCap,w.Orders*e.FreightGrowth),
                 e.FreightBase+rye+beet+e.MoonFreight*moon);
            int season=WorldSeasons.SeasonIndex(w);
            int premium=season==0?e.WinterPremium:FarmCommands.Required(w,(Tool)(season-1))/e.PremiumUnits;
            return Progression.FreightPay(w,reward+premium+w.Trade.Engine*Rules.FreightStep,apply);
        }
        // The order in progress only changes when the train has left.
        // Empty trains neither consume a partial load nor trigger a second incursion.
        internal static void Depart(WorldState w,int depot,Worker loader,bool loaded)
        {
            var board=w.Trade;
            board.LastPay=0;
            board.EmptyTrip=!loaded;
            if(loaded)
            {
                int reward=Reward(w,true);
                for(int j=0;j<3;j++)
                {
                    ItemId item=PackInventory.Crop(j);
                    int need=FarmCommands.Required(w,(Tool)j);
                    int stored=Math.Min(need,board.Stored(item));
                    board.Stock[(int)item]-=stored;
                    if(need>stored)loader.Pack.TryRemove(item,need-stored);
                }
                Progression.Earn(w,Discipline.Freight,GameRules.Current.Economy.FreightXP,loader);
                w.Orders++;
                w.Money+=reward;
                board.LastPay=reward;
                Farm.Announce(w,Loc.Format("Freight.Paid",w.Orders,reward));
            }
            else Farm.Announce(w,Loc.Get("Freight.Left"));
            board.Outgoing=board.Engine;
            board.Engine=board.Level;
            board.Departures++;
            board.Dwell=Rules.StopSeconds;
            board.Revision++;
            w.DispatchDepot=depot;
            w.Dispatch=WorldQuery.TrainDuration;
        }
        internal static void Tick(WorldState w,float dt)
        {
            var b=w.Trade;
            if(!Standing(w))return;
            b.Dwell=Mathf.Max(0,b.Dwell-dt);
            bool ready=!b.Hold&&Full(w)&&w.Money<=int.MaxValue-Reward(w)-100;
            if(ready||b.Dwell<=.0001f)Depart(w,w.DispatchDepot,null,ready);
        }

        public static int UpgradeCost(WorldState w)=>Rules.UpgradePrice*(1+w.Trade.Level);
        public static int UpgradeWood(WorldState w)=>Rules.UpgradeWood*(1+w.Trade.Level);
        public static int UpgradeIron(WorldState w)=>Rules.UpgradeIron*(1+w.Trade.Level);
        public static bool CanPay(WorldState w,Worker p,ItemId item,int count)=>
            (long)p.Pack[item]+w.Trade.Stored(item)>=count;
        internal static void Pay(WorldState w,Worker p,ItemId item,int count)
        {
            int self=Math.Min(count,p.Pack[item]);
            if(self>0)p.Pack.TryRemove(item,self);
            if(count>self)
            {
                w.Trade.Stock[(int)item]-=count-self;
                w.Trade.Revision++;
            }
        }
        [ServerRpc]
        internal static RpcResult UpgradePlatform(RpcContext ctx,int expected)
        {
            var w=ctx.World;var p=ctx.Player;var b=w.Trade;
            if(!Near(w,p))return RpcResult.Reject(Loc.Get("Trade.NotHere"));
            if(b.Level>=Rules.PlatformLimit)return RpcResult.Reject(Loc.Get("Freight.Max"));
            if(expected!=b.Level)return RpcResult.Reject(Loc.Get("Trade.Changed"));
            if(w.Dispatch>0&&w.Dispatch<=WorldQuery.TrainDuration/2)
                return RpcResult.Reject(Loc.Get("Freight.Arriving"));
            int wood=UpgradeWood(w),iron=UpgradeIron(w),money=UpgradeCost(w);
            string price=Loc.Format("Freight.Cost",money,wood,iron);
            if(!CanPay(w,p,ItemId.Wood,wood)||!CanPay(w,p,ItemId.Iron,iron)||w.Money<money)
                return RpcResult.Reject(Loc.Get("Freight.Need") + price);
            if(ctx.IsPreview)return RpcResult.Allow(price);
            Pay(w,p,ItemId.Wood,wood);Pay(w,p,ItemId.Iron,iron);w.Money-=money;
            b.Level++;b.Revision++;
            if(w.Dispatch>0)b.Engine=b.Level;
            string note=Loc.Format("Freight.Expanded",b.Level+1,b.Capacity);
            Farm.Announce(w,note);
            return RpcResult.Success(note);
        }

        [ServerRpc]
        internal static RpcResult SetAutoLoad(RpcContext ctx,bool enabled)
        {
            var w=ctx.World;
            if(!Near(w,ctx.Player))return RpcResult.Reject(Loc.Get("Trade.NotHere"));
            if(w.Trade.Hold!=enabled)return RpcResult.Reject(Loc.Get("Trade.Changed"));
            if(!ctx.IsPreview){w.Trade.Hold=!enabled;w.Trade.Revision++;}
            return RpcResult.Allow(Loc.Get(enabled?"Freight.AutoOn":"Freight.AutoOff"));
        }
        [ServerRpc]
        internal static RpcResult LoadOrder(RpcContext ctx,int expected,bool send)
        {
            var w=ctx.World;var p=ctx.Player;
            if(send?!Near(w,p):!AtStore(w,p))return RpcResult.Reject(Loc.Get(send?"Trade.NotHere":"Trade.ByStore"));
            if(w.Trade.Revision!=expected)return RpcResult.Reject(Loc.Get("Trade.Changed"));
            if(send)
            {
                string result=FarmCommands.SendCargo(w,p,w.DispatchDepot,!ctx.IsPreview,out bool ok);
                return new RpcResult(ok,result);
            }
            int count=0;
            for(int i=0;i<3;i++)
                count+=Math.Min(p.Pack[PackInventory.Crop(i)],Missing(w,i));
            count=Math.Min(count,w.Trade.Free);
            if(count<=0)return RpcResult.Reject(Loc.Get(Full(w)?"Freight.AllHere":
                w.Trade.Free==0?"Freight.Filled":"Freight.NoGoods"));
            int left=count;
            if(!ctx.IsPreview)
            {
                for(int i=0;i<3;i++)
                {
                    ItemId item=PackInventory.Crop(i);
                    int n=Math.Min(left,Math.Min(p.Pack[item],Missing(w,i)));
                    if(n==0)continue;
                    p.Pack.TryRemove(item,n);
                    w.Trade.Stock[(int)item]+=n;
                    left-=n;
                }
                w.Trade.Revision++;
            }
            return RpcResult.Allow(Loc.Format("Freight.Added",count));
        }
    }
}
