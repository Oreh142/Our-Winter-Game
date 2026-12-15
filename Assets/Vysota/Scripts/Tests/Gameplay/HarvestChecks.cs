using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        static void Check(bool valid,string detail)
        {
            if(!valid)throw new InvalidOperationException("Harvest: "+detail);
        }
        static void Act(WorldState w,Worker p,IServerCall request,bool allow=true)
        {
            var before=Wire.Encode(w);
            var result=FarmCommands.Evaluate(w,p.Id,request);
            Check(before.SequenceEqual(Wire.Encode(w)),"preview mutated "+request);
            Check(result.Allowed==allow,request+" | "+result.Hint);
            var actual=FarmCommands.Apply(w,p.Id,Wire.RoundTrip(request),default);
            Check(actual.Allowed==allow,"apply "+request);
            if(!allow)Check(before.SequenceEqual(Wire.Encode(w)),"refusal mutated "+request);
        }
        static WorldState Farmstead(out Worker p,out Worker q)
        {
            var w=Farm.Create(46);
            p=Farm.Join(w,83,"First","first");
            q=Farm.Join(w,97,"Helper","second");
            p.Pos=Freight.Warehouse(w);
            q.Pos=WorldQuery.Depot;
            w.Money=1000;
            w.Trade.Stock[(int)ItemId.Wood]=31;
            w.Trade.Stock[(int)ItemId.Iron]=16;
            return w;
        }
        static void Hold(WorldState w,Worker p,ItemId item)
        {
            Check(p.Pack[item]>0,"missing "+item);
            Act(w,p,PackInventory.QuickSelect(p.Pack,p.Pack.Find(item)));
            Check(p.Pack.Held.Id==item,"held "+item);
        }
        static Worksite Build(WorldState w,Worker p,BuildingKind kind,float x,float z,int turn=0,bool fixture=true)
        {
            var where=new V(x,0,z);
            var item=IslandPlan.Item(kind);
            if(fixture)p.Pack.SetStock(item,1);
            Hold(w,p,item);
            p.Pos=where+V.right*(x>0?-5:5);
            Act(w,p,Construction.Plan(w,kind,where,turn));
            return w.Works.Find(w.NextId);
        }
        static void RoundTrip(WorldState w,string label)
        {
            var bytes=Wire.Encode(w);
            var copy=Wire.Decode<WorldState>(bytes);
            FarmLayout.CheckWorld(copy);
            Check(Wire.Encode(copy).SequenceEqual(bytes),"snapshot "+label);
            var path=Path.Combine(Path.GetTempPath(),"Harvest-"+Guid.NewGuid()+".vys");
            try
            {
                FarmSave.Save(w,path);
                var loaded=FarmSave.Load(path);
                Check(Wire.Encode(loaded).SequenceEqual(bytes),"save "+label);
            }
            finally {if(File.Exists(path))File.Delete(path);}
        }
        public static void Run()
        {
            Prices();CraftAndPlace();ReservedWheat();Barn();GarageDelivery();Coupling();Schedule();Building();Relocate();Meadows();Crops();Plough();Mill();Fish();Replication();
            EarnTractor();TwoShifts(1);TwoShifts(2);TwoShifts(4);
            Debug.Log("Vysota Harvest passed | market, logistics, construction, field, mill, hatchery, multiplayer");
        }
        static void Prices()
        {
            var w=Farmstead(out var p,out var q);
            var item=ItemId.Feed;var t=w.Trade;
            int high=Market.Quote(t,item,10,true),start=w.Money;
            w.Money=high;
            Check(Market.MaxLot(w,p,item,true)==10&&Market.MaxLot(w,p,item,false)==0,"maximum affordable lot");
            w.Money=start;
            var req=Market.Request(w,CounterAction.Buy,item,10);
            Act(w,p,req);
            Check(w.Money==start-high&&p.Pack[item]==10&&Market.Index(t,item)>100,"demand");
            Act(w,q,req,false);
            int back=Market.Quote(t,item,10);
            Act(w,p,Market.Request(w,CounterAction.Sell,item,10));
            Check(high>back&&w.Money==start-high+back&&Market.Index(t,item)==100,"no round trip profit");
            Act(w,p,Market.Request(w,CounterAction.BuyToStore,ItemId.Moon,4));
            var take=Market.Request(w,CounterAction.Withdraw,ItemId.Moon,4);
            Act(w,q,take);Act(w,p,take,false);
            Check(q.Pack[ItemId.Moon]==4&&p.Pack[ItemId.Moon]==0,"single owner");
            Act(w,p,Requests.Exchange(CounterAction.Sell,ItemId.Roe,-1,-1,t.Revision),false);
            Act(w,p,Requests.Exchange((CounterAction)255,item,1,0,t.Revision),false);
            Act(w,p,Requests.Exchange(CounterAction.Buy,(ItemId)666,1,0,t.Revision),false);
            Act(w,p,Market.Request(w,CounterAction.Deposit,ItemId.School,1),false);
            Act(w,p,Market.Request(w,CounterAction.Buy,ItemId.Wood,33),false);
            Act(w,p,Requests.Exchange(CounterAction.Buy,item,2,0,t.Revision),false);
            Act(w,p,Market.Request(w,CounterAction.BuyToStore,item,35),false);
            q.Pos=Farm.Spawn;Act(w,q,Market.Request(w,CounterAction.Sell,ItemId.Moon,4),false);
            p.Pack.SetStock(item,16);
            int earlier=Market.Price(t,item);
            Act(w,p,Market.Request(w,CounterAction.Sell,item,16));
            Check(Market.Price(t,item)<earlier&&t.Trend[(int)item]<0,"glut");
            var clone=Wire.Decode<WorldState>(Wire.Encode(w));
            Farm.Tick(w,71);Farm.Tick(clone,71);
            Check(t.Period==1&&t.Supply.SequenceEqual(clone.Trade.Supply)&&t.Demand.SequenceEqual(clone.Trade.Demand),"deterministic prices");
            Check(t.Demand.Any(x=>x!=0),"local changes");
            RoundTrip(w,"market");
        }
        static void Schedule()
        {
            var w=Farmstead(out var p,out var q);
            int total=w.Money;
            var t=w.Trade;
            p.Pack.SetStock(ItemId.Rye,3);
            Act(w,p,Requests.LoadOrder(t.Revision,false));
            Farm.Tick(w,t.Dwell+.25f);
            Check(t.EmptyTrip&&t.Departures==1&&w.Dispatch>47&&w.Orders==0&&w.Money==total&&t.Stored(ItemId.Rye)==3,"empty and untouched");
            int old=t.Capacity;
            var upgrade=Requests.UpgradePlatform(0);
            Act(w,p,upgrade);Act(w,q,upgrade,false);
            Check(t.Engine==1&&t.Level==1&&t.Capacity>old&&FarmCommands.Required(w,Tool.Rye)>4,"incoming larger train");
            Act(w,p,Requests.SetAutoLoad(false));
            q.Pack.SetStock(ItemId.Rye,12);q.Pack.SetStock(ItemId.Beet,9);
            var load=Requests.LoadOrder(t.Revision,false);
            Act(w,q,load);Act(w,p,load,false);
            Check(Freight.Full(w)&&!TrainIncursions.Incoming(w),"preload");
            Act(w,p,Requests.LoadOrder(t.Revision,true),false);
            Farm.Tick(w,WorldQuery.TrainDuration+1);
            Check(w.Incursion==0&&Freight.Standing(w)&&w.Orders==0&&Freight.Full(w),"hold");
            int due=Freight.Reward(w);
            Check(due>10,"premium for large train");
            Act(w,p,Requests.SetAutoLoad(true));
            Farm.Tick(w,.2f);
            Check(t.Departures==2&&w.Orders==1&&w.Money==total-GameRules.Current.Harvest.UpgradePrice+due&&
                t.Stored(ItemId.Rye)==0&&t.Stored(ItemId.Beet)==0&&!t.EmptyTrip,"automatic exact load");
            Farm.Tick(w,50);
            Check(w.Incursion>0&&w.BossOrder==1,"one encounter for paid order");
            Farm.Tick(w,GameRules.Current.Harvest.StopSeconds+TrainIncursions.IncursionLength+50);
            Check(w.Orders==1&&w.Incursion<=0&&w.BossOrder==1&&t.Departures>=3,"no encounter on empty repeat");
            w=Farmstead(out p,out q);
            p.Pack.SetStock(ItemId.Beet,2);w.Trade.Stock[(int)ItemId.Rye]=8;
            var send=Requests.LoadOrder(w.Trade.Revision,true);
            Act(w,p,send);Act(w,q,send,false);
            Check(w.Trade.Stored(ItemId.Rye)==4&&p.Pack[ItemId.Beet]==0&&w.Orders==1&&w.Money==1010,"mixed manual order");
            RoundTrip(w,"departing");
        }
        static void Building()
        {
            var w=Farmstead(out var p,out var q);
            Check(!w.Sites.Any(s=>s.Kind is SiteKind.Plot or SiteKind.Tilled)&&!w.Works.HasTractor,"fresh island");
            var pos=new V(0,0,-36);
            p.Pos=q.Pos=pos+V.right*5;
            Act(w,p,Construction.Plan(w,BuildingKind.Field,pos,0),false);
            Act(w,p,Construction.Plan(w,BuildingKind.Pipe,pos,0),false);
            Act(w,p,Construction.Plan(w,BuildingKind.Mill,pos,1),false);
            int cap=w.Trade.Capacity;
            foreach(var who in new[]{p,q}){who.Pack.SetStock(ItemId.BarnKit,1);Hold(w,who,ItemId.BarnKit);}
            Act(w,p,Construction.Plan(w,BuildingKind.Barn,pos,6),false);
            Act(w,p,Requests.Blueprint(BuildingKind.Barn,new V(float.NaN,0,1),0,w.Works.LayoutRevision),false);
            Act(w,p,Construction.Plan(w,BuildingKind.Barn,WorldQuery.Depot,0),false);
            var req=Construction.Plan(w,BuildingKind.Barn,pos+V.right*.3f,1);
            Act(w,p,req);Act(w,q,req,false);
            var b=w.Works.Buildings.Single();
            Check(b.Pos==pos&&b.Turn==1&&!Farm.CanPlace(w,pos)&&w.Trade.Capacity>cap,"placed from hand");
            Act(w,q,Construction.Plan(w,BuildingKind.Barn,pos,0),false);
            Act(w,q,Requests.Rebuild(b.Id,pos+V.right*11,0,b.Revision,false),false);
            var remove=Construction.Take(PlanTarget.Find(w,b.Id));
            w.Trade.Stock[(int)ItemId.Moon]=cap;
            Act(w,p,remove,false);
            w.Trade.Stock[(int)ItemId.Moon]=0;
            Act(w,p,remove);Act(w,q,remove,false);
            Check(w.Money==1000&&p.Pack[ItemId.BarnKit]==1&&q.Pack[ItemId.BarnKit]==1&&w.Trade.Capacity==cap,"one refund");
            RoundTrip(w,"moved");
        }
    }
}
