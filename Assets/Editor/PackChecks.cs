using System;
using Vysota.Net;

namespace Vysota
{
    public static class PackChecks
    {
        static void Check(bool ok,string hint)
        {
            if(!ok)throw new InvalidOperationException("Pack: "+hint);
        }
        static void Verify(WorldState w)
        {
            int[] stock={0,w.Harvest[0],w.Harvest[1],w.Harvest[2],w.Wood,w.Iron,
                w.SmallFish,w.BigFish,w.Fertilizer,w.Seeds[0],w.Seeds[1],w.Seeds[2],
                w.Workshop.Boards,w.Workshop.Frames,w.Workshop.Plates,w.Workshop.Drives};
            Check(w.Slots.Length==PackInventory.PackSlots,"grid shape");
            int load=0;
            foreach(int slot in w.Slots)
            {
                if(slot==0)continue;
                int kind=PackInventory.StackKind(slot),count=PackInventory.StackCount(slot);
                Check(kind>0&&kind<=PackInventory.PackKinds&&count>=1&&count<=PackInventory.StackLimit(kind),"invalid item");
                stock[kind]-=count;
                if(kind<=7)load+=count;
            }
            Check(load==PackEconomy.PackUsed(w)&&load<=PackEconomy.PackCapacity(w),"weight");
            for(int i=1;i<stock.Length;i++)Check(stock[i]==0,"mismatch for item "+i);
        }
        static int Find(WorldState w,int kind)=>Array.FindIndex(w.Slots,x=>PackInventory.StackKind(x)==kind);
        static void Unchanged(WorldState w,int[] slots)
        {
            for(int i=0;i<slots.Length;i++)Check(w.Slots[i]==slots[i],"unexpected change at cell "+i);
        }
        static void Move(WorldState w,Worker p,int origin,int dest,bool half=false)
        {
            var cmd=PackInventory.StackMove(w,origin,dest,half);
            var before=(int[])w.Slots.Clone();
            Check(FarmCommands.Preview(w,p.Id,cmd),"move rejected "+origin+" -> "+dest);
            Unchanged(w,before);
            FarmCommands.Apply(w,p.Id,cmd);
            Verify(w);
        }
        static void Reject(WorldState w,Worker p,FarmCommand cmd)
        {
            var before=(int[])w.Slots.Clone();
            Check(!FarmCommands.Preview(w,p.Id,cmd),"unexpected preview");
            FarmCommands.Apply(w,p.Id,cmd);
            Unchanged(w,before);
            Verify(w);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check pack grid")]
#endif
        public static void Run()
        {
            var w=Farm.Create(876);
            w.Wood=13;w.Iron=4;w.Slots=null;
            var a=Farm.Join(w,1,"А");
            var b=Farm.Join(w,2,"Б");
            Verify(w);
            Check(PackInventory.StackCount(w.Slots[0])==8&&PackInventory.StackCount(w.Slots[1])==5,"migration stacks");
            Move(w,a,1,20,true);
            Check(PackInventory.StackCount(w.Slots[1])==2&&PackInventory.StackCount(w.Slots[20])==3,"odd split");
            int iron=Find(w,5);
            Reject(w,b,PackInventory.StackMove(w,20,iron,true));
            Reject(w,b,PackInventory.StackMove(w,20,0));
            Reject(w,b,PackInventory.StackMove(w,0,24));
            Reject(w,b,PackInventory.StackMove(w,20,20));
            Move(w,a,0,20);
            Check(PackInventory.StackCount(w.Slots[20])==8&&PackInventory.StackCount(w.Slots[0])==3,"merge with remainder");
            Move(w,b,0,iron);
            Check(PackInventory.StackKind(w.Slots[0])==5&&PackInventory.StackKind(w.Slots[iron])==4,"swap");
            Move(w,b,iron,1);
            Check(w.Slots[iron]==0&&PackInventory.StackCount(w.Slots[1])==5,"merge");

            var staleSource=PackInventory.StackMove(w,1,21);
            var staleDestination=PackInventory.StackMove(w,20,21);
            var independent=PackInventory.StackMove(w,0,22);
            Move(w,a,1,21);
            Reject(w,b,staleSource);
            Reject(w,b,staleDestination);
            Check(FarmCommands.Preview(w,b.Id,independent),"unrelated move rejected");
            FarmCommands.Apply(w,b.Id,Wire.Decode<FarmCommand>(Wire.Encode(independent)));
            Check(w.Slots[0]==0&&PackInventory.StackKind(w.Slots[22])==5,"remote command");
            var restored=Wire.Decode<WorldState>(Wire.Encode(w));
            PackEconomy.NormalizePack(restored);
            Unchanged(restored,w.Slots);
            Verify(restored);

            w.Money=PackEconomy.FirstPackCost+22;w.Harvest[1]=3;
            PackInventory.SyncPack(w);
            FarmCommands.Apply(w,a.Id,new FarmCommand{Action=Verb.Craft,Tool=Tool.Pack});
            Check(w.PackLevel==1&&w.Wood==10&&w.Iron==2,"upgrade");
            FarmCommands.Apply(w,a.Id,new FarmCommand{Action=Verb.Craft,Tool=Tool.Fertilizer});
            Check(w.Fertilizer==4,"craft");
            Verify(w);
            PackEconomy.AddCatch(w,true);
            Verify(w);
            FarmCommands.Apply(w,b.Id,new FarmCommand{Action=Verb.Tame,Target=2});
            Check(w.BigFish==0&&w.Tamed==2,"tame");
            Verify(w);
            FarmCommands.Apply(w,a.Id,new FarmCommand{Action=Verb.Sell});
            Verify(w);

            // A fully fragmented grid may not prevent the crew from picking up
            // a new type of item while the backpack still has weight capacity.
            var full=Farm.Create(101);
            full.Wood=24;full.Iron=0;full.Seeds=new int[3];
            full.Slots=new int[PackInventory.PackSlots];
            for(int i=0;i<full.Slots.Length;i++)full.Slots[i]=(1<<4)|4;
            PackEconomy.NormalizePack(full);
            Verify(full);
            PackEconomy.AddCatch(full,false);
            Check(Find(full,6)>=0&&full.Wood==24,"fragmentation");
            Verify(full);
            full.Slots=new[]{-1,15,416};
            PackEconomy.NormalizePack(full);
            Verify(full);

            // Repeated legitimate and rejected moves on the same shared bag.
            var random=new Random(123);
            for(int i=0;i<1000;i++)
            {
                int from=random.Next(PackInventory.PackSlots),dest=random.Next(PackInventory.PackSlots);
                var cmd=PackInventory.StackMove(w,from,dest,random.Next(2)==0);
                FarmCommands.Apply(w,i%2==0?a.Id:b.Id,cmd);
                Verify(w);
            }
#if UNITY_EDITOR
            UnityEngine.Debug.Log("Vysota pack checks passed");
#endif
        }
    }
}
