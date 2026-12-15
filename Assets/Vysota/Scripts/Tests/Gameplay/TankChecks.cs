using System;
using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static class TankChecks
    {
        static void Check(bool test,string reason)
        {
            if(!test)throw new Exception("Irrigation: "+reason);
        }

        public static void Run()
        {
            var w=Farm.Create(700);
            var a=Farm.Join(w,88,"Anna");
            var b=Farm.Join(w,89,"Paul");
            FarmChecks.Plant(w,a,Tool.Rye,Vector3.zero);
            FarmChecks.Plant(w,a,Tool.Beet,Vector3.right*1.5f);
            FarmChecks.Plant(w,a,Tool.Moon,Vector3.left*1.5f);
            var here=Vector3.back*1.5f;
            var place=Requests.Use(0, Tool.Sprinkler, here);
            Check(!FarmCommands.Preview(w,a.Id,place),"assembly is required");
            a.Pack.SetStock(ItemId.Sprinkler,2);
            a.HoldItem(ItemId.Sprinkler);
            b.Pos=here;
            FarmCommands.Apply(w,a.Id,place);
            Check(a.Pack[ItemId.Sprinkler]==2,"occupied tile keeps the item");
            b.Pos=a.Pos;
            FarmCommands.Apply(w,a.Id,place);
            var tank=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            a.HoldItem(ItemId.WateringCan);b.HoldItem(ItemId.WateringCan);
            var pour=Requests.Use(tank.Id, default, default);
            var dry=w.Sites.Find(s=>s.Kind==SiteKind.Plot);
            Farm.Tick(w,3);
            Check(!dry.Watered&&tank.Tank==0,"empty");
            var before=Wire.Encode(w);
            Check(FarmCommands.Preview(w,a.Id,pour)&&before.SequenceEqual(Wire.Encode(w)),"read-only preview");
            a.Water=1;
            FarmCommands.Apply(w,a.Id,pour);
            Check(tank.Tank==1&&a.Water==0&&!FarmCommands.Preview(w,a.Id,pour),"one dose");
            Farm.Tick(w,2);
            Check(dry.Watered&&tank.Tank==0&&w.Sites.Count(s=>s.Kind==SiteKind.Plot&&!s.Watered)==2,"one plot");
            FarmCommands.Apply(w,b.Id,pour);
            a.Water=WorldQuery.WaterCapacity;
            FarmCommands.Apply(w,a.Id,pour);
            Check(tank.Tank==IrrigationTanks.TankCapacity&&b.Water==0&&a.Water==0,"two watering cans");
            a.Water=WorldQuery.WaterCapacity;
            FarmCommands.Apply(w,a.Id,pour);
            Check(a.Water==WorldQuery.WaterCapacity,"full");
            Farm.Tick(w,4);
            Check(tank.Tank==10,"only two dry beds");
            FarmCommands.Apply(w,a.Id,pour);
            Check(a.Water==4&&tank.Tank==12,"partial transfer");
            a.HoldItem(ItemId.Sprinkler);
            var second=new Vector3(1.5f,0,-1.5f);
            FarmCommands.Apply(w,a.Id,Requests.Use(0, Tool.Sprinkler, second));
            a.HoldItem(ItemId.WateringCan);
            var other=w.Sites.Last(s=>s.Kind==SiteKind.Sprinkler);
            FarmCommands.Apply(w,a.Id,Requests.Use(other.Id, default, default));
            dry.Watered=false;
            Farm.Tick(w,20);
            Check(other!=tank&&tank.Tank+other.Tank==15,"overlap and idle");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(WorldQuery.FindSite(copy,other.Id).Tank==other.Tank,"replication");
            var remote=Farm.Join(w,90,"Distant");
            remote.Pos=WorldQuery.Depot;remote.HoldItem(ItemId.WateringCan);
            Check(!FarmCommands.Preview(w,remote.Id,pour),"distance");
            Debug.Log("Vysota water OK | empty | overlapping | partial refill | idle | snapshot");
        }
    }
}
