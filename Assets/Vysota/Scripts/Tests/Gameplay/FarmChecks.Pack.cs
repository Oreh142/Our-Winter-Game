using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        static void CheckPack()
        {
            var w=Farm.Create(81);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            Check(PackEconomy.PackCapacity(p.Pack)==32 && p.Pack.Load==4,"starter pack");
            var expand=Requests.Craft(Tool.Pack);
            Check(!FarmCommands.Preview(w,p.Id,expand),"insufficient upgrade cost");
            p.Pack.SetStock(ItemId.Wood,4);
            p.Pack.SetStock(ItemId.Iron,3);
            p.Pack.SetCrops(5,3,1);
            p.Pack.SetStock(ItemId.Spark,2);
            p.Pack.SetStock(ItemId.Whale,1);
            Check(PackEconomy.PackSale(w,p.Pack)==16 && w.Money==0 && p.Pack.Load==19,"sale quote");
            Check(!FarmCommands.Preview(w,q.Id,Requests.Sell()),"guest cannot sell host stock");
            Act(w,p,Requests.Sell());
            Check(FarmCommands.Ready(w,p.Pack) && p.Pack.Load==13 && w.Money==16 && PackEconomy.PackSale(w,p.Pack)==0,"protected reserves");
            Check(!FarmCommands.Preview(w,p.Id,expand),"first sale cannot pay for upgrade");
            w.Money=PackEconomy.FirstPackCost+8;
            Check(FarmCommands.Preview(w,p.Id,expand) && p.Pack.Tier==0,"upgrade quote");
            Act(w,p,Requests.Craft(Tool.Pack));
            Check(p.Pack[ItemId.Wood]==1 && p.Pack[ItemId.Iron]==1 && w.Money==8 && PackEconomy.PackCapacity(p.Pack)==48,"first upgrade");
            p.Pack.SetStock(ItemId.Wood,6);
            p.Pack.SetStock(ItemId.Iron,4);
            w.Money=PackEconomy.SecondPackCost;
            Check(PackEconomy.PackSale(w,p.Pack)==0,"keep second upgrade materials");
            Check(!FarmCommands.Preview(w,q.Id,expand),"guest cannot spend host materials");
            Act(w,p,Requests.Craft(Tool.Pack));
            Check(p.Pack[ItemId.Wood]==0 && p.Pack[ItemId.Iron]==0 && w.Money==0 && PackEconomy.PackCapacity(p.Pack)==72,"second upgrade");
            p.Pack.SetStock(ItemId.Wood,12);p.Pack.SetStock(ItemId.Iron,12);
            w.Money=50;
            FarmCommands.Apply(w,p.Id,expand);
            Check(p.Pack.Tier==PackEconomy.MaxPack && w.Money==50 && p.Pack[ItemId.Wood]==12 && p.Pack[ItemId.Iron]==12,"upgrade cap");
        }

        static void CheckOverflow()
        {
            var w=Farm.Create(2);
            var p=Farm.Join(w,1,"A");
            p.Pack.SetStock(ItemId.Wood,40);
            p.Pack.SetStock(ItemId.Iron,11);
            p.Pack.SetCrops(5,3,1);
            p.Pack.SetStock(ItemId.Whale,1);
            PackEconomy.NormalizePack(w,p.Pack);
            Check(w.Money==29 && p.Pack[ItemId.Wood]==11 && p.Pack.Load==32 && FarmCommands.Ready(w,p.Pack),"excess cargo payout");
            PackEconomy.AddCatch(w,p.Pack,false);
            PackEconomy.AddCatch(w,p.Pack,true);
            Check(w.Money==38 && p.Pack[ItemId.Spark]==0 && p.Pack[ItemId.Whale]==1,"auto-sell catch");
            var log=w.Sites.Find(s=>s.Kind==SiteKind.Stump);
            p.Pos=log.Pos;
            Act(w,p,Requests.Use(log.Id, default, default));
            Check(w.Money==41 && p.Pack[ItemId.Wood]==11 && p.Pack.Load==32,"sell excess wood");
            // A full bag of fish must never block a harvest needed for the train.
            p.Pack.SetStock(ItemId.Wood,4); p.Pack.SetStock(ItemId.Iron,3);
            p.Pack.SetStock(ItemId.Whale,25);
            p.Pack.SetCrops(0,0,0);
            p.Pos=Vector3.zero;
            Plant(w,p,Tool.Rye,Vector3.zero);
            Plant(w,p,Tool.Rye,Vector3.left*1.5f);
            Plant(w,p,Tool.Beet,Vector3.right*1.5f);
            int sale=w.Money+Market.Quote(w.Trade,ItemId.Whale,6);
            foreach(var s in w.Sites.ToArray())
            {
                if(s.Kind!=SiteKind.Plot || s.Crop==Tool.Moon) continue;
                s.Growth=1;
                Act(w,p,Requests.Use(s.Id, default, default));
            }
            Check(p.Pack[ItemId.Whale]==19 && w.Money==sale && sale<77 && p.Pack.Load==32 && FarmCommands.Ready(w,p.Pack),"prioritise contract");
            // Stress each tier and the rolling contract quantities with old over-cap balances.
            for(int i=0;i<100;i++)
            {
                p.Pack.Tier=i%3;
                w.Orders=i;
                ItemStack[] delivery = {
                    new(ItemId.Wood,100),new(ItemId.Iron,100),new(ItemId.Spark,100),new(ItemId.Whale,100),
                    new(ItemId.Rye,100),new(ItemId.Beet,100),new(ItemId.Moon,100)
                };
                Check(PackEconomy.Receive(w,p.Pack,delivery,true,out _),"large delivery");
                Check(FarmCommands.Ready(w,p.Pack) && p.Pack.Load==PackEconomy.PackCapacity(p.Pack),"contract always fits");
            }
        }
    }
}
