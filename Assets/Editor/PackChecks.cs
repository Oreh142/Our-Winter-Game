using System;
using System.IO;
using System.Linq;
using Vysota.Net;

namespace Vysota
{
    public static class PackChecks
    {
        static void Check(bool ok,string hint)
        {
            if(!ok)throw new InvalidOperationException("Pack: "+hint);
        }

        public static void Run()
        {
            var w=Farm.Create(100);
            var a=Farm.Join(w,1,"А");
            var b=Farm.Join(w,2,"Б");
            var bag=a.Pack;
            Check(bag!=b.Pack&&bag[ItemId.Sickle]==1&&bag[ItemId.Axe]==1&&bag[ItemId.Sapling]==4,"starter");
            Check(!bag.TryAdd(ItemId.Axe)&&!bag.TryAdd((ItemId)400)&&!bag.TryRemove(ItemId.Wood,-1),"invalid grant");
            var other=Wire.Encode(b.Pack);
            void Invoke(FarmCommand cmd,bool allowed=true)
            {
                var before=Wire.Encode(w);
                Check(FarmCommands.Preview(w,a.Id,cmd)==allowed,"decision "+cmd.Action);
                Check(before.SequenceEqual(Wire.Encode(w)),"preview changed world");
                FarmCommands.Apply(w,a.Id,Wire.Decode<FarmCommand>(Wire.Encode(cmd)));
                if(!allowed)Check(before.SequenceEqual(Wire.Encode(w)),"rejection changed world");
                Check(other.SequenceEqual(Wire.Encode(b.Pack)),"wrong owner");
            }
            FarmCommand Move(int from,int to,bool half=false)=>PackInventory.StackMove(bag,from,to,half);
            bag.SetStock(ItemId.Wood,21);
            int wood=bag.Find(ItemId.Wood),iron=bag.Find(ItemId.Iron);
            int partial=Enumerable.Range(0,Inventory.Size).First(i=>bag[i]==new ItemStack(ItemId.Wood,5));
            Invoke(Move(partial,20,true));
            Check(bag[20].Count==3&&bag[partial].Count==2,"odd split");
            Invoke(Move(20,iron,true),false);
            Invoke(Move(20,wood),false);
            Invoke(Move(wood,Inventory.Size),false);
            Invoke(Move(20,20),false);
            Invoke(Move(wood,20));
            Check(bag[20].Count==16&&bag[wood].Count==3,"partial merge");
            Invoke(Move(wood,iron));
            Check(bag[wood].Id==ItemId.Iron&&bag[iron].Id==ItemId.Wood,"swap");
            Invoke(Move(iron,partial));
            Check(bag[iron].Empty&&bag[partial].Count==5,"merge");
            var stale=Move(partial,21);
            var blocked=Move(20,21);
            var independent=Move(wood,22);
            Invoke(stale);
            Invoke(stale,false);
            Invoke(blocked,false);
            Invoke(independent);
            Invoke(Move(bag.Find(ItemId.Axe),23,true),false);
            Invoke(Move(bag.Find(ItemId.Sapling),23,true));
            Check(bag[23]==new ItemStack(ItemId.Sapling,2),"sapling stack");
            Check(!bag.TryExchange(new[]{new ItemStack(ItemId.Wood,17),new ItemStack(ItemId.Wood,5)},
                new[]{new ItemStack(ItemId.Boards)})&&bag[ItemId.Wood]==21,"atomic repeated cost");
            var beforeGrant=Wire.Encode(bag);
            Check(!bag.TryExchange(new[]{new ItemStack(ItemId.Iron)},new[]{new ItemStack(ItemId.Wood,int.MaxValue)})&&
                beforeGrant.SequenceEqual(Wire.Encode(bag)),"failed output rolls back");
            Check(!PackEconomy.Receive(w,bag,new[]{new ItemStack(ItemId.Wood,-1)},true,out _)&&
                beforeGrant.SequenceEqual(Wire.Encode(bag)),"negative reward");
            var cells=Enumerable.Repeat(new ItemStack(ItemId.Wood),Inventory.Size).ToArray();
            var split=Inventory.Restore(0,cells);
            Check(split.TryAdd(ItemId.Spark)&&split[ItemId.Wood]==Inventory.Size,"fragmentation");
            cells[0]=new ItemStack((ItemId)999,3);
            try { Inventory.Restore(0,cells); throw new Exception("unknown item accepted"); }
            catch(InvalidDataException) {}
            bag.TryRemove(ItemId.Axe);
            var tree=w.Sites.First(x=>x.Kind==SiteKind.Tree);
            a.Pos=tree.Pos;
            Invoke(new FarmCommand{Action=Verb.ChopTree,Target=tree.Id},false);
            bag.TryAdd(ItemId.Axe);
            bag.TryRemove(ItemId.Sickle);
            var plot=w.Sites.First(x=>x.Kind==SiteKind.Plot);
            plot.Growth=1;a.Pos=plot.Pos;
            Invoke(new FarmCommand{Target=plot.Id},false);
            var beast=new Beast{Id=++w.NextId,Pos=a.Pos,Hp=10,MaxHp=10};
            w.Beasts.Add(beast);
            Invoke(new FarmCommand{Action=Verb.Attack,Target=beast.Id},false);
            w.Beasts.Remove(beast);
            bag.TryAdd(ItemId.Sickle);
            bag.SetStock(ItemId.Iron,3);bag.SetStock(ItemId.Moon,1);w.Money=20;
            Invoke(new FarmCommand{Action=Verb.Craft,Tool=Tool.Sickle});
            Invoke(Move(bag.Find(ItemId.Sickle),19));
            Check(bag[19].Level==1&&Combat.Power(b.Pack)<Combat.Power(bag),"personal upgrade");
            var snapshot=Wire.Decode<WorldState>(Wire.Encode(w));
            Check(Wire.Encode(snapshot).SequenceEqual(Wire.Encode(w)),"snapshot layout");
            var rng=new Random(123);
            var totals=Items.All.ToDictionary(x=>x.Id,x=>bag[x.Id]);
            for(int i=0;i<1000;i++)
            {
                FarmCommands.Apply(w,a.Id,Move(rng.Next(Inventory.Size),rng.Next(Inventory.Size),rng.Next(2)==0));
                foreach(var pair in totals)Check(bag[pair.Key]==pair.Value,"move lost "+pair.Key);
            }
            HotbarChecks();
            CheckMigration();
            UnityEngine.Debug.Log("Vysota personal inventory checks passed");
        }

