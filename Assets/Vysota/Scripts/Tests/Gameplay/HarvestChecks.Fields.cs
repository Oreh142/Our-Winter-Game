using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        static void Crops()
        {
            var w=Farmstead(out var p,out var q);
            var a=w.Works;
            var beds=new Site[12];
            p.Pos=new V(0,0,-40);
            Hold(w,p,ItemId.RyeSeed);
            Act(w,p,Requests.Use(0,Tool.Rye,p.Pos),false);
            Hold(w,p,ItemId.Hoe);
            for(int i=0;i<12;i++)
            {
                V pos=new V((i%3-1)*1.5f,0,-39+(i/3)*1.5f);
                p.Pos=pos+V.back*2;
                Act(w,p,Requests.Use(0,Tool.Hoe,pos));
                beds[i]=w.Sites.Last();
                Act(w,p,Requests.Use(0,Tool.Hoe,pos),false);
            }
            Check(beds.All(b=>b.Kind==SiteKind.Tilled),"soil grid");
            int budget=w.Money;
            p.Pos=q.Pos=TractorActions.TractorHome+V.left*3;
            Act(w,p,Requests.Tractor(default),false);
            Act(w,p,Machinery.Request(w,MachineAction.Buy,1),false);
            Act(w,p,Hauling.Request(w,HaulAction.Hitch),false);
            w.Money=0;
            Act(w,p,Machinery.Request(w,MachineAction.Buy,0),false);
            w.Money=budget;
            for(int i=0;i<=Machinery.Cart;i++)
            {
                if(i>0&&i<=4)Act(w,p,Machinery.Request(w,MachineAction.Select,i),false);
                var buy=Machinery.Request(w,MachineAction.Buy,i);
                Act(w,p,buy);Act(w,q,buy,false);
                Act(w,p,Machinery.Request(w,MachineAction.Buy,i),false);
                budget-=Machinery.Cost(i);
                Check(w.Money==budget&&Machinery.Bought(a,i),"purchase "+i);
            }
            Act(w,p,Requests.Tractor(default));
            void Select(Implement tool)=>Act(w,p,Machinery.Request(w,MachineAction.Select,(int)tool));
            void Lower(bool down)=>Act(w,p,Machinery.Request(w,MachineAction.Lower,down?1:0));
            void Pass(int row,bool wide=false)
            {
                p.Yaw=90;
                float z=beds[row*3].Pos.z+(wide?.75f:0);
                p.Pos=new V(-5,0,z);Farm.Tick(w,.1f);
                Act(w,p,Machinery.Request(w,MachineAction.Select,0),false);
                Lower(true);
                for(int j=0;j<=40;j++)
                {
                    p.Pos=new V(-5+j*.25f,0,z);
                    Farm.Tick(w,.1f);
                }
                Lower(false);
            }
            void Park(){p.Pos=TractorActions.TractorHome;Farm.Tick(w,.1f);}
            Select(Implement.Drill);
            p.Pack.SetStock(ItemId.RyeSeed,14);
            Act(w,p,Machinery.Request(w,MachineAction.Fill));
            Check(Fieldwork.Guide(w,beds[0].Pos,91,out var yaw,out float offset)&&yaw==90&&Mathf.Abs(offset)<.01f,"row guide");
            Pass(0);Pass(0);
            Check(a.Sown==3&&a.Seed[0]==11&&beds[0].Kind==SiteKind.Plot,"single seed");
            Park();Act(w,p,Machinery.Request(w,MachineAction.Upgrade,(int)Kit.Wide));
            Pass(1,true);Pass(3,true);
            Check(a.Sown==12&&a.Seed[0]==2,"wide pass over hand beds");
            Act(w,p,Requests.Flood(beds[0].Id,0),false);
            Park();Select(Implement.Spreader);
            p.Pack.SetStock(ItemId.Fertilizer,6);
            Act(w,p,Machinery.Request(w,MachineAction.Fill));Pass(0,true);
            Check(a.Fertilizer==0&&beds[0].Growth>0&&!beds[0].Watered,"spreader");
            Park();Select(Implement.Tank);
            Act(w,p,Machinery.Request(w,MachineAction.Fill));Pass(0,true);Pass(2,true);
            Check(beds.All(s=>s.Watered)&&a.Water==GameRules.Current.Harvest.DrillCapacity-12,"tank charges once");
            Farm.Tick(w,70);
            Check(beds.All(s=>s.Growth>=1),"watered growth");
            Park();Select(Implement.Header);
            Check(Fieldwork.NeedsPass(beds[2],a),"ripe swath");
            Pass(0,true);Pass(0,true);Pass(2,true);
            Check(a.BinCount==12&&a.Bin[3]==6&&beds.Count(x=>x.Kind==SiteKind.Plot)==6,"capacity and duplicate sweep");
            a.CartAt=p.Pos+V.right*3;
            Act(w,p,Hauling.Request(w,HaulAction.Transfer));
            Farm.Tick(w,2);Pass(2,true);
            Act(w,p,Hauling.Request(w,HaulAction.Transfer));
            Check(a.BinCount==0&&a.CartCount==24&&a.Cart[3]==12&&beds.All(x=>x.Kind==SiteKind.Tilled),"two loads");
            RoundTrip(w,"harvest");
            Farm.Tick(w,2);
            p.Pos=a.CartAt=Freight.Warehouse(w);Farm.Tick(w,.1f);
            Act(w,p,Hauling.Request(w,HaulAction.CartToStore));
            Check(a.Cart[3]==3&&w.Trade.Free==0,"partial unload at capacity");
            w.Trade.Stock[(int)ItemId.Wood]-=3;
            Farm.Tick(w,2);Act(w,p,Hauling.Request(w,HaulAction.CartToStore));
            Check(w.Trade.Stored(ItemId.Straw)==12&&w.Trade.Stored(ItemId.Rye)==24,"unload");
            Act(w,p,Machinery.Request(w,MachineAction.Select,0),false);
        }
        static void Mill()
        {
            var w=Farmstead(out var p,out var q);
            p.Pos=q.Pos=IslandPlan.HomeMill+V.back*3;
            w.Trade.Stock[(int)ItemId.Rye]=4;w.Trade.Stock[(int)ItemId.Beet]=2;
            Act(w,p,Milling.Request(w,0,MillJob.Mash,1),false);
            w.Trade.Hold=true;
            var make=Milling.Request(w,0,MillJob.Mash,1);
            Act(w,p,make);Act(w,q,make,false);
            Check(w.Works.HomeMill.Remaining==1&&w.Trade.Stored(ItemId.Rye)==0,"one charge");
            w.Trade.Stock[(int)ItemId.Syrup]=w.Trade.Free;
            Farm.Tick(w,17);
            Check(w.Works.HomeMill.Blocked&&w.Trade.Stored(ItemId.Feed)==0,"full store");
            RoundTrip(w,"blocked mill");
            w.Trade.Stock[(int)ItemId.Syrup]-=2;
            Farm.Tick(w,30);
            Check(w.Works.HomeMill.Job==MillJob.None&&w.Trade.Stored(ItemId.Feed)==2,"resume once");
            var mill=Build(w,p,BuildingKind.Mill,33,-15);
            p.Pos=mill.Pos+V.right*4;
            p.Pack.SetStock(ItemId.Rye,4);
            Act(w,p,Milling.Request(w,mill.Id,MillJob.Flour,2));
            Act(w,p,Requests.Rebuild(mill.Id,default,0,0,true),false);
            w.Trade.Stock[(int)ItemId.Syrup]=0;
            Farm.Tick(w,30);
            Check(w.Trade.Stored(ItemId.Flour)==2&&p.Pack[ItemId.Rye]==0,"queue and private bag");
        }

        static void Replication()
        {
            var w=Farmstead(out var p,out var q);
            w.Orders=w.BossOrder=1;
            (bool patch,byte[] bytes) frame=default;
            var server=new WorldReplication((id,patch,data)=>frame=(patch,data));
            var client=new WorldReplication(null);
            WorldState peer=null;float time=0;
            void Sync()
            {
                server.Broadcast(w,time+=.1f);
                peer=client.Install(frame.bytes,q.Id,peer==null?null:WorldQuery.Player(peer,q.Id),frame.patch);
                Check(Wire.Encode(peer).SequenceEqual(Wire.Encode(w)),"delta roundtrip "+client.Revision);
            }
            server.Join(q.Id,w);Sync();
            p.Pos=new V(0,0,33);
            Hold(w,p,ItemId.Hoe);
            Act(w,p,Requests.Use(0,Tool.Hoe,new V(0,0,36)));
            var first=w.Sites.Last();
            Hold(w,p,ItemId.RyeSeed);
            Act(w,p,Requests.Use(first.Id,Tool.Rye,first.Pos));
            var h=Build(w,q,BuildingKind.Incubator,0,-48);
            WorldQuery.Player(peer,q.Id).Pos=q.Pos=Freight.Warehouse(w);
            Act(w,q,Market.Request(w,CounterAction.BuyToStore,ItemId.Flour,2));
            Sync();
            // Match the guest's predicted pose to the same input the host received.
            WorldQuery.Player(peer,q.Id).Pos=q.Pos=h.Pos+V.left*4;
            Act(w,q,NurseryCycle.Request(w,h.Id,BroodAction.Incubate));
            first.Watered=true;
            p.Pos=TractorActions.TractorHome+V.right*3;
            Act(w,p,Machinery.Request(w,MachineAction.Buy,0));
            Act(w,p,Machinery.Request(w,MachineAction.Buy,Machinery.Cart));
            w.Works.Cart[1]=4;
            Farm.Tick(w,10);Sync();
            Farm.Tick(w,91);Sync();
            int earned=w.Money;
            Act(w,q,NurseryCycle.Request(w,h.Id,BroodAction.Sell));
            Check(w.Money>earned,"fry sale");
            Sync();
            var receiver=new WorldReplication(null);
            server.Remove(q.Id);
            Farm.Leave(w,q.Id);
            var crew=Farm.Join(w,177,"Rejoined","second");
            Check(crew.Pack[ItemId.Wood]==q.Pack[ItemId.Wood]&&crew.Pack[ItemId.Feed]==q.Pack[ItemId.Feed],"reconnect cargo");
            server.Join(crew.Id,w);server.Broadcast(w,time+1);
            var late=receiver.Install(frame.bytes,crew.Id,null,frame.patch);
            Check(!frame.patch&&Wire.Encode(w).SequenceEqual(Wire.Encode(late)),"late join from snapshot");
            RoundTrip(late,"replication");
        }
    }
}
