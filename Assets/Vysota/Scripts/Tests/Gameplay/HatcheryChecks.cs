using System;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class HatcheryChecks
    {
        static void Check(bool ok,string text)
        {
            if(!ok)throw new InvalidOperationException("Hatchery: "+text);
        }
        static void Act(WorldState w,Worker p,IServerCall cmd,bool valid=true)
        {
            byte[] before=Wire.Encode(w);
            Check(FarmCommands.Preview(w,p.Id,cmd)==valid,cmd+" • "+FarmCommands.Hint(w,p.Id,cmd));
            Check(System.Linq.Enumerable.SequenceEqual(before,Wire.Encode(w)),"preview changed state");
            FarmCommands.Apply(w,p.Id,Wire.RoundTrip(cmd));
            if(!valid)Check(System.Linq.Enumerable.SequenceEqual(before,Wire.Encode(w)),"failed "+cmd+" changed state");
        }
        static WorldState World(out Worker p)
        {
            var w=Farm.Create(7431);
            p=Farm.Join(w,64,"A");
            p.Pack.SetStock(ItemId.Wood,12);p.Pack.SetStock(ItemId.Iron,6);w.Money=230;p.Pack.SetStock(ItemId.Spark,4);p.Pack.SetStock(ItemId.Whale,4);
            p.Pos=new V(0,0,3);
            return w;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check hatchery")]
#endif
        public static void Run()
        {
            var w=World(out var p);
            w.Tamed=3;
            Check(FishBreeding.CountPets(w,MountKind.Whale)==1&&FishBreeding.CountPets(w,MountKind.Spark)==1,"first tamed pair");
            Act(w,p,Requests.Stock(1),false);
            Act(w,p,Requests.Stock(257),false);
            Act(w,p,Requests.FeedRoe(),false);
            Act(w,p,Requests.SellRoe(),false);
            var at=new V(0,0,9);
            w.Money=99;
            Act(w,p,Requests.BuildPen(1, at),false);
            w.Money=230;
            p.Pack.TryAdd(ItemId.SparkPen);p.HoldItem(ItemId.SparkPen);
            Act(w,p,Requests.BuildPen(1, new V(float.NaN,0,9)),false);
            Act(w,p,Requests.BuildPen(1, p.Pos),false);
            Act(w,p,Requests.BuildPen(3, at),false);
            Act(w,p,Requests.BuildPen(1, new V(0,0,12)),false);
            Act(w,p,Requests.BuildPen(1, V.zero),false);
            Act(w,p,Requests.BuildPen(1, at));
            Check(w.Money==230&&p.Pack[ItemId.Wood]==12&&p.Pack[ItemId.Iron]==6&&p.Pack[ItemId.SparkPen]==0&&w.Nursery.Pens.Count==1,"build price");
            Check(!Farm.CanPlace(w,at)&&!Farm.CanPlace(w,at+V.right*3),"blocked plots");
            Act(w,p,Requests.BuildPen(1, at),false);
            Act(w,p,Requests.Stock(2),false);
            Act(w,p,Requests.Stock(1));
            Act(w,p,Requests.Tame(1));
            Act(w,p,Requests.Stock(1),false);
            Check(p.Pack[ItemId.Spark]==2&&w.Nursery.Sparks==2&&FishBreeding.AtHome(w,MountKind.Spark)==3,"stock limit");
            Act(w,p,Requests.DismantlePen(w.Nursery.Pens[0].Id),false);
            var q=Farm.Join(w,65,"B");
            w.Nursery.Sparks--; // Two sparks and a whale can all be ridden by three workers.
            var s=Farm.Join(w,67,"D");
            Act(w,p,Requests.Mount(1));Act(w,q,Requests.Mount(1));
            Act(w,s,Requests.Mount(1),false);
            Check(SkyFishing.Favourite(w,s)==MountKind.Whale,"prefer free species");
            Act(w,s,Requests.Mount(2));
            FishBreeding.HatcheryTick(w,WorldQuery.DayLength);
            Check(FishBreeding.DailyRoe(w)==0&&w.Nursery.Roe==0,"no roe from flying mounts");
            Act(w,p,Requests.SellRoe(),false);
            Act(w,p,Requests.Flight(0, default));
            Act(w,p,Requests.DismantlePen(w.Nursery.Pens[0].Id),false);
            Farm.Leave(w,q.Id);Farm.Leave(w,s.Id);
            w.Nursery.Sparks++;
            Check(FishBreeding.AtHome(w,MountKind.Spark)==3&&FishBreeding.AtHome(w,MountKind.Whale)==1,"return on disconnect");
            FishBreeding.HatcheryTick(w,WorldQuery.DayLength*1.1f);
            Check(w.Nursery.Roe==5&&w.Nursery.Progress>.49f,"accrual");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(copy.Nursery.Roe==5&&copy.Nursery.Pens[0].Pos==at&&copy.Nursery.Sparks==2&&
                copy.Nursery.Progress==w.Nursery.Progress,"snapshot");
            float daily=FishBreeding.DailyRoe(w);
            Act(w,p,Requests.FeedRoe());
            Check(w.Nursery.Rank==1&&w.Nursery.Roe==1&&FishBreeding.DailyRoe(w)>daily,"feed");
            Act(w,p,Requests.SellRoe());
            Check(w.Money==235&&w.Nursery.Roe==0,"sale");
            FishBreeding.HatcheryTick(w,99999);
            Check(w.Nursery.Roe==FishBreeding.RoeCapacity&&w.Nursery.Progress==0,"bounded storage");
            Act(w,p,Requests.FeedRoe());Act(w,p,Requests.FeedRoe());
            Act(w,p,Requests.FeedRoe(),false);
            Check(FishBreeding.DailyRoe(w)*FishBreeding.RoePrice<=50,"economy");
            w=World(out p);
            p.Pack.TryAdd(ItemId.WhalePen);p.HoldItem(ItemId.WhalePen);
            var remote=new V(-81,0,-6);
            p.Pos=remote-V.forward*6;
            Act(w,p,Requests.BuildPen(2, remote),false);
            var delta=at;
            p.Pos=delta-V.forward*6;
            Act(w,p,Requests.BuildPen(2, delta));
            int id=w.Nursery.Pens[0].Id;
            Act(w,p,Requests.DismantlePen(id+1),false);
            Act(w,p,Requests.DismantlePen(id));
            Act(w,p,Requests.DismantlePen(id),false);
            Check(w.Money==230&&p.Pack[ItemId.WhalePen]==1&&w.Nursery.Pens.Count==0&&Farm.CanPlace(w,delta),"dismantle refund");
            Act(w,p,Requests.Stock(2));
            Check(w.Tamed==2&&p.Pack[ItemId.Whale]==3,"first stock");
            Farm.Tick(w,WorldQuery.DayLength*.45f);
            Check(w.Nursery.Roe==1,"simulation tick");

            w=World(out p);
            p.Pack.Tier=PackEconomy.MaxPack;
            w.Money=1200;
            p.Pack.SetStock(ItemId.Spark,0);p.Pack.SetStock(ItemId.Whale,0);
            p.Pack.SetStock(ItemId.Wood,0);p.Pack.SetStock(ItemId.Iron,0);
            p.Pack.TryAdd(ItemId.SparkPen);p.Pack.TryAdd(ItemId.WhalePen);
            PackEconomy.NormalizePack(w,p.Pack);
            for(int i=0;i<2;i++)
            {
                p.HoldItem(i==0?ItemId.SparkPen:ItemId.WhalePen);
                var site=at-V.right*9*i;
                p.Pos=site-V.forward*6;
                Act(w,p,Requests.BuildPen(1+i, site));
            }
            Check(p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0&&w.Nursery.Pens.Count==2,"home pens");
            // Exercise the production cap independently of the available building area.
            for(int i=2;i<FishBreeding.PenLimit;i++)
                w.Nursery.Pens.Add(new FishPen{Id=++w.NextId,Kind=(MountKind)(1+i%2)});
            p.Pack.SetStock(ItemId.Wood,6);p.Pack.SetStock(ItemId.Iron,3);p.Pack.SetStock(ItemId.Spark,9);p.Pack.SetStock(ItemId.Whale,9);
            PackEconomy.NormalizePack(w,p.Pack);
            p.Pack.TryAdd(ItemId.SparkPen);p.HoldItem(ItemId.SparkPen);
            Act(w,p,Requests.BuildPen(1, at),false);
            for(int i=0;i<18;i++)
            {
                float old=FishBreeding.DailyRoe(w);
                Act(w,p,Requests.Stock(1+i%2));
                Check(FishBreeding.DailyRoe(w)>old,"each resident contributes");
            }
            w.Nursery.Rank=FishBreeding.BroodRanks;
            FishBreeding.HatcheryTick(w,WorldQuery.DayLength);
            Check(w.Nursery.Roe==10&&p.Pack[ItemId.Spark]==0&&p.Pack[ItemId.Whale]==0,"shared output cap");
#if UNITY_EDITOR
            Debug.Log("Vysota hatchery checks passed");
#endif
        }
    }
}
