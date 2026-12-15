using System;
using UnityEngine;

namespace Vysota
{
    // Pure movement and host-side arbitration, independent of loaded scenes.
    public static class TractorChecks
    {
        static void Check(bool test,string failure)
        {
            if(!test) throw new InvalidOperationException("Tractor: "+failure);
        }

        public static void Run()
        {
            OccupancyAndScore();
            Handling();
            Freight();
#if UNITY_EDITOR
            Debug.Log("Tractor movement, combo, ownership and suspension checks passed");
#endif
        }

        static void OccupancyAndScore()
        {
            var w=Farm.Create(721);
            w.Works.Equipment=FarmWorks.TractorKey;
            var a=Farm.Join(w,91,"Driver");
            var b=Farm.Join(w,92,"Relief");
            var drive=Requests.Tractor(default);
            var trick=Requests.Trick((int)TractorTrick.Spin);
            Check(!FarmCommands.Preview(w,a.Id,drive),"out of range");
            a.Pos=b.Pos=TractorActions.TractorHome+Vector3.left*2;
            Check(FarmCommands.Preview(w,a.Id,drive)&&!a.Tractor,"preview changes occupation");
            FarmCommands.Apply(w,a.Id,drive);
            Check(a.Tractor&&TractorActions.TractorDriver(w)==a&&!FarmCommands.Preview(w,b.Id,drive),"exclusive seat");
            FarmCommands.Apply(w,b.Id,trick);
            Check(w.Tractor.Combo==0,"bystander scored");
            FarmCommands.Apply(w,a.Id,trick);
            int first=w.Tractor.Combo;
            for(int i=0;i<8;i++) FarmCommands.Apply(w,a.Id,trick);
            Check(first>0 && w.Tractor.Combo>first*9 && w.Tractor.Multiplier==5,"combo curve");
            int sum=w.Tractor.Combo;
            TractorActions.TractorTick(w,TractorActions.ComboWindow+.2f);
            Check(w.Tractor.Combo==0&&w.Tractor.Best==sum&&w.Tractor.Score==sum,"bank");
            Check(w.Career.Ledgers[(int)Discipline.Stunts]>0,"progression");
            TractorActions.TractorTick(w,12);
            Check(w.Tractor.Score==sum,"double bank");
            w.Career.Skills[(int)Discipline.Stunts]=Progression.MaxSkill;
            FarmCommands.Apply(w,a.Id,trick);
            Check(w.Tractor.Combo>first,"mastery bonus");
            a.Pos=new UnityEngine.Vector3(a.Pos.x,1.7f,a.Pos.z);
            Check(!FarmCommands.Preview(w,a.Id,drive),"mid-air exit");
            Farm.Leave(w,a.Id);
            Check(w.Tractor.Pos.y==0&&FarmCommands.Preview(w,b.Id,drive),"leave during jump");
            FarmCommands.Apply(w,b.Id,drive);
            FarmCommands.Apply(w,b.Id,drive);
            Check(!b.Tractor&&Vector3.Distance(w.Tractor.Pos,b.Pos)>1,"safe exit");
        }

        static void Handling()
        {
            var p=new Worker();
            var sim=new TractorDrive(0);
            for(int i=0;i<60;i++)sim.Step(p,1f/60,1,0,true,false,false,null);
            Check(sim.Speed>12&&p.Pos.z>6,"boost");
            bool drift=false;
            for(int i=0;i<42;i++)
                drift|=sim.Step(p,1f/60,1,1,true,true,false,null)==TractorTrick.Drift;
            Check(sim.Sliding&&drift,"handbrake");
            var stunt=TractorTrick.None;
            float apex=0;
            for(int i=0;i<90;i++)
            {
                var k=sim.Step(p,1f/60,1,1,true,false,i==0,null);
                if(k!=TractorTrick.None) stunt=k;
                apex=Mathf.Max(apex,p.Pos.y);
            }
            Check(apex>1.8f&&p.Pos.y==0&&stunt==TractorTrick.DoubleSpin,"drift jump");
            var stop=p.Pos;
            var wall=sim.Step(p,.035f,1,0,false,false,false,(v,y)=>false);
            Check(wall==TractorTrick.Bump && sim.Impact>0 && p.Pos==stop,"collision");
            p.Pos=Vector3.zero;
            var flip=new TractorDrive(0);
            for(int i=0;i<40;i++)flip.Step(p,.02f,1,0,false,false,false,null);
            for(int i=0;i<65;i++)
            {
                var k=flip.Step(p,.02f,0,-1,true,false,i==0,null);
                if(k!=TractorTrick.None)stunt=k;
            }
            Check(stunt==TractorTrick.Corkscrew&&p.Pitch==0&&p.Pos.y==0,"flip and spin");
        }

        static void Freight()
        {
            var w=Farm.Create(127);
            w.Works.Equipment=FarmWorks.TractorKey;
            var a=Farm.Join(w,41,"Aviator");
            var b=Farm.Join(w,42,"Passenger");
            var tow=Requests.Tow(default);
            Check(!FarmCommands.Preview(w,a.Id,tow),"tow on foot");
            a.Pos=b.Pos=SkyFishing.AirPad;
            FarmCommands.Apply(w,a.Id,Requests.Flight(1, default));
            FarmCommands.Apply(w,b.Id,Requests.Passenger(1));
            a.Pos=TractorActions.TractorHome+Vector3.up*6;
            Check(!FarmCommands.Preview(w,b.Id,tow),"passenger attached");
            FarmCommands.Apply(w,a.Id,tow);
            Check(w.Tractor.TowCar==1&&w.Tractor.Pos.y<a.Pos.y,"attach");
            a.Pos=new Vector3(42,6,0);
            Check(FarmCommands.Preview(w,a.Id,tow),"unload on expanded acreage");
            a.Pos=new Vector3(IslandPlots.Radius+4,6,0);
            Check(!FarmCommands.Preview(w,a.Id,tow),"released over empty sky");
            a.Pos=new Vector3(81,6,-10.5f);
            TractorActions.TractorTick(w,.12f);
            Check(!FarmCommands.Preview(w,a.Id,tow),"no unloading at former parcel");
            a.Pos=TractorActions.TractorHome+Vector3.up*6;
            FarmCommands.Apply(w,a.Id,tow);
            Check(w.Tractor.TowCar==0&&w.Tractor.Pos.y==0,"delivery home");
            FarmCommands.Apply(w,a.Id,tow);
            Check(w.Tractor.TowCar==1,"reattach at home");
            a.Exit();
            w.Cars[0].Auto=true;
            w.Cars[0].Pos=Vector3.up*15;
            TractorActions.TractorTick(w,.1f);
            Check(w.Tractor.Pos.y>7&&w.Tractor.TowCar==1,"autopilot lost cargo");
            w.Cars[0].Auto=false;
            w.Cars[0].Pos=SkyFishing.AirPad;
            TractorActions.UnloadTractor(w,1);
            Check(w.Tractor.TowCar==0&&IslandPlots.IslandAt(w.Tractor.Pos)==0&&w.Tractor.Pos.y==0,"safe return");
        }
    }
}
