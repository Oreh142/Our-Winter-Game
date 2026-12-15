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
        static void Command(WorldState w,Worker p,IServerCall cmd,bool allowed=true)
        {
            byte[] before=Wire.Encode(w);
            Check(FarmCommands.Preview(w,p.Id,cmd)==allowed,cmd+" / "+FarmCommands.Hint(w,p.Id,cmd));
            Check(before.SequenceEqual(Wire.Encode(w)),"preview mutation");
            FarmCommands.Apply(w,p.Id,Wire.RoundTrip(cmd));
            if(!allowed)Check(before.SequenceEqual(Wire.Encode(w)),"rejected command spent resources");
        }
        static IServerCall Job(int id,byte n)=>Requests.Produce(id,n);

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check workshop")]
#endif
        public static void Run()
        {
            var w=Farm.Create(781);
            var p=Farm.Join(w,1,"A");
            var q=Farm.Join(w,2,"B");
            var a=w.Workshop;
            Site Station(int type)=>WorldQuery.FindSite(w,a.Home[type-1]);
            for(int i=1;i<=3;i++)
            {
                var station=Station(i);
                Check(station.Table==i&&Production.PublicTable(w,station),"starter station");
                Check(station.Pos==new V(-12+(i-1)*3,0,0)&&
                    !w.Sites.Any(s=>s!=station&&(s.Pos-station.Pos).sqrMagnitude<1.9f),"starter table position");
            }
            V free=new(0,0,-1.5f);
            var install=Requests.Use(0, Tool.Sprinkler, free);
            Command(w,p,install,false);
            Command(w,p,Job(a.Home[0],1),false);
            p.Pos=Station(1).Pos+V.back;
            Command(w,p,Job(a.Home[0],3),false);
            Command(w,p,Job(a.Home[0],0),false);
            Command(w,p,Job(a.Home[0],1));
            Check(p.Pack[ItemId.Boards]==2&&p.Pack[ItemId.Wood]==2&&p.Pack.Load==3,"timber conversion");
            int slot=p.Pack.Find(ItemId.Boards);
            Check(slot>=0&&p.Pack[slot].Count==2,"stack missing");
            Command(w,p,PackInventory.StackMove(p.Pack,slot,23,true));
            Check(p.Pack[23].Count==1,"split components");
            Command(w,p,Requests.Remove(a.Home[0], default),false);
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
            Check(p.Pack[ItemId.Frame]==1&&p.Pack[ItemId.Drive]==1&&p.Pack[ItemId.Plate]==0&&p.Pack[ItemId.Boards]==0,"components");
            q.Pos=Station(3).Pos+V.forward;
            Craft(5);
            Command(w,q,Job(a.Home[2],5),false);
            Check(p.Pack[ItemId.Sprinkler]==1&&p.Pack[ItemId.Frame]==0&&p.Pack[ItemId.Drive]==0,"double crafting");
            p.HoldItem(ItemId.Sprinkler);
            p.Pos=free;
            Command(w,p,install,false);
            p.Pos=free+V.back*2;
            Command(w,p,install);
            Check(p.Pack[ItemId.Sprinkler]==0,"installation charge");
            var machine=w.Sites.Find(s=>s.Kind==SiteKind.Sprinkler);
            Command(w,p,Requests.Remove(machine.Id, default));
            Check(p.Pack[ItemId.Sprinkler]==1&&p.Pack[ItemId.Wood]==0&&p.Pack[ItemId.Iron]==0,"dismantle");
            p.Pack.SetStock(ItemId.Wood,16);p.Pack.SetStock(ItemId.Iron,8);w.Money=72;p.Pack.SetStock(ItemId.Moon,3);
            Craft(1,1,1,1,2,3,3,3,4,4,6);
            Check(p.Pack[ItemId.Wood]==12&&p.Pack[ItemId.Iron]==5&&p.Pack[ItemId.Beacon]==1,"beacon chain");
            float range=Progression.Irrigation(w),radius=Progression.BeaconRange(w);
            for(int i=0;i<3;i++)Craft(1,1,1,2,3,4,7);
            Check(w.Money==0&&a.Rank==3&&Progression.Irrigation(w)==range+1.5f&&Progression.BeaconRange(w)==radius+1.5f,"network tuning");
            Command(w,p,Job(a.Home[2],7),false);
            var build=Requests.BuildTable(2, free);
            p.Pos=free+V.back*2;
            Command(w,p,build,false);
            Craft(16);
            p.Pos=free+V.back*2;
            p.HoldItem(ItemId.MetalBench);
            Command(w,p,build);
            Command(w,p,build,false);
            var field=WorldQuery.FindSite(w,w.NextId);
            Check(field.Table==2&&p.Pack[ItemId.Wood]==1&&p.Pack[ItemId.Iron]==1&&!Farm.CanPlace(w,free),"remote table");
            Command(w,p,Job(field.Id,3));
            var loaded=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(Wire.Encode(w).SequenceEqual(Wire.Encode(loaded)),"snapshot idempotence");
            Command(w,p,Requests.Remove(field.Id, default));
            Check(p.Pack[ItemId.MetalBench]==1&&p.Pack[ItemId.Wood]==1&&p.Pack[ItemId.Iron]==0&&Farm.CanPlace(w,free),"field table refund");
            Command(w,p,Job(field.Id,3),false);

            q.Pack.Tier=PackEconomy.MaxPack;
            q.Pack.SetStock(ItemId.Wood,51); // five new processed goods at three units each
            q.Pack.SetStock(ItemId.Spark,1);
            q.Pack.SetStock(ItemId.Whale,1);
            q.Pack.SetCrops(1,1,1);
            foreach (var item in Items.All) if (item.Id<=ItemId.School&&q.Pack[item.Id]==0) q.Pack.SetStock(item.Id,3);
            Check(q.Pack.Load==72,"components changed cargo capacity");
            foreach (var item in Items.All)
            {
                if(item.Id<=ItemId.School)Check(q.Pack.Find(item.Id)>=0,"missing item "+item.Id);
                else
                {
                    var fresh=new Inventory();
                    Check(fresh.TryAdd(item.Id)&&fresh.Find(item.Id)>=0&&fresh.Load==0,"carried item "+item.Id);
                }
            }
#if UNITY_EDITOR
            Debug.Log("Vysota workshop checks passed");
#endif
        }
    }
}
