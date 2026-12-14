using UnityEngine;

namespace Vysota
{
    public static partial class FarmChecks
    {
        static void CheckFishing()
        {
            var w=Farm.Create(86);
            var p=Farm.Join(w,1,"А");
            var q=Farm.Join(w,2,"Б");
            p.Pos=q.Pos=SkyFishing.AirPad;
            Act(w,p,Verb.Flight);
            Act(w,q,Verb.Passenger);
            p.Pos=q.Pos=Vector3.up*15f;
            var cast=new FarmCommand {Action=Verb.Cast,Target=4};
            Check(!FarmCommands.Preview(w,p.Id,cast),"no daytime fishing");
            Farm.Tick(w,WorldQuery.NightAt+.3f);
            p.Pos=q.Pos=SkyFishing.FishAt(w,4);
            Act(w,p,Verb.Cast,target:4);
            Check(!FarmCommands.Preview(w,q.Id,cast),"one line per fish");
            Act(w,q,Verb.Cast,target:5);
            Farm.Tick(w,2.1f);
            Act(w,p,Verb.Reel,target:1);
            Act(w,q,Verb.Reel,target:1);
            Farm.Tick(w,1.76f);
            Check(!SkyFishing.InSky(w,4)&&!SkyFishing.InSky(w,5)&&p.Pack[ItemId.Spark]==1&&q.Pack[ItemId.Spark]==1&&p.Landed==1&&q.Landed==1&&p.Hook==0&&q.Hook==0,"two rods, separate catches");
            p.Pos=SkyFishing.FishAt(w,1);
            Act(w,p,Verb.Cast,target:1);
            Farm.Tick(w,1.5f);
            for(int i=0;i<6&&p.Hook!=0;i++)
            {
                Act(w,p,Verb.Reel,target:1);
                Farm.Tick(w,1);
                if(p.Hook==0) break;
                Act(w,p,Verb.Reel,target:0);
                Farm.Tick(w,.65f);
            }
            Check(p.Pack[ItemId.Whale]==1 && p.Landed==2 && p.Hook==0,"large catch");
            Farm.Tick(w,WorldQuery.DayLength-w.Time+.3f);
            Check(w.Caught==0 && !SkyFishing.InSky(w,1),"school reset at dawn");
        }

        static void CheckTaming()
        {
            var w=Farm.Create(80);
            var keeper=Farm.Join(w,1,"А");
            var rider=Farm.Join(w,2,"Б");
            Farm.Tick(w,WorldQuery.NightAt+.5f);
            foreach(int target in new[]{1,2})
            {
                var kind=target==1?MountKind.Spark:MountKind.Whale;
                var tame=new FarmCommand { Action=Verb.Tame, Target=target };
                var mount=new FarmCommand { Action=Verb.Mount, Target=target };
                Check(!FarmCommands.Preview(w,keeper.Id,tame) && !FarmCommands.Preview(w,rider.Id,mount),"need catch before taming");
                PackEconomy.AddCatch(w,keeper.Pack,target==2);
                PackEconomy.AddCatch(w,keeper.Pack,target==2);
                int used=keeper.Pack.Load;
                Check(FarmCommands.Preview(w,keeper.Id,tame) && !SkyFishing.Tamed(w,kind) && keeper.Pack.Load==used,"tame preview only");
                Act(w,keeper,Verb.Tame,target:target);
                Check(SkyFishing.Tamed(w,kind) && SkyFishing.Favourite(w,keeper)==kind && !keeper.Flying,"new companion");
                Check(keeper.Pack.Load==used-1 && (target==1?keeper.Pack[ItemId.Spark]:keeper.Pack[ItemId.Whale])==1,"exactly one catch consumed");
                Check(!FarmCommands.Preview(w,rider.Id,tame),"already tamed for crew");
                FarmCommands.Apply(w,rider.Id,tame);
                Check(keeper.Pack.Load==used-1,"repeat tame does not waste fish");
                Act(w,rider,Verb.Mount,target:target);
                Check(SkyFishing.Riding(rider) && rider.Ride==kind && rider.Pos.y==0 && !keeper.Flying,"shared mount");
                rider.Pos=SkyFishing.FishAt(w,1);
                var cast=new FarmCommand { Action=Verb.Cast, Target=1 };
                Check(SkyFishing.InSky(w,1)&&FarmCommands.Preview(w,rider.Id,cast),"rod on mount");
                FarmCommands.Apply(w,rider.Id,cast);
                Check(rider.Hook==1&&!FarmCommands.Preview(w,rider.Id,mount),"fish while mounted, no remount in flight");
                Check(!FarmCommands.Preview(w,rider.Id,new FarmCommand { Action=Verb.Flight }),"cannot leave flying fish");
                var landing=target==1?new Vector3(-20,0,0):new Vector3(22,0,-2);
                rider.Pos=landing;
                Act(w,rider,Verb.Flight);
                Check(!rider.Flying && !SkyFishing.Riding(rider) && rider.Pos==landing && SkyFishing.Tamed(w,kind),"land in pen");
            }
            Check(SkyFishing.Tamed(w,MountKind.Spark) && SkyFishing.Tamed(w,MountKind.Whale),"both species retained");
            Check(!FarmCommands.Preview(w,rider.Id,new FarmCommand {Action=Verb.Mount,Target=3}),"invalid composite companion");
            rider.Pos=SkyFishing.AirPad;
            Act(w,rider,Verb.Flight);
            rider.Pos=SkyFishing.FishAt(w,1);
            Act(w,rider,Verb.Cast,target:1);
            Check(rider.Ride==MountKind.Car && rider.Hook==1,"rod available in car");
            rider.Pos=SkyFishing.AirPad;
            Act(w,rider,Verb.Flight);
            Check(!rider.Flying && rider.Hook==0,"landing releases line");
        }
    }
}