        static void HotbarChecks()
        {
            var w=Farm.Create(97);
            var p=Farm.Join(w,10,"A");
            var bag=p.Pack;
            void Run(FarmCommand cmd,bool expected)
            {
                var before=Wire.Encode(w);
                Check(FarmCommands.Preview(w,p.Id,cmd)==expected&&before.SequenceEqual(Wire.Encode(w)),"hotbar preview "+cmd.Action);
                FarmCommands.Apply(w,p.Id,cmd);
                if(!expected)Check(before.SequenceEqual(Wire.Encode(w)),"hotbar rejection "+cmd.Action);
            }
            Check(bag.Held.Id==ItemId.Sickle&&bag[ItemId.WateringCan]==1,"initial tool");
            Run(PackInventory.Select(Inventory.Hotbar),false);
            Run(PackInventory.Select(-1),false);
            var tree=w.Sites.First(x=>x.Kind==SiteKind.Tree);
            p.Pos=tree.Pos;
            var chop=new FarmCommand{Action=Verb.ChopTree,Target=tree.Id};
            Run(chop,false);
            int axe=bag.Find(ItemId.Axe);
            Run(PackInventory.Select(axe),true);
            Run(PackInventory.StackMove(bag,axe,35),true);
            Run(chop,false);
            Check(bag.Held.Empty,"empty hand");
            var swap=PackInventory.Equip(bag,35,axe);
            Run(swap,true);Run(swap,false);
            Run(chop,true);
            var plot=w.Sites.First(x=>x.Kind==SiteKind.Plot);
            p.Pos=plot.Pos;
            Run(new FarmCommand{Target=plot.Id},false);
            plot.Growth=1;
            Run(new FarmCommand{Target=plot.Id},false);
            Run(new FarmCommand{Action=Verb.Attack},false);
            p.Pos=new UnityEngine.Vector3(0,0,-3);
            int seed=bag.Find(ItemId.RyeSeed);
            Run(PackInventory.StackMove(bag,seed,34,true),true);
            var plant=new FarmCommand{Tool=Tool.Rye,Point=new UnityEngine.Vector3(0,0,-1.5f)};
            Run(plant,false);
            Run(PackInventory.Select(seed),true);
            int stock=bag[seed].Count;
            var spare=bag[34];
            Run(plant,true);
            Check(bag[seed].Count==stock-1&&bag[34]==spare,"exact active stack");
            Run(PackInventory.StackMove(bag,seed,32),true);
            Check(bag.Held.Empty&&bag[ItemId.RyeSeed]>0,"no implicit re-equip");
            var copy=Wire.Decode<Inventory>(Wire.Encode(bag));
            Check(copy.ActiveSlot==seed&&copy.Held.Empty&&copy[34]==spare,"empty slot persists");
        }

