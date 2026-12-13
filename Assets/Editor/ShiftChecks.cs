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
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            void Act(Worker who,Verb v,int at=0,ulong peer=0){
                var c=new FarmCommand{Action=v,Target=at,Peer=peer};
                Check(Farm.Preview(w,who.Id,c),v+" "+Farm.Hint(w,who.Id,c));
                Farm.Apply(w,who.Id,c);
            }
            p.Water=q.Water=1;
            p.Pos=q.Pos=Farm.Well;
            Act(p,Verb.Use,1);
            Act(p,Verb.Winch,90);
            Act(p,Verb.Winch,-90);
            Check(p.Water==1&&!p.FullBucket&&!Farm.Preview(w,q.Id,new FarmCommand{Target=1}),"half pull and lock");
            Act(p,Verb.Cancel);
            Act(q,Verb.Use,1);
            for(int i=0;i<8;i++)Act(q,Verb.Winch,90);
            Check(q.Water==1&&q.FullBucket,"at bottom");
            for(int i=0;i<8;i++)Act(q,Verb.Winch,-90);
            Check(q.Water==6&&q.WellId==0&&p.Water==1,"full turn");
            p.Pos=q.Pos=Farm.AirPad;
            Act(p,Verb.Flight);
            Act(q,Verb.Passenger);
            p.Pos=new Vector3(-65,18,12);
            Farm.Tick(w,.02f);
            Act(p,Verb.Jump);
            Farm.Tick(w,.5f);
            Check(!p.Flying&&p.DropSpeed>0&&w.Cars[0].Auto&&q.Passenger&&q.Pos==w.Cars[0].Pos,"bail-out");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Farm.ResetCrew(copy);
            Check(!copy.Cars[0].Auto&&copy.Cars[0].Pos==Farm.AirPad,"reload autopilot");
            Farm.Tick(w,12);
            Check(w.Cars[0].Pos==Farm.AirPad&&!w.Cars[0].Auto&&p.DropSpeed==0&&q.Pos==Farm.AirPad,"park");
            Act(q,Verb.Flight);
            p.Pos=new Vector3(0,0,-8);q.Pos=new Vector3(0,0,6);
            Check(!Farm.Preview(w,p.Id,new FarmCommand{Action=Verb.Snag,Peer=q.Id}),"on-foot cast rejected");
            w.Tamed=1;
            Act(p,Verb.Mount,1);
            Act(p,Verb.Snag,peer:q.Id);
            Act(p,Verb.Reel,1);
            Farm.Tick(w,.56f);
            Check(q.Pos.z<3&&q.HookedBy==p.Id,"pull partner");
            for(int i=0;i<Farm.EscapeTaps;i++)Act(q,Verb.Struggle);
            Check(!Farm.Catchable(q)&&q.HookedBy==0&&p.Snag==0,"escape and cooldown");
            Farm.Tick(w,9);
            Act(p,Verb.Snag,peer:q.Id);
            Farm.Leave(w,p.Id);
            Check(q.HookedBy==0&&q.DropSpeed>0,"disconnected");
            Farm.Tick(w,1);
            Farm.Earn(w,Discipline.Stunts,200);
            Act(q,Verb.Study,3);
            Check(Farm.TractorBoost(w)>1,"training effect");
            for(int i=0;i<5;i++)for(int n=0;n<4000;n++)Farm.Earn(w,(Discipline)i,200);
            Check(w.Career.Level==1000&&Farm.Points(w.Career)==999&&w.Career.XP==3600000,"rank ceiling");
            Check(Farm.Tier(9)==0&&Farm.Tier(10)==1&&Farm.Tier(50)==2&&Farm.Tier(100)==3,"tiers");
            w.Career.Skills[2]=1;
            for(int i=0;i<49;i++)Check(Farm.FreightPay(w,8,true)==8,"credit saved");
            Check(Farm.FreightPay(w,8,false)==9&&Farm.FreightPay(w,8,true)==9&&w.Career.FreightCredit==0,"credit paid once");
            for(int i=0;i<5;i++)for(int j=0;j<20;j++){
                var choice=new FarmCommand{Action=Verb.Study,Target=i,Count=10};
                Check(Farm.Preview(w,q.Id,choice),"train ten");
                Farm.Apply(w,q.Id,choice);
            }
            Check(Farm.Points(w.Career)==0&&Farm.TrickTime(w)>5&&Farm.Irrigation(w)>6.5f&&
                Farm.BeaconRange(w)==8&&Farm.FreightPay(w,8,true)==12&&Farm.BiteDelay(w,4)<.6f,"mastery");
            w.Career.Ledgers[4]=3;
            Check(Farm.Yield(w,true)==4&&Farm.Yield(w,false)==3,"resource bonus");
            Debug.Log("Vysota shift OK | well | jump | auto | partner | progression");
        }
    }
}
