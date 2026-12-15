using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        // Check an unassisted route from an empty till to a fitted tractor.
        // The worker is moved to each site. Only real actions grant items and cash.
        static void EarnTractor()
        {
            var w=Farm.Create(1035);
            var p=Farm.Join(w,34,"Forester");
            var a=w.Works;
            int starter=p.Pack[ItemId.Wood],saplings=p.Pack[ItemId.Sapling];
            int price=Machinery.Cost(0)+Machinery.Cost((int)Implement.Drill)+Machinery.Cost((int)Implement.Header);
            Check(w.Money==0&&!a.HasTractor&&a.Tool==Implement.None,"no free equipment");
            int timber=0,trees=0;
            foreach(var tree in w.Sites.Where(s=>s.Kind==SiteKind.Tree&&s.Pos.magnitude>34).Take(36).ToArray())
            {
                p.Pos=tree.Pos-tree.Pos.normalized*2;
                Hold(w,p,ItemId.Axe);
                for(int n=Forestry.TreeCuts(tree);n>0;n--)
                {
                    Act(w,p,Requests.ChopTree(tree.Id));
                    Farm.Tick(w,Forestry.ChopInterval+.08f);
                }
                Hold(w,p,ItemId.Sapling);
                Act(w,p,Requests.PlantTree(tree.Pos));
                trees++;
                if(trees%3!=0)continue;
                p.Pos=Freight.Warehouse(w)+V.back*3;
                int lot=p.Pack[ItemId.Wood]-starter;
                int expected=w.Money+Market.Quote(w.Trade,ItemId.Wood,lot);
                Act(w,p,Market.Request(w,CounterAction.Sell,ItemId.Wood,lot));
                int surplus=p.Pack[ItemId.Sapling]-saplings;
                Check(surplus==6,"two spare saplings per tree");
                expected+=Market.Quote(w.Trade,ItemId.Sapling,surplus);
                Act(w,p,Market.Request(w,CounterAction.Sell,ItemId.Sapling,surplus));
                timber+=lot;
                Check(w.Money==expected&&p.Pack[ItemId.Wood]==starter&&p.Pack[ItemId.Sapling]==saplings,"sell and replant");
                if(w.Money>=price)break;
            }
            int gross=w.Money;
            Check(gross>=price,"reachable tractor");
            p.Pos=TractorActions.TractorHome+V.left*3;
            Act(w,p,Machinery.Request(w,MachineAction.Buy,Machinery.Tractor));
            Check(a.HasTractor&&a.Tool==Implement.None&&!a.Owns(Implement.Drill)&&!a.Owns(Implement.Header),"bare delivery");
            foreach(var tool in new[]{Implement.Drill,Implement.Header})
            {
                Act(w,p,Machinery.Request(w,MachineAction.Select,(int)tool),false);
                Act(w,p,Machinery.Request(w,MachineAction.Buy,(int)tool));
                Act(w,p,Machinery.Request(w,MachineAction.Select,(int)tool));
            }
            Check(a.Tool==Implement.Header&&w.Money==gross-price,"funded equipment");
            RoundTrip(w,"earned tractor and replanting");
            Debug.Log("Vysota earned tractor | replanted "+trees+" | timber "+timber+" | revenue "+gross+" | cost "+price);
        }

        // Scripted poses, ordinary starter inventory and simulated seconds. This is a
        // progression regression, not a human completion time or a test of steering.
        static void TwoShifts(int count)
        {
            var w=Farm.Create(829+count);
            var crew=Enumerable.Range(0,count).Select(i=>Farm.Join(w,(ulong)(i+1),"Member "+i)).ToArray();
            var driver=crew[0];var gardener=crew[1%count];var builder=crew[2%count];var keeper=crew[3%count];
            float elapsed=0;
            void Advance(float seconds)
            {
                Farm.Tick(w,seconds);
                elapsed+=seconds;
            }
            Check(w.Money==0&&w.Trade.Used==0&&w.Nursery.Roe==0,"new game");
            Advance(12);
            var row=new[]{
                FarmChecks.Plant(w,gardener,Tool.Rye,V.left*1.5f),
                FarmChecks.Plant(w,gardener,Tool.Rye,V.zero),
                FarmChecks.Plant(w,gardener,Tool.Beet,V.right*1.5f)
            };
            gardener.Pos=V.back*2;
            Hold(w,gardener,ItemId.WateringCan);
            foreach(var bed in row)Act(w,gardener,Requests.Use(bed.Id,Tool.WateringCan,bed.Pos));
            Advance(56);
            Hold(w,gardener,ItemId.Sickle);
            foreach(var bed in row)Act(w,gardener,Requests.Use(bed.Id,Tool.Sickle,bed.Pos));
            Check(row.All(b=>b.Kind==SiteKind.Tilled)&&w.Works.Equipment==0,"starter without machinery");
            Advance(7);
            gardener.Pos=Freight.Warehouse(w)+V.left*3;
            Act(w,gardener,Requests.LoadOrder(w.Trade.Revision,false));
            Advance(.15f);
            Check(w.Orders==1&&w.Trade.LastPay==10&&w.Trade.Stored(ItemId.Rye)==0&&w.Trade.Stored(ItemId.Beet)==0,
                "starter order without purchases");
            var scrap=w.Sites.First(s=>s.Kind==SiteKind.Scrap);
            builder.Pos=scrap.Pos+V.back;
            Act(w,builder,Requests.Use(scrap.Id,Tool.Empty,scrap.Pos));
            foreach(byte code in new byte[]{1,1,1,2,3,3,10,11})
            {
                int station=Production.RecipeTable(code);
                var table=WorldQuery.FindSite(w,w.Workshop.Home[station-1]);
                builder.Pos=table.Pos+V.back*2;
                Act(w,builder,Requests.Produce(table.Id,code));
            }
            var incubator=Build(w,builder,BuildingKind.Incubator,0,-48,fixture:false);
            var cage=Build(w,builder,BuildingKind.Cage,0,-58.5f,fixture:false);
            Check(!incubator.Grant&&!cage.Grant&&w.Money==10,"crafted nursery");
            Advance(22);
            keeper.Pos=incubator.Pos+V.back*3;
            int water=keeper.Water;
            Act(w,keeper,NurseryCycle.Request(w,incubator.Id,BroodAction.Incubate));
            Check(keeper.Water==water-1,"watering can supplies water");
            Advance(WorldQuery.TrainDuration+TrainIncursions.IncursionLength+15);
            Check(w.BossOrder==1&&w.Incursion<=0&&keeper.Hp>0,"unattended incubation through arrival");
            keeper.Pos=incubator.Pos+V.back*3;
            Act(w,keeper,NurseryCycle.Request(w,incubator.Id,BroodAction.Transfer,FishLine.Spark,cage.Id));
            Advance(8);
            keeper.Pos=cage.Pos+V.forward*3;
            Act(w,keeper,NurseryCycle.Request(w,cage.Id,BroodAction.Feed));
            Advance(105);
            RoundTrip(w,"shift "+count+" growing");
            Advance(120);
            int cash=w.Money;
            var amount=NurseryCycle.Quote(w,w.Fishery.Find(cage.Batch),false);
            var sale=NurseryCycle.Request(w,cage.Id,BroodAction.Sell);
            Act(w,keeper,sale);
            Act(w,keeper,sale,false);
            Check(w.Fishery.Sold==1&&w.Money==cash+amount&&elapsed<2*WorldQuery.DayLength,
                "first school from a new farm");
            Advance(2*WorldQuery.DayLength-elapsed+.5f);
            Check(w.Day==3&&w.Orders==1&&w.BossOrder==1&&w.Trade.Departures>1&&w.Fishery.Batches.Count==0,
                "two complete shifts, empty trains");
            RoundTrip(w,"two shifts "+count);
            Debug.Log("Vysota starter shifts passed | players "+count+" | deliveries "+w.Orders+" | departures "+
                w.Trade.Departures+" | school "+amount+" | balance "+w.Money);
        }
    }
}
