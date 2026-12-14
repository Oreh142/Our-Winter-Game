using System;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static class WinterChecks
    {
        static void Check(bool pass,string what){
            if(!pass)throw new Exception("Winter checks: "+what);
        }
        public static void Run(){
            var w=Farm.Create(2006);
            var a=Farm.Join(w,1,"Ira");
            var b=Farm.Join(w,2,"Gene");
            var c=Farm.Join(w,3,"Peter");
            void Do(Worker p,IServerCall cmd,bool valid=true){
                Check(FarmCommands.Preview(w,p.Id,cmd)==valid,cmd+" "+FarmCommands.Hint(w,p.Id,cmd));
                FarmCommands.Apply(w,p.Id,cmd);
            }
            foreach(int first in new[]{1,3}){
                a.Pos=b.Pos=c.Pos=CrewActions.Bench((first+1)/2);
                Do(a,InteractionChecks.Seat(w,a,first));
                Do(a,FarmObject.Input(a,Bench.Slide,-1),false);
                Do(a,FarmObject.Input(a,Bench.Slide,1));
                Farm.Tick(w,.43f);
                Check(a.Seat==first+1&&Mathf.Abs(a.Pos.x-b.Pos.x)<.12f,"midpoint");
                Do(b,InteractionChecks.Seat(w,b,first),false);
                Farm.Tick(w,1);
                Do(b,InteractionChecks.Seat(w,b,first));
                var start=a.Pos;var other=b.Pos;
                Do(a,FarmObject.Input(a,Bench.Slide,-1));
                Farm.Tick(w,.44f);
                Check(a.Pos.x<start.x-.27f&&a.Seat==first+1&&b.Pos==other,"nudge");
                Check(BenchSeats.BumpingNeighbour(w,b)==a&&BenchSeats.BumpingNeighbour(w,c)==null,"right neighbour flinches");
                Do(b,FarmObject.Input(b,Bench.Slide,1),false);
                var copy=Wire.Decode<WorldState>(Wire.Encode(w));
                Check(BenchSeats.BumpingNeighbour(copy,copy.Workers[1])==copy.Workers[0],"bump in late snapshot");
                Farm.Tick(w,BenchSeats.BumpDuration);
                Check(a.Pos==start&&b.Pos==other&&BenchSeats.BumpingNeighbour(w,b)==null,"nudge return");
                Do(a,InteractionChecks.Seat(w,a,0));Do(b,InteractionChecks.Seat(w,b,0));
            }
            Do(a,Requests.Skin(1));Do(a,Requests.Voice(true));
            Check(Wire.Decode<WorldState>(Wire.Encode(w)).Workers[0].Speaking,"replicated voice");
            Do(a,Requests.Skin(0));Check(!a.Speaking,"stop");
            var gate=new SpeechGate();
            var samples=new float[500];
            for(int i=0;i<8;i++)Check(!gate.Process(samples,1,16000),"quiet");
            samples[220]=.5f;Check(!gate.Process(samples,1,16000),"click");
            for(int i=0;i<500;i++)samples[i]=.07f*Mathf.Sin(i*.0864f)+.03f*Mathf.Sin(i*.34f);
            for(int i=0;i<8;i++)gate.Process(samples,1,16000);
            Check(gate.Active,"voiced signal");
            Array.Clear(samples,0,samples.Length);
            for(int i=0;i<8;i++)gate.Process(samples,1,16000);
            Check(!gate.Active,"stop in silence");
            w.Money=2*CrewActions.CarPrice;
            Do(a,Requests.Recall(1, 1),false);Do(a,Requests.BuyIsland(1),false);
            Do(a,Requests.BuyCar());Do(a,Requests.BuyCar());
            Do(a,Requests.Recall(1, 0));Do(a,Requests.Recall(2, 0));Do(a,Requests.Recall(3, 1),false);
            Check(w.Cars[0].Pos!=w.Cars[1].Pos&&w.Money==0,"parking capacity");
            a.Pos=w.Cars[0].Pos;b.Pos=a.Pos+Vector3.forward*6;
            Do(a,Requests.Snag(b.Id),false);
            Do(a,Requests.Flight(1, default));
            Do(a,Requests.Snag(b.Id));
            Do(a,Requests.Cancel());
            a.Pos=new Vector3(-40,10,0);
            Do(a,Requests.Jump());
            Farm.Tick(w,10);
            Check(w.Cars[0].Pos==SkyFishing.AirPad&&!w.Cars[0].Auto,"home autopilot");
            Do(a,Requests.Recall(1, 0));
            Check(w.Cars[0].Pos==SkyFishing.AirPad&&w.Cars[0].BaseIsland==0,"back at home");
            for(int i=0;i<4;i++){
                w.Day=(i+1)*7;w.Time=WorldQuery.DayLength-.02f;
                Farm.Tick(w,.05f);
                Check(WorldSeasons.SeasonDay(w)==1&&WorldSeasons.SeasonIndex(w)==(i+1)%4,"season calendar");
            }
            var economy=Farm.Create(2006);
            var farmer=Farm.Join(economy,1,"Mary");
            farmer.Pos=WorldQuery.Depot;
            var cargo=Requests.Interact(economy.DispatchDepot,1,RailwayStation.Send,0);
            int startCash=economy.Money,firstCar=0;
            Check(CrewActions.CarPrice==360&&PackEconomy.FirstPackCost+PackEconomy.SecondPackCost==305,"progression budget");
            // One pre-filled train order each day. No fish, surplus, extra materials or combat.
            for(int day=1;day<=28;day++){
                economy.Day=day;economy.Dispatch=0;
                for(int i=0;i<3;i++)farmer.Pack.SetStock(PackInventory.Crop(i),FarmCommands.Required(economy,(Tool)i));
                Check(FarmCommands.Preview(economy,farmer.Id,cargo),"scheduled delivery");
                FarmCommands.Apply(economy,farmer.Id,cargo);
                Check(economy.Orders==day,"count delivery");
                if(day==1)Check(economy.Money==startCash+10,"winter premium");
                if(firstCar==0&&economy.Money>=CrewActions.CarPrice)firstCar=day;
            }
            Check(firstCar>7&&firstCar<=28,"first year economy");
            Debug.Log($"Vysota winter budget | start={startCash} | 28 orders total cash={economy.Money} | first car day={firstCar}");
            Debug.Log("Vysota winter OK | benches | voice | vehicle cast | home parking | calendar");
        }
    }
}
