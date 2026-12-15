using UnityEngine;
using V=UnityEngine.Vector3;
namespace Vysota
{
    public static partial class HarvestChecks
    {
        static void Fish()
        {
            var w=Farmstead(out var p,out var q);
            w.Orders=w.BossOrder=1;
            var h=Build(w,p,BuildingKind.Incubator,0,-49.5f);
            var cage=Build(w,p,BuildingKind.Cage,0,-58.5f);
            p.Pos=q.Pos=h.Pos+V.right*3;
            var eggs=NurseryCycle.Request(w,h.Id,BroodAction.Incubate);
            Act(w,p,eggs);Act(w,q,eggs,false);
            var lot=w.Fishery.Find(h.Batch);
            Check(lot.Lesson&&w.Nursery.Roe==0&&w.Works.Starter,"starter batch");
            Farm.Tick(w,40);RoundTrip(w,"eggs");
            Farm.Tick(w,51);
            Check(lot.Stage==LifeStage.Fry,"hatch");
            var sell=NurseryCycle.Request(w,h.Id,BroodAction.Sell);
            Act(w,p,NurseryCycle.Request(w,h.Id,BroodAction.Transfer,FishLine.Spark,cage.Id));
            Act(w,q,sell,false);
            p.Pos=q.Pos=cage.Pos+V.right*3;
            Act(w,q,Requests.Rebuild(cage.Id,default,0,cage.Revision,true),false);
            Farm.Tick(w,45);
            Check(lot.Stage==LifeStage.Waiting&&lot.Progress==0,"hungry brood is safe");
            Act(w,q,NurseryCycle.Request(w,cage.Id,BroodAction.Feed));
            Farm.Tick(w,40);
            Check(lot.Winch>12&&lot.Center.y<0&&lot.Progress>0,"suspended school");
            RoundTrip(w,"submerged");
            Farm.Tick(w,180);
            Check(lot.Stage==LifeStage.Mature&&lot.Winch==0,"ready");
            p.Enter(1,1,0,Access.Flying);p.Car=1;p.Ride=MountKind.Car;
            Act(w,p,NurseryCycle.Request(w,cage.Id,BroodAction.Launch),false);
            p.Pack.SetStock(ItemId.Moon,1);
            Act(w,p,NurseryCycle.Request(w,cage.Id,BroodAction.Launch));
            Check(lot.Premium&&lot.Contract==NurseryCycle.Quote(w,lot,false)+GameRules.Current.Harvest.FlightPremium,"first premium");
            p.Pos=V.right*85+V.up*10;
            Farm.Tick(w,2);
            Check(lot.Followers<lot.Count,"fallen behind");
            p.Pos=lot.Center;
            Farm.Tick(w,4);
            Check(lot.Followers==lot.Count,"regroup");
            RoundTrip(w,"in flight");
            Farm.Leave(w,p.Id);
            Check(lot.Stage==LifeStage.Returning&&lot.Pilot==0,"pilot exit");
            Farm.Tick(w,10);
            Check(lot.Stage==LifeStage.Mature&&lot.Lamp,"recovery without double payment");
            q.Enter(1,1,0,Access.Flying);q.Car=1;
            Act(w,q,NurseryCycle.Request(w,cage.Id,BroodAction.Launch));
            int pay=lot.Contract;int before=w.Money;
            var from=q.Pos;var end=SchoolFlight.Ring(w);
            for(int i=0;i<=160;i++){q.Pos=V.Lerp(from,end,i/160f);Farm.Tick(w,.1f);}
            Farm.Tick(w,3);
            Check(w.Fishery.Delivered==1&&w.Fishery.Sold==1&&w.Money>=before+pay&&cage.Batch==0&&w.Fishery.Batches.Count==0,"one delivery");
            q.Exit();q.Car=0;q.Pos=h.Pos+V.left*3;
            Act(w,q,NurseryCycle.Request(w,h.Id,BroodAction.Incubate),false);
            w.Tamed=1;
            w.Nursery.Roe=2;
            w.Trade.Stock[(int)ItemId.Feed]=2;
            Act(w,q,NurseryCycle.Request(w,h.Id,BroodAction.Incubate,FishLine.Glow));
            Farm.Tick(w,93);
            Act(w,q,NurseryCycle.Request(w,h.Id,BroodAction.Transfer,FishLine.Glow,cage.Id));
            w.Works.Kits|=1<<(int)Kit.AutoFeed;
            Farm.Tick(w,220);
            var live=w.Fishery.Find(cage.Batch);
            Check(live.Line==FishLine.Glow&&live.Stage==LifeStage.Mature&&w.Trade.Stored(ItemId.Feed)==0,"autofeed");
            q.Pos=cage.Pos+V.left*3;
            Act(w,q,NurseryCycle.Request(w,cage.Id,BroodAction.Adopt),false);
            var release=NurseryCycle.Request(w,cage.Id,BroodAction.Sell);
            Act(w,q,release);Act(w,q,release,false);
            Check(FishBreeding.CountPets(w,MountKind.Spark)==1&&w.Fishery.Sold==2,"mount protected");
            RoundTrip(w,"school complete");
        }
    }
}
