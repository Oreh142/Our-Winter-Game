using System;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class WorkshopChecks
    {
        static void Check(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Workshop: "+message);
        }
        static void Command(WorldState w,Worker p,FarmCommand cmd,bool allowed=true)
        {
            byte[] before=Wire.Encode(w);
            Check(FarmCommands.Preview(w,p.Id,cmd)==allowed,cmd.Action+" "+cmd.Count+" / "+FarmCommands.Hint(w,p.Id,cmd));
            Check(before.SequenceEqual(Wire.Encode(w)),"preview mutation");
            FarmCommands.Apply(w,p.Id,Wire.Decode<FarmCommand>(Wire.Encode(cmd)));
            if(!allowed)Check(before.SequenceEqual(Wire.Encode(w)),"rejected command spent resources");
        }
        static FarmCommand Job(int id,byte n)=>new(){Action=Verb.Produce,Target=id,Count=n};

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check workshop")]
#endif
        public static void Run()
        {
            var w=Farm.Create(781);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"Б");
            var a=w.Workshop;
            Site Station(int type)=>WorldQuery.FindSite(w,a.Home[type-1]);
            for(int i=1;i<=3;i++)Check(Station(i).Table==i&&Production.PublicTable(w,Station(i)),"starter station");
            V free=new(0,0,-1.5f);
            var install=new FarmCommand{Tool=Tool.Sprinkler,Point=free};
            Command(w,p,install,false);
            Command(w,p,Job(a.Home[0],1),false);
            p.Pos=Station(1).Pos+V.back;
            Command(w,p,Job(a.Home[0],3),false);
            Command(w,p,Job(a.Home[0],0),false);
            Command(w,p,Job(a.Home[0],1));
            Check(a.Boards==2&&w.Wood==2&&PackEconomy.PackUsed(w)==3,"timber conversion");
            int slot=Array.FindIndex(w.Slots,v=>PackInventory.StackKind(v)==12);
            Check(slot>=0&&PackInventory.StackCount(w.Slots[slot])==2,"stack missing");
            Command(w,p,PackInventory.StackMove(w,slot,23,true));
            Check(PackInventory.StackCount(w.Slots[23])==1,"split components");
            Command(w,p,new FarmCommand{Action=Verb.Remove,Target=a.Home[0]},false);
            void Craft(params byte[] codes)
            {
                foreach(var code in codes)
                {
                    var table=Station(Production.RecipeTable(code));
                    p.Pos=table.Pos+V.back;
                    Command(w,p,Job(table.Id,code));
                }
            }
            Craft(1,1,2,3,4);
            Check(a.Frames==1&&a.Drives==1&&a.Plates==0&&a.Boards==0,"components");
            q.Pos=Station(3).Pos+V.forward;
            Craft(5);
            Command(w,q,Job(a.Home[2],5),false);
            Check(a.Sprinklers==1&&a.Frames==0&&a.Drives==0,"double crafting");
            p.Pos=free;
            Command(w,p,install,false);
            p.Pos=free+V.back*2;
            Command(w,p,install);
            Check(a.Sprinklers==0,"installation charge");
            var machine=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Command(w,p,new FarmCommand{Action=Verb.Remove,Target=machine.Id});
            Check(a.Sprinklers==1&&w.Wood==0&&w.Iron==0,"dismantle");
            w.Wood=16;w.Iron=8;w.Money=72;w.Harvest[2]=3;
            PackInventory.SyncPack(w);
            Craft(1,1,1,1,2,3,3,3,4,4,6);
            Check(w.Wood==12&&w.Iron==5&&a.Beacons==1,"beacon chain");
            float range=Progression.Irrigation(w),radius=Progression.BeaconRange(w);
            for(int i=0;i<3;i++)Craft(1,1,1,2,3,4,7);
            Check(w.Money==0&&a.Rank==3&&Progression.Irrigation(w)==range+1.5f&&Progression.BeaconRange(w)==radius+1.5f,"network tuning");
            Command(w,p,Job(a.Home[2],7),false);
            var build=new FarmCommand{Action=Verb.BuildTable,Target=2,Point=free};
            p.Pos=free+V.back*2;
            Command(w,p,build);
            Command(w,p,build,false);
            var field=WorldQuery.FindSite(w,w.NextId);
            Check(field.Table==2&&w.Wood==1&&w.Iron==1&&!Farm.CanPlace(w,free),"remote table");
            Command(w,p,Job(field.Id,3));
            var loaded=Wire.Decode<WorldState>(Wire.Encode(w));
            Production.EnsureTables(loaded);
            Check(Wire.Encode(w).SequenceEqual(Wire.Encode(loaded)),"snapshot idempotence");
            Command(w,p,new FarmCommand{Action=Verb.Remove,Target=field.Id});
            Check(w.Wood==3&&w.Iron==1&&Farm.CanPlace(w,free),"field table refund");
            Command(w,p,Job(field.Id,3),false);

            // A legacy crop and a parked vehicle occupy two preferred locations.
            var old=Farm.Create(20);
            old.Sites.RemoveAll(s=>s.Kind==SiteKind.Workbench);
            old.Workshop=new Workshop();
            old.Sites.Add(new Site{Id=++old.NextId,Kind=SiteKind.Plot,Pos=new V(-12,0,0)});
            old.Cars[0].Pos=new V(-9,0,0);
            var worker=Farm.Join(old,70,"В");worker.Pos=new V(-6,0,0);
            Production.EnsureTables(old);
            Check(old.Sites.Count(s=>s.Kind==SiteKind.Workbench)==3,"migration");
            foreach(var s in old.Sites.Where(s=>s.Kind==SiteKind.Workbench))
            {
                Check((s.Pos-worker.Pos).sqrMagnitude>1&&(s.Pos-old.Cars[0].Pos).sqrMagnitude>6,"migration collision");
                Check(!old.Sites.Any(t=>t!=s&&(t.Pos-s.Pos).sqrMagnitude<1.9f),"site overlap");
            }
            old.Sites.RemoveAll(s=>s.Kind==SiteKind.Workbench);
            old.Workshop=new Workshop();
            for(int x=-8;x<=8;x++)for(int z=-6;z<=8;z++)
            {
                var tile=new V(x*WorldQuery.Grid,0,z*WorldQuery.Grid);
                if(Farm.CanPlace(old,tile))old.Sites.Add(new Site{Id=++old.NextId,Kind=SiteKind.Plot,Pos=tile});
            }
            int before=old.Sites.Count;
            Production.EnsureTables(old);
            Check(old.Sites.Count==before+3,"fully planted legacy migration");
            old.Wood=66;old.Iron=1;old.SmallFish=1;old.BigFish=1;
            old.PackLevel=PackEconomy.MaxPack;old.Harvest=new[]{1,1,1};old.Fertilizer=8;
            old.Workshop.Frames=old.Workshop.Drives=old.Workshop.Boards=old.Workshop.Plates=3;
            PackEconomy.NormalizePack(old);
            Check(PackEconomy.PackUsed(old)==72,"components changed cargo capacity");
            for(int kind=1;kind<=15;kind++)
                Check(old.Slots.Any(cell=>PackInventory.StackKind(cell)==kind),"missing item "+kind+" in packed inventory");
#if UNITY_EDITOR
            Debug.Log("Vysota workshop checks passed");
#endif
        }
    }
}
