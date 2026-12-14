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
            var a=Farm.Join(w,1,"Ира");
            var b=Farm.Join(w,2,"Женя");
            var c=Farm.Join(w,3,"Пётр");
            void Do(Worker p,Verb v,int id=0,byte count=0,bool valid=true,ulong peer=0){
                var cmd=new FarmCommand{Action=v,Target=id,Count=count,Peer=peer};
                Check(FarmCommands.Preview(w,p.Id,cmd)==valid,v+" / "+id+" "+FarmCommands.Hint(w,p.Id,cmd));
                FarmCommands.Apply(w,p.Id,cmd);
            }
            foreach(int first in new[]{1,3}){
                a.Pos=b.Pos=c.Pos=CrewActions.Bench((first+1)/2);
                Do(a,Verb.Sit,first);
                Do(a,Verb.Slide,-1,valid:false);
                Do(a,Verb.Slide,1);
                Farm.Tick(w,.43f);
                Check(a.Seat==first+1&&Mathf.Abs(a.Pos.x-b.Pos.x)<.12f,"midpoint");
                Do(b,Verb.Sit,first,valid:false);
                Farm.Tick(w,1);
                Do(b,Verb.Sit,first);
                var start=a.Pos;var other=b.Pos;
                Do(a,Verb.Slide,-1);
                Farm.Tick(w,.44f);
                Check(a.Pos.x<start.x-.27f&&a.Seat==first+1&&b.Pos==other,"nudge");
                Check(BenchSeats.BumpingNeighbour(w,b)==a&&BenchSeats.BumpingNeighbour(w,c)==null,"right neighbour flinches");
                Do(b,Verb.Slide,1,valid:false);
                var copy=Wire.Decode<WorldState>(Wire.Encode(w));
                Check(BenchSeats.BumpingNeighbour(copy,copy.Workers[1])==copy.Workers[0],"bump in late snapshot");
                Farm.Tick(w,BenchSeats.BumpDuration);
                Check(a.Pos==start&&b.Pos==other&&BenchSeats.BumpingNeighbour(w,b)==null,"nudge return");
                Do(a,Verb.Sit);Do(b,Verb.Sit);
            }
            Do(a,Verb.Skin,1);Do(a,Verb.Voice,1);
            Check(Wire.Decode<WorldState>(Wire.Encode(w)).Workers[0].Speaking,"replicated voice");
            Do(a,Verb.Skin);Check(!a.Speaking,"stop");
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
            w.Money=2*CrewActions.CarPrice+IslandPlots.IslandPrice(1);
            Do(a,Verb.Recall,1,1,false);Do(a,Verb.BuyIsland,1);
            Do(a,Verb.BuyCar);Do(a,Verb.BuyCar);
            Do(a,Verb.Recall,1,1);Do(a,Verb.Recall,2,1);Do(a,Verb.Recall,3,1,false);
            Check(w.Cars[0].Pos!=w.Cars[1].Pos&&w.Money==0,"parking capacity");
            a.Pos=w.Cars[0].Pos;b.Pos=a.Pos+Vector3.forward*6;
            Do(a,Verb.Snag,valid:false,peer:b.Id);
            Do(a,Verb.Flight,1);
            Do(a,Verb.Snag,peer:b.Id);
            Do(a,Verb.Cancel);
            a.Pos=new Vector3(-40,10,0);
            Do(a,Verb.Jump);
            Farm.Tick(w,10);
            Check(w.Cars[0].Pos==IslandGarages.IslandParking(1,0)&&!w.Cars[0].Auto,"island autopilot");
            Do(a,Verb.Recall,1);
            Check(w.Cars[0].Pos==SkyFishing.AirPad&&w.Cars[0].BaseIsland==0,"back at home");
            for(int i=0;i<4;i++){
                w.Day=(i+1)*7;w.Time=WorldQuery.DayLength-.02f;
                Farm.Tick(w,.05f);
                Check(WorldSeasons.SeasonDay(w)==1&&WorldSeasons.SeasonIndex(w)==(i+1)%4,"season calendar");
            }
            var economy=Farm.Create(2006);
            var farmer=Farm.Join(economy,1,"Маша");
            farmer.Pos=WorldQuery.Depot;
            var cargo=new FarmCommand{Action=Verb.Use,Target=economy.Sites.Find(s=>s.Kind==SiteKind.Depot).Id};
            int startCash=economy.Money,firstIsland=0;
            int prices=0;
            for(int id=1;id<=6;id++)prices+=IslandPlots.IslandPrice(id);
            Check(prices==7610&&CrewActions.CarPrice==360&&PackEconomy.FirstPackCost+PackEconomy.SecondPackCost==305,"progression budget");
            // One pre-filled train order each day. No fish, surplus, extra materials or combat.
            for(int day=1;day<=28;day++){
                economy.Day=day;economy.Dispatch=0;
                for(int i=0;i<3;i++)farmer.Pack.SetStock(PackInventory.Crop(i),FarmCommands.Required(economy,(Tool)i));
                Check(FarmCommands.Preview(economy,farmer.Id,cargo),"scheduled delivery");
                FarmCommands.Apply(economy,farmer.Id,cargo);
                Check(economy.Orders==day,"count delivery");
                if(day==1)Check(economy.Money==startCash+10,"winter premium");
                if(firstIsland==0&&economy.Money>=IslandPlots.IslandPrice(1))firstIsland=day;
            }
            Check(firstIsland>7&&firstIsland<=28&&economy.Money<prices,"first year economy");
            Debug.Log($"Vysota winter budget | start={startCash} | 28 orders total cash={economy.Money} | first island day={firstIsland}");
            Debug.Log("Vysota winter OK | benches | voice | vehicle cast | island parking | calendar");
        }
    }
}
