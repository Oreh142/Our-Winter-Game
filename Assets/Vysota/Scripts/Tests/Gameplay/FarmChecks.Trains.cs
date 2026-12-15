using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        static void CheckTimetable()
        {
            bool shortWait=false,longWait=false;
            for(int seed=-50;seed<50;seed++)
            {
                var w=Farm.Create(seed);
                Check(TrainIncursions.NextLeviathan(w)==3 && TrainIncursions.NextInfected(w)==1 && TrainIncursions.Infected(w,1) && TrainIncursions.Infected(w,2) && TrainIncursions.Infected(w,3),"first three trains");
                w.Orders=3;
                Check(TrainIncursions.NextLeviathan(w) is 10 or 11,"alternating leaders");
                shortWait|=TrainIncursions.NextInfected(w)==6;
                longWait|=TrainIncursions.NextInfected(w)==7;
                for(int n=0;n<128;n++)
                {
                    int next=TrainIncursions.NextInfected(w);
                    Check(next>=w.Orders+3 && next<=w.Orders+5 && TrainIncursions.Infected(w,next),"seeded gap");
                    w.Orders=next;
                    w.Dispatch=WorldQuery.TrainDuration;
                    Check(TrainIncursions.NextInfected(w)==next,"in-flight order counted");
                    w.Dispatch=0;
                }
                w.BossOrder=w.Orders=424242;
                int nextOrder=TrainIncursions.NextInfected(w);
                Check(nextOrder>424242 && nextOrder<=424247,"late order");
            }
            Check(shortWait && longWait,"varying schedules");
        }

        static void CheckIncursion()
        {
            var w=Farm.Create(7);
            var p=Farm.Join(w,1,"A");
            p.Pos=WorldQuery.Depot;
            w.Orders=3;w.BossOrder=2;
            w.Dispatch=8.1f;
            w.Time=WorldQuery.DayLength-10;
            Farm.Tick(w,.2f);
            Check(TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains(Loc.Get("Enemy.Leviathan")),"infected train");
            Farm.Tick(w,7.8f);
            Check(w.Beasts.Count==0 && w.Incursion==0,"arrival not early");
            Farm.Tick(w,.2f);
            Check(w.BossOrder==3 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.z>15),"landing near platform");
            int last=w.NextId;
            for(int i=0;i<3;i++) p.Pack.SetStock(PackInventory.Crop(i),FarmCommands.Required(w,(Tool)i));
            Check(!TrainIncursions.CanDispatch(w,p.Pack) && !FarmCommands.Preview(w,p.Id,Requests.Interact(w.DispatchDepot,1,RailwayStation.Send,0)),"depot closed");
            p.HurtCd=120; // remain visible until the forced retreat
            Farm.Tick(w,4.5f);
            Check(w.Day==2 && w.Beasts.Count==3 && w.Beasts.TrueForAll(b=>b.Pos.y==0),"dawn preserves incursion");
            Farm.Tick(w,33.5f);
            Check(TrainIncursions.Alert(w).Contains(Loc.Get("Train.SmallRetreat")),"escort withdrawal signal");
            Farm.Tick(w,2.5f);
            Check(w.Beasts.Count==1 && w.Beasts[0].Kind==BeastKind.Leviathan,"short escort timeout");
            Farm.Tick(w,43f);
            Check(TrainIncursions.Alert(w).Contains(Loc.Get("Train.LeaderRetreat")),"withdrawal signal");
            Farm.Tick(w,2f);
            Check(w.Incursion==0 && w.Beasts.Count==0 && w.Bosses==0 && w.Kills==0 && w.Money==0,"timeout without reward");
            Check(w.Trade.RaidTrip&&w.Dispatch>0,"infected departure");
            Farm.Tick(w,w.Dispatch+.05f);
            Check(TrainIncursions.CanDispatch(w,p.Pack),"open after escape");
            Act(w,p,Requests.Interact(w.DispatchDepot,1,RailwayStation.Send,0));
            Farm.Tick(w,40.2f);
            Check(!TrainIncursions.Incoming(w) && TrainIncursions.Alert(w).Contains(Loc.Get("Train.Clean")),"peaceful approach");
            Farm.Tick(w,8);
            Check(w.BossOrder==4 && w.Incursion==0 && w.NextId==last && TrainIncursions.Alert(w)=="","clean arrival");
        }

        static void CheckLeviathan()
        {
            var w=Farm.Create(36);
            var p=Farm.Join(w,1,"A");
            w.Orders=3;
            w.BossOrder=2;
            w.Dispatch=.1f;
            p.Pos=new Vector3(-8,0,4);
            Farm.Tick(w,1.7f);
            var b=w.Beasts.Find(x=>WorldQuery.Boss(x.Kind));
            Check(b.Kind==BeastKind.Leviathan && b.MaxHp==470 && b.Intent==Intent.Windup && b.Radius==2.2f,"leviathan rush");
            var endpoint=b.Aim;
            p.Pos=endpoint+Vector3.left*4;
            Farm.Tick(w,b.Timer+.15f);
            Check(p.Hp==100 && b.Pos==endpoint && b.Intent==Intent.Recover,"dodge rush");
            p.Pos=b.Pos+Vector3.left*5;
            var hit=Requests.Attack(b.Id, default);
            Check(FarmCommands.Preview(w,p.Id,hit) && !FarmCommands.Preview(w,p.Id,Requests.Attack(0, default)),"explicit leg target only");
            p.Pos=b.Pos+Vector3.left*8;
            hit.point=b.Pos+Vector3.left*6+Vector3.up;
            Check(FarmCommands.Preview(w,p.Id,hit),"reach foot outside hull");
            hit.point=b.Pos+Vector3.left*3+Vector3.up;
            Check(!FarmCommands.Preview(w,p.Id,hit),"distant body still outside reach");
            p.Pos=b.Pos+Vector3.left*5;
            b.Hp=17;
            int money=w.Money,iron=p.Pack[ItemId.Iron];
            Act(w,p,Requests.Attack(b.Id, default));
            Check(w.Bosses==1 && w.Money==money+30 && p.Pack[ItemId.Iron]==iron+6 && p.Pack[ItemId.Fertilizer]==8,"leviathan reward");
            Farm.Tick(w,3.2f);
            Check(w.Beasts.Count==0 && w.Incursion==0 && w.Kills==1,"recall escorts");
        }
    }
}
