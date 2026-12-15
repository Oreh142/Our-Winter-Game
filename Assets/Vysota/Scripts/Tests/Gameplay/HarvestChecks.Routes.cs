using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        public static void Routes()
        {
            var w=Farmstead(out var p,out var q);
            Check(IslandPlots.IslandAt(BusPier.Stop)==0&&IslandPlots.IslandAt(BusPier.Rim+V.left*7)<0&&
                !Farm.CanPlace(w,BusPier.Rim+V.right*3),"dock footprint");
            var start=new V(0,0,-42);
            void Travel(float x,float height=0)
            {
                p.Pos=start+new V(x,height,0);
                Farm.Tick(w,.06f);
            }
            Travel(-6);Travel(6);
            Check(w.Trails.Count==0,"no teleport marks");
            void Cross(bool left)
            {
                for(int i=0;i<=24;i++)Travel((left?1:-1)*(6-i*.5f));
            }
            Cross(true);
            Farm.Tick(w,2);
            Check(Trails.Wear(w,64,22)==1&&!Trails.Worn(w,start),"idling and single crossing");
            Cross(false);Cross(true);
            Check(Trails.Worn(w,start)&&!Trails.Worn(w,start+V.forward*1.2f),"three walks create a narrow path");
            RoundTrip(w,"trail across tile boundary");
            w.Day=1;w.Time=WorldQuery.DayLength-.02f;Farm.Tick(w,.1f);
            Check(!Trails.Worn(w,start),"recovery of unused track");
            w=Farmstead(out p,out q);
            for(int i=0;i<=240;i++)Travel(-.7f+i*.005f);
            Check(Trails.Wear(w,64,22)==1,"slow movement still crosses once");
            w=Farmstead(out p,out q);
            Act(w,p,Requests.Honk(),false);
            var car=w.Cars[0];
            p.Pos=car.Pos+V.left*2.2f;
            q.Pos=car.Pos+V.right*2.2f;
            Act(w,p,Requests.Flight(1,default));Act(w,q,Requests.Passenger(1));
            Travel(6);Cross(true);
            Check(Trails.Wear(w,64,22)==1,"passenger does not double count car");
            Travel(-6,5);Travel(-2,5);Travel(2,5);Travel(6,5);
            Check(Trails.Wear(w,64,22)==1,"flying leaves no track");
            w.Time=WorldQuery.NightAt+4;w.Phase=Phase.Night;
            p.Pos=SkyFishing.FishAt(w,4);q.Pos=p.Pos;
            Act(w,q,Requests.Cast(5));
            var before=SkyFishing.FishAt(w,4,.6f);
            Act(w,q,Requests.Honk(),false);
            Act(w,p,Requests.Honk());Act(w,p,Requests.Honk(),false);
            Check(w.Horns.Count==1&&CarHorn.Fleeing(w,4)&&!CarHorn.Fleeing(w,5)&&
                Enumerable.Range(1,SkyFishing.SchoolSize).Any(i=>!CarHorn.Fleeing(w,i)&&i!=5),"nearby wild fish only");
            Act(w,p,Requests.Cast(4),false);
            RoundTrip(w,"active horn");
            Farm.Tick(w,.6f);
            Check((SkyFishing.FishAt(w,4)-before).magnitude>3&&q.Hook==5,"fish scatter without breaking other lines");
            Farm.Tick(w,GameRules.Current.Transport.HornRecovery);
            Check(!CarHorn.Fleeing(w,4)&&w.Horns.Count==0,"school returns");

            w=Farm.Create(2006);
            p=Farm.Join(w,1,"One");q=Farm.Join(w,2,"Two");
            p.Pos=q.Pos=CrewActions.Bench(1);
            Act(w,p,InteractionChecks.Seat(w,p,1));Act(w,q,InteractionChecks.Seat(w,q,2));
            int hits=0;
            for(int n=0;n<40;n++)
            {
                Act(w,p,FarmObject.Input(p,Bench.Slide,1));
                Farm.Tick(w,BenchSeats.BumpDuration*BenchSeats.ContactAt-.025f);
                Check(q.Seat==2&&w.Nudges==n,"one roll only at contact");
                Farm.Tick(w,BenchSeats.BumpDuration);
                bool eject=Meadow.Hash(w.Seed,n)%4==0;
                Check(w.Nudges==n+1&&p.Seat==1&&(q.Seat==0)==eject,"one-in-four threshold");
                if(!eject)continue;
                hits++;
                Check(q.Activity==0&&q.Pos==w.Layout.Seat(2).Exit(2),"safe bench exit");
                Act(w,q,InteractionChecks.Seat(w,q,2));
            }
            Check(hits>0&&hits<40,"both nudge outcomes");
            Act(w,p,FarmObject.Input(p,Bench.Slide,1));
            Act(w,q,FarmObject.Input(q));
            Farm.Tick(w,2);
            Check(w.Nudges==40,"departing neighbour cancels contact");
            Debug.Log("Vysota Routes passed | pier, walking, driving, fading, horn, wild fish, bench");
        }
    }
}
