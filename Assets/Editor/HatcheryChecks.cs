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
        static void Act(WorldState w,Worker p,Verb verb,int target=0,V point=default,bool valid=true)
        {
            var cmd=new FarmCommand{Action=verb,Target=target,Point=point};
            byte[] before=Wire.Encode(w);
            Check(FarmCommands.Preview(w,p.Id,cmd)==valid,verb+" • "+FarmCommands.Hint(w,p.Id,cmd));
            Check(System.Linq.Enumerable.SequenceEqual(before,Wire.Encode(w)),"preview changed state");
            FarmCommands.Apply(w,p.Id,Wire.Decode<FarmCommand>(Wire.Encode(cmd)));
            if(!valid)Check(System.Linq.Enumerable.SequenceEqual(before,Wire.Encode(w)),"failed "+verb+" changed state");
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
            Check(FishBreeding.CountPets(w,MountKind.Whale)==1&&FishBreeding.CountPets(w,MountKind.Spark)==1,"legacy ownership");
            Act(w,p,Verb.Stock,1,valid:false);
            Act(w,p,Verb.Stock,257,valid:false);
            Act(w,p,Verb.FeedRoe,valid:false);
            Act(w,p,Verb.SellRoe,valid:false);
            var at=new V(0,0,9);
            w.Money=99;
            Act(w,p,Verb.BuildPen,1,at,false);
            w.Money=230;
            Act(w,p,Verb.BuildPen,1,new V(float.NaN,0,9),false);
            Act(w,p,Verb.BuildPen,1,p.Pos,false);
            Act(w,p,Verb.BuildPen,3,at,false);
            Act(w,p,Verb.BuildPen,1,new V(0,0,12),false);
            Act(w,p,Verb.BuildPen,1,V.zero,false);
            Act(w,p,Verb.BuildPen,1,at);
            Check(w.Money==130&&p.Pack[ItemId.Wood]==6&&p.Pack[ItemId.Iron]==3&&w.Nursery.Pens.Count==1,"build price");
            Check(!Farm.CanPlace(w,at)&&!Farm.CanPlace(w,at+V.right*3),"blocked plots");
            Act(w,p,Verb.BuildPen,1,at,false);
            Act(w,p,Verb.Stock,2,valid:false);
            Act(w,p,Verb.Stock,1);
            Act(w,p,Verb.Tame,1);
            Act(w,p,Verb.Stock,1,valid:false);
            Check(p.Pack[ItemId.Spark]==2&&w.Nursery.Sparks==2&&FishBreeding.AtHome(w,MountKind.Spark)==3,"stock limit");
            Act(w,p,Verb.DismantlePen,w.Nursery.Pens[0].Id,valid:false);
            var q=Farm.Join(w,65,"Б");
            w.Nursery.Sparks--; // Two sparks and a whale can all be ridden by three workers.
            var s=Farm.Join(w,67,"Г");
            Act(w,p,Verb.Mount,1);Act(w,q,Verb.Mount,1);
            Act(w,s,Verb.Mount,1,valid:false);
            Check(SkyFishing.Favourite(w,s)==MountKind.Whale,"prefer free species");
            Act(w,s,Verb.Mount,2);
            FishBreeding.HatcheryTick(w,WorldQuery.DayLength);
            Check(FishBreeding.DailyRoe(w)==0&&w.Nursery.Roe==0,"no roe from flying mounts");
            Act(w,p,Verb.SellRoe,valid:false);
            Act(w,p,Verb.Flight);
            Act(w,p,Verb.DismantlePen,w.Nursery.Pens[0].Id,valid:false);
            Farm.Leave(w,q.Id);Farm.Leave(w,s.Id);
            w.Nursery.Sparks++;
            Check(FishBreeding.AtHome(w,MountKind.Spark)==3&&FishBreeding.AtHome(w,MountKind.Whale)==1,"return on disconnect");
            FishBreeding.HatcheryTick(w,WorldQuery.DayLength*1.1f);
            Check(w.Nursery.Roe==5&&w.Nursery.Progress>.49f,"accrual");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(copy.Nursery.Roe==5&&copy.Nursery.Pens[0].Pos==at&&copy.Nursery.Sparks==2&&
                copy.Nursery.Progress==w.Nursery.Progress,"snapshot");
            float daily=FishBreeding.DailyRoe(w);
            Act(w,p,Verb.FeedRoe);
            Check(w.Nursery.Rank==1&&w.Nursery.Roe==1&&FishBreeding.DailyRoe(w)>daily,"feed");
            Act(w,p,Verb.SellRoe);
            Check(w.Money==135&&w.Nursery.Roe==0,"sale");
            FishBreeding.HatcheryTick(w,99999);
            Check(w.Nursery.Roe==FishBreeding.RoeCapacity&&w.Nursery.Progress==0,"bounded storage");
            Act(w,p,Verb.FeedRoe);Act(w,p,Verb.FeedRoe);
            Act(w,p,Verb.FeedRoe,valid:false);
            Check(FishBreeding.DailyRoe(w)*FishBreeding.RoePrice<=50,"economy");
            w=World(out p);
            p.Pos=IslandPlots.IslandCenter(1)+V.forward*.5f;
            var delta=IslandPlots.IslandCenter(1)+V.forward*4.5f;
            Act(w,p,Verb.BuildPen,2,delta,false);
            w.Islands=1;
            foreach(int n in new[]{0,1})
            {
                var parking=IslandGarages.IslandParking(1,n);
                p.Pos=parking+V.forward*5;
                Act(w,p,Verb.BuildPen,2,parking,false);
            }
            p.Pos=delta-V.forward*6;
            Act(w,p,Verb.BuildPen,2,delta);
            int id=w.Nursery.Pens[0].Id;
            Act(w,p,Verb.DismantlePen,id+1,valid:false);
            Act(w,p,Verb.DismantlePen,id);
            Act(w,p,Verb.DismantlePen,id,valid:false);
            Check(w.Money==180&&w.Nursery.Pens.Count==0&&Farm.CanPlace(w,delta),"dismantle refund");
            Act(w,p,Verb.Stock,2);
            Check(w.Tamed==2&&p.Pack[ItemId.Whale]==3,"first stock");
            Farm.Tick(w,WorldQuery.DayLength*.45f);
            Check(w.Nursery.Roe==1,"simulation tick");

            w=World(out p);
            w.Islands=63;
            p.Pack.Tier=PackEconomy.MaxPack;
            w.Money=1200;
            p.Pack.SetStock(ItemId.Spark,0);p.Pack.SetStock(ItemId.Whale,0);
            p.Pack.SetStock(ItemId.Wood,FishBreeding.PenWood*FishBreeding.PenLimit);
            p.Pack.SetStock(ItemId.Iron,FishBreeding.PenIron*FishBreeding.PenLimit);
            PackEconomy.NormalizePack(w,p.Pack);
            for(int i=0;i<FishBreeding.PenLimit;i++)
            {
                var site=i==0?at:i==1?at-V.right*9:IslandPlots.IslandCenter(i-1)+V.forward*4.5f;
                p.Pos=site-V.forward*6;
                Act(w,p,Verb.BuildPen,1+i%2,site);
            }
            Check(p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0&&w.Nursery.Pens.Count==FishBreeding.PenLimit,"all plots");
            p.Pack.SetStock(ItemId.Wood,6);p.Pack.SetStock(ItemId.Iron,3);p.Pack.SetStock(ItemId.Spark,9);p.Pack.SetStock(ItemId.Whale,9);
            PackEconomy.NormalizePack(w,p.Pack);
            Act(w,p,Verb.BuildPen,1,at,false);
            for(int i=0;i<18;i++)
            {
                float old=FishBreeding.DailyRoe(w);
                Act(w,p,Verb.Stock,1+i%2);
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
