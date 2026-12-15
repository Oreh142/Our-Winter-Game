using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        static void CheckFlight()
        {
            var w=Farm.Create(3);
            var p=Farm.Join(w,1,"A");
            p.Pos=SkyFishing.AirPad;
            var b=new Beast { Id=++w.NextId, Pos=p.Pos, Kind=BeastKind.Bell, Hp=100, MaxHp=100 };
            w.Beasts.Add(b);
            Farm.Tick(w,.1f);
            Act(w,p,Requests.Flight(0, default));
            foreach(var action in new IServerCall[]{Requests.Use(0,default,default),Requests.Attack(0,default),Requests.Remove(0,default),Requests.Craft(default),Requests.Sell()})
                Check(!FarmCommands.Preview(w,p.Id,action),"flight lock");
            Farm.Tick(w,4f);
            Check(p.Hp==100 && b.Intent!=Intent.Windup,"airborne immunity");
            var q=Farm.Join(w,2,"B");
            q.Pos=new Vector3(-13,0,2);
            Farm.Tick(w,2.1f);
            Check((b.Pos-q.Pos).magnitude<8f,"route to grounded player");
            Act(w,p,Requests.Flight(0, default));
            Check(!p.Flying && p.Pos.y==0,"landing");
        }

        static void Refuse(WorldState w,Worker p,IServerCall cmd)
        {
            Check(!FarmCommands.Preview(w,p.Id,cmd),"unexpected permission "+cmd);
            Check(!string.IsNullOrEmpty(FarmCommands.Apply(w,p.Id,cmd)),"missing refusal "+cmd);
        }

        static void CheckBenches()
        {
            var w=Farm.Create(12);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            Refuse(w,p,InteractionChecks.Seat(w,p,0));
            Refuse(w,p,InteractionChecks.Seat(w,p,5));
            Refuse(w,p,InteractionChecks.Seat(w,p,1));
            Act(w,p,Requests.Skin(1));
            Refuse(w,p,Requests.Skin(2));
            Check(p.Fan&&!q.Fan,"distinct skin");
            for(int i=1;i<=2;i++)
            {
                p.Pos=q.Pos=CrewActions.Bench(i);
                Act(w,p,InteractionChecks.Seat(w,p,i*2-1));
                Refuse(w,q,InteractionChecks.Seat(w,q,i*2-1));
                Act(w,q,InteractionChecks.Seat(w,q,i*2));
                Check(p.Pos.x<q.Pos.x && p.Pos.y==0 && p.Yaw==(i==1?0:180),"two bench seats");
                Refuse(w,p,Requests.Attack(0, default));
                Refuse(w,p,Requests.Flight(0, default));
                Act(w,p,InteractionChecks.Seat(w,p,0));
                Check(p.Seat==0 && (p.Pos-CrewActions.Bench(i)).magnitude>1,"stand clear");
                Act(w,q,InteractionChecks.Seat(w,q,0));
            }
            Act(w,p,Requests.Skin(0));
            Check(!p.Fan,"restore skin");
            Act(w,p,InteractionChecks.Seat(w,p,3));
            p.Hp=1;
            var at=p.Pos;
            w.Beasts.Add(new Beast { Id=++w.NextId, Kind=BeastKind.Mite, Hp=24, MaxHp=24,
                Pos=at,Aim=at,Timer=.02f,Radius=.5f,Intent=Intent.Windup });
            Farm.Tick(w,.1f);
            Check(p.Hp==0 && p.Seat==0 && p.Pos!=at,"death releases bench");
            Act(w,q,InteractionChecks.Seat(w,q,3));
            Farm.Tick(w,5.25f);
            Check(p.Hp>0 && p.Seat==0 && p.Pos==new Vector3(0,0,-4),"unseated respawn");
        }

        static void CheckCars()
        {
            var w=Farm.Create(5);
            var p=Farm.Join(w,1,"A");
            Check(w.Cars.Count==1 && w.Cars[0].Pos==SkyFishing.AirPad,"initial car");
            w.Money=CrewActions.CarPrice+48;
            Refuse(w,p,Requests.BuyCar());
            var q=Farm.Join(w,2,"B");
            w.Money=CrewActions.CarPrice-1;
            Refuse(w,p,Requests.BuyCar());
            w.Money=CrewActions.CarPrice+48;
            Act(w,p,Requests.BuyCar());
            Refuse(w,p,Requests.BuyCar());
            Check(w.Cars.Count==2 && w.Money==48 && w.Cars[1].Pos==CrewActions.Parking(2),"shared purchase");
            var r=Farm.Join(w,3,"C");
            Refuse(w,q,Requests.Passenger(2));
            p.Pos=q.Pos=r.Pos=CrewActions.Parking(2);
            Refuse(w,p,Requests.Flight(3, default));
            Refuse(w,r,Requests.Recall(0, 0));
            q.Yaw=-63; q.Pitch=53;
            Act(w,q,Requests.Passenger(2));
            Refuse(w,r,Requests.Recall(2, 0));
            Refuse(w,r,Requests.Passenger(2));
            Check(CrewActions.Passenger(w,2)==q && CrewActions.Driver(w,2)==null && q.Pos.y==0,"passenger boards first");
            Act(w,p,Requests.Flight(2, default));
            Refuse(w,r,Requests.Flight(2, default));
            Check(CrewActions.Driver(w,2)==p && p.Pos.y==0,"no auto launch");
            p.Pos=Vector3.up*20; p.Yaw=43;
            Farm.Tick(w,.1f);
            Check(q.Pos==p.Pos && q.Yaw==-63 && q.Pitch==53,"independent passenger view");
            Refuse(w,p,Requests.Flight(0, default));
            Refuse(w,q,Requests.Flight(0, default));
            foreach(var invalid in new[]{new Vector3(0,.09f,0),new Vector3(0,-.09f,0),
                new Vector3(IslandPlots.Radius-1,0,0),new Vector3(0,0,21),new Vector3(8,0,4)})
            {
                p.Pos=invalid;
                Check(!CrewActions.Grounded(w,p),"unsafe landing");
                Refuse(w,p,Requests.Flight(0, default));
            }
            p.Pos=new Vector3(-9,.05f,6);
            var ground=new Vector3(-9,0,6);
            Refuse(w,p,Requests.Flight(0, ground+Vector3.right*5));
            Act(w,p,Requests.Flight(0, ground+Vector3.left*2));
            Farm.Tick(w,.1f);
            Check(!p.Flying && p.Pos==ground+Vector3.left*2 && w.Cars[1].Pos==ground && w.Cars[1].Yaw==43,"park on landing");
            Check(q.Passenger && q.Pos==ground && CrewActions.Driver(w,2)==null,"normal exit leaves passenger seated");
            Act(w,q,Requests.Flight(0, ground+Vector3.right*2));
            Act(w,p,Requests.Recall(2, 0));
            Check(w.Cars[1].Pos==CrewActions.Parking(2) && w.Cars[1].Yaw==0,"recall empty car");
            Farm.Leave(w,r.Id);Farm.Leave(w,q.Id);
            Check(w.Cars.Count==2 && w.Money==48,"retain after disconnect");
        }

        static void CheckHandover()
        {
            var w=Farm.Create(17);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            p.Pos=q.Pos=SkyFishing.AirPad;
            Act(w,p,Requests.Flight(0, default));
            Act(w,q,Requests.Passenger(0));
            p.Pos=new Vector3(-14,0,9);
            Farm.Tick(w,.1f);
            p.Pos=Vector3.up*17;
            p.Yaw=70; p.Pitch=-21;
            Farm.Leave(w,p.Id);
            Check(CrewActions.Driver(w,1)==q && !q.Passenger && q.Pos==p.Pos && q.Yaw==70 && q.Pitch==-21,"pilot transfer");
            Farm.Leave(w,q.Id);
            Check(w.Cars[0].Pos==new Vector3(-14,0,9) && CrewActions.Driver(w,1)==null,"return unattended craft");
            p=Farm.Join(w,3,"C");
            q=Farm.Join(w,4,"D");
            p.Pos=w.Cars[0].Pos;
            Act(w,p,Requests.Flight(0, default));
            p.Pos=Vector3.up*16; p.Hook=5; p.Fan=true;
            q.Pos=CrewActions.Bench(1);
            Act(w,q,InteractionChecks.Seat(w,q,2));
            CrewActions.ResetCrew(w);
            Check(p.Fan && !p.Flying && p.Car==0 && !p.Passenger && p.Hook==0 && CrewActions.Grounded(w,p),"reload airborne");
            Check(w.Workers.Count==2 && q.Seat==0 && CrewActions.Grounded(w,q),"reload seated");
        }

        static void CheckParking()
        {
            var w=Farm.Create(11);
            var p=Farm.Join(w,1,"A");
            Farm.Join(w,2,"B");
            w.Money=CrewActions.CarPrice;
            w.Cars[0].Pos=CrewActions.Parking(2);
            Act(w,p,Requests.BuyCar());
            Check(w.Cars[1].Pos==CrewActions.Parking(3),"free adjacent bay");
            Act(w,p,Requests.Recall(2, 0));
            Check(w.Cars[1].Pos!=w.Cars[0].Pos,"no recall overlap");
            p.Pos=w.Cars[1].Pos;
            Act(w,p,Requests.Flight(2, default));
            p.Pos=w.Cars[0].Pos;
            Refuse(w,p,Requests.Flight(0, default));
            Check(p.Flying && w.Cars[1].Pos!=w.Cars[0].Pos,"no parking over another car");
            w=Farm.Create(55);
            for(ulong id=1; id<=3; id++) Farm.Join(w,id,"B");
            w.Money=3*CrewActions.CarPrice;
            for(int slot=2;slot<=3;slot++)
            {
                Act(w,w.Workers[0],Requests.BuyCar());
                Check(w.Cars[slot-1].Pos==CrewActions.Parking(slot),"ordered parking");
            }
            Refuse(w,w.Workers[0],Requests.BuyCar());
            Check(w.Money==CrewActions.CarPrice && w.Cars.Count==3,"crew fleet cap");
        }

        [UnityEditor.MenuItem("Vysota/Extended checks/Eight-player parking")]
        static void CheckFullFleet()
        {
            var w=Farm.Create(55);
            for(ulong i=1;i<=8;i++) Farm.Join(w,i,"B");
            var p=w.Workers[0];
            w.Money=8*CrewActions.CarPrice;
            for(int slot=2;slot<=8;slot++)
            {
                Act(w,p,Requests.BuyCar());
                Check(w.Cars[slot-1].Pos==CrewActions.Parking(slot),"ordered parking");
            }
            Refuse(w,p,Requests.BuyCar());
            Check(w.Cars.Count==8 && w.Money==CrewActions.CarPrice,"eight car limit");
            w.Cars.RemoveRange(5,3);
            for(int i=1;i<=4;i++) w.Cars[i].Pos=new Vector3(-18+i*8,0,-20);
            Refuse(w,p,Requests.BuyCar());
            Check(w.Money==CrewActions.CarPrice && w.Cars.Count==5,"full parking does not charge");
        }
    }
}
