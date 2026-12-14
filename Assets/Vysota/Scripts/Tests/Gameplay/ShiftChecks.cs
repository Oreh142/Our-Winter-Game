using System;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static class ShiftChecks
    {
        static void Check(bool pass,string name){
            if(!pass)throw new Exception("Shift: "+name);
        }
        public static void Run(){
            var w=Farm.Create(411);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            void Act(Worker who,IServerCall c){
                Check(FarmCommands.Preview(w,who.Id,c),c+" "+FarmCommands.Hint(w,who.Id,c));
                FarmCommands.Apply(w,who.Id,c);
            }
            p.Water=q.Water=1;
            p.Pos=q.Pos=WorldQuery.Well;
            p.HoldItem(ItemId.WateringCan);q.HoldItem(ItemId.WateringCan);
            Act(p,Requests.Interact(FarmObject.Nearest<Well>(w,WorldQuery.Well).Id,1,Well.Use,0));
            Act(p,FarmObject.Input(p,Well.Turn,90));
            Act(p,FarmObject.Input(p,Well.Turn,-90));
            Check(p.Water==1&&!p.FullBucket&&!FarmCommands.Preview(w,q.Id,Requests.Interact(FarmObject.Nearest<Well>(w,WorldQuery.Well).Id,1,Well.Use,0)),"half pull and lock");
            Act(p,FarmObject.Input(p));
            Act(q,Requests.Interact(FarmObject.Nearest<Well>(w,WorldQuery.Well).Id,1,Well.Use,0));
            for(int i=0;i<8;i++)Act(q,FarmObject.Input(q,Well.Turn,90));
            Check(q.Water==1&&q.FullBucket,"at bottom");
            for(int i=0;i<8;i++)Act(q,FarmObject.Input(q,Well.Turn,-90));
            Check(q.Water==6&&q.WellId==0&&p.Water==1,"full turn");
            p.Pos=q.Pos=SkyFishing.AirPad;
            Act(p,Requests.Flight(0, default));
            Act(q,Requests.Passenger(0));
            p.Pos=new Vector3(-65,18,12);
            Farm.Tick(w,.02f);
            Act(p,Requests.Jump());
            Farm.Tick(w,.5f);
            Check(!p.Flying&&p.DropSpeed>0&&w.Cars[0].Auto&&q.Passenger&&q.Pos==w.Cars[0].Pos,"bail-out");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            CrewActions.ResetCrew(copy);
            Check(!copy.Cars[0].Auto&&copy.Cars[0].Pos==SkyFishing.AirPad,"reload autopilot");
            Farm.Tick(w,12);
            Check(w.Cars[0].Pos==SkyFishing.AirPad&&!w.Cars[0].Auto&&p.DropSpeed==0&&q.Pos==SkyFishing.AirPad,"park");
            Act(q,Requests.Flight(0, default));
            p.Pos=new Vector3(0,0,-8);q.Pos=new Vector3(0,0,6);
            Check(!FarmCommands.Preview(w,p.Id,Requests.Snag(q.Id)),"on-foot cast rejected");
            w.Tamed=1;
            Act(p,Requests.Mount(1));
            Act(p,Requests.Snag(q.Id));
            Act(p,Requests.Reel(true));
            Farm.Tick(w,.56f);
            Check(q.Pos.z<3&&q.HookedBy==p.Id,"pull partner");
            for(int i=0;i<RescueLines.EscapeTaps;i++)Act(q,Requests.Struggle());
            Check(!RescueLines.Catchable(q)&&q.HookedBy==0&&p.Snag==0,"escape and cooldown");
            Farm.Tick(w,9);
            Act(p,Requests.Snag(q.Id));
            Farm.Leave(w,p.Id);
            Check(q.HookedBy==0&&q.DropSpeed>0,"disconnected");
            Farm.Tick(w,1);
            Progression.Earn(w,Discipline.Stunts,200);
            Act(q,Requests.Study(3, 0));
            Check(Progression.TractorBoost(w)>1,"training effect");
            for(int i=0;i<5;i++)for(int n=0;n<4000;n++)Progression.Earn(w,(Discipline)i,200);
            Check(w.Career.Level==1000&&Progression.Points(w.Career)==999&&w.Career.XP==3600000,"rank ceiling");
            Check(Progression.Tier(9)==0&&Progression.Tier(10)==1&&Progression.Tier(50)==2&&Progression.Tier(100)==3,"tiers");
            w.Career.Skills[2]=1;
            for(int i=0;i<49;i++)Check(Progression.FreightPay(w,8,true)==8,"credit saved");
            Check(Progression.FreightPay(w,8,false)==9&&Progression.FreightPay(w,8,true)==9&&w.Career.FreightCredit==0,"credit paid once");
            for(int i=0;i<5;i++)for(int j=0;j<20;j++){
                var choice=Requests.Study(i, 10);
                Check(FarmCommands.Preview(w,q.Id,choice),"train ten");
                FarmCommands.Apply(w,q.Id,choice);
            }
            Check(Progression.Points(w.Career)==0&&Progression.TrickTime(w)>5&&Progression.Irrigation(w)>6.5f&&
                Progression.BeaconRange(w)==8&&Progression.FreightPay(w,8,true)==12&&Progression.BiteDelay(w,4)<.6f,"mastery");
            w.Career.Ledgers[4]=3;
            Check(Progression.Yield(w,true)==4&&Progression.Yield(w,false)==3,"resource bonus");
            Debug.Log("Vysota shift OK | well | jump | auto | partner | progression");
        }
    }
}