        static void CheckMigration()
        {
            // Generated with the 0A serializer at 12c9b60. Two workers and a stale rye slot.
            var body=Convert.FromBase64String(
                "AQEAAAAAAAAAAAAAAAAAAAEBBQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQUAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AQUAAAAAAAAAAAAAAAAAAAAAAAAAAAABBQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAED" +
                "AAIAAAAAAAAAAQAAAAAAAAADAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAA" +
                "FwAAAAAAAAABAwAFAAAABgAAAAcAAAACAAAAAQAAARgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADQAAAAAAAAAhAAAAAAAAABBAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAA" +
                "AAAAAAABAAAAAACwQAAAAAAAAKDAAAAAAAAAAAAAAAAAAQAAADRDAAAAAAsAAAABAgABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAZAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAQJBMQAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAZAAAAAAAAAACAAAAAAAAAAAAAAAAAAAAAQJBMgAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAMAAAAAAAAAAAAAAAED" +
                "AAAAAAAAAAAAAAAAAAAAAAABAAAAAgAAAA==");
            string path=Path.Combine(UnityEngine.Application.temporaryCachePath,Guid.NewGuid()+".test");
            try
            {
                using(var hash=System.Security.Cryptography.SHA256.Create())
                using(var file=new BinaryWriter(File.Create(path)))
                {
                    file.Write(0x5659530A);
                    file.Write(hash.ComputeHash(body));
                    file.Write(body);
                }
                var old=FarmSave.Load(path);
                var bag=old.Workers[0].Pack;
                Check(bag.Tier==1&&bag.Level(ItemId.Sickle)==2&&bag[ItemId.Axe]==1,"legacy tools");
                Check(bag[19].Count==3&&bag[21].Count==8&&bag[ItemId.Wood]==11&&bag[ItemId.Rye]==2,"legacy grid");
                Check(bag[ItemId.Boards]==3&&bag[ItemId.Sprinkler]==2&&bag[ItemId.Sapling]==23&&
                    old.Workshop.Rank==1&&old.Workers[1].Pack[ItemId.Boards]==0,"legacy personal stock");
                FarmSave.Save(old,path);
                FarmSave.Save(FarmSave.Load(path),path);
                Check(File.ReadAllBytes(path+".v08").Skip(36).SequenceEqual(body)&&
                    Wire.Encode(bag).SequenceEqual(Wire.Encode(FarmSave.Load(path).Workers[0].Pack)),"backup and second load");
            }
            finally
            {
                File.Delete(path);File.Delete(path+".bak");File.Delete(path+".v08");
            }
        }
    }
}
