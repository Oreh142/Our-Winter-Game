using System;
using System.Linq;
using UnityEngine;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class GroveChecks
    {
        static void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Grove: "+reason);
        }

        static FarmCommand Plant(V pos)=>new FarmCommand{Action=Verb.PlantTree,Point=pos};
        static FarmCommand Chop(int id)=>new FarmCommand{Action=Verb.ChopTree,Target=id};

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Vysota/Check forestry")]
#endif
        public static void Run()
        {
            var w=Farm.Create(1978);
            var p=Farm.Join(w,11,"Лесник");
            var q=Farm.Join(w,12,"Плотник");
            p.HoldItem(ItemId.Axe);q.HoldItem(ItemId.Axe);
            Require(p.Pack[ItemId.Sapling]==4,"starter seedlings");
            var forest=w.Sites.FindAll(s=>s.Kind==SiteKind.Tree);
            Require(forest.Count>=16&&forest.TrueForAll(s=>s.Growth==1&&s.Cuts==0),"initial mature grove");
            int n=w.Sites.Count;
            Forestry.SeedGrove(w,0);
            Forestry.SeedGrove(w,4);
            Require(w.Sites.Count==n,"migration is idempotent");
            var first=forest.Find(s=>s.Pos==Forestry.MeadowBirch);
            Require(first!=null,"meadow tree");
            Require(!FarmCommands.Preview(w,p.Id,Chop(1))&&!FarmCommands.Preview(w,p.Id,Chop(first.Id)),"invalid and far targets");
            p.Pos=first.Pos-V.forward*2.36f;
            q.Pos=first.Pos-V.right*2.23f;
            var cut=Chop(first.Id);
            var before=Wire.Encode(w);
            Require(FarmCommands.Preview(w,p.Id,cut)&&before.SequenceEqual(Wire.Encode(w)),"read-only hint");
            int wood=p.Pack[ItemId.Wood];
            FarmCommands.Apply(w,p.Id,cut);
            FarmCommands.Apply(w,p.Id,cut);
            Require(first.Cuts==1&&p.Pack[ItemId.Wood]==wood,"one hit per swing");
            var copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Require(WorldQuery.FindSite(copy,first.Id).Cuts==1&&copy.Workers[0].Pack[ItemId.Sapling]==4,"partial cut late join");
            FarmCommands.Apply(w,q.Id,cut);
            Require(first.Cuts==2,"shared progress");
            Farm.Tick(w,Forestry.ChopInterval+.07f);
            FarmCommands.Apply(w,p.Id,cut);
            FarmCommands.Apply(w,q.Id,cut);
            Require(WorldQuery.FindSite(w,first.Id)==null&&p.Pack[ItemId.Sapling]==5&&p.Pack[ItemId.Wood]==wood+5,"one harvest");
            Require(!FarmCommands.Preview(w,q.Id,cut),"stale id");

            V spot=new(-7.13f,0,7.38f);
            p.Pos=spot-V.forward*2.45f;
            q.Pos=spot-V.right*2.51f;
            p.HoldItem(ItemId.Sapling);q.HoldItem(ItemId.Sapling);
            var sow=Plant(spot);
            Require(!FarmCommands.Preview(w,p.Id,Plant(new V(float.NaN,0,8))),"finite");
            Require(!FarmCommands.Preview(w,p.Id,Plant(p.Pos)),"occupied by player");
            Require(!FarmCommands.Preview(w,p.Id,Plant(WorldQuery.Well)),"protected well");
            before=Wire.Encode(w);
            Require(FarmCommands.Preview(w,p.Id,sow)&&before.SequenceEqual(Wire.Encode(w)),"preview costs nothing");
            FarmCommands.Apply(w,p.Id,Wire.Decode<FarmCommand>(Wire.Encode(sow)));
            FarmCommands.Apply(w,q.Id,sow);
            var young=w.Sites.Find(s=>s.Kind==SiteKind.Tree&&s.Pos==spot);
            Require(young!=null&&young.Pos!=WorldQuery.Snap(spot)&&p.Pack[ItemId.Sapling]==4,"free placement race");
            p.HoldItem(ItemId.Axe);
            Require(!Farm.CanPlace(w,spot)&&!FarmCommands.Preview(w,p.Id,Chop(young.Id)),"immature and occupied");
            Farm.Tick(w,10);
            Require(young.Growth>0&&young.Growth<1,"growth");
            copy=Wire.Decode<WorldState>(Wire.Encode(w));
            Require(WorldQuery.FindSite(copy,young.Id).Growth==young.Growth,"growth late join");
            Farm.Tick(w,Forestry.TreeSeconds*1.2f);
            Require(young.Growth==1&&FarmCommands.Preview(w,p.Id,Chop(young.Id)),"grown");

            p.HoldItem(ItemId.Sapling);
            V cedar=IslandPlots.IslandCenter(4)+new V(.43f,0,1.23f);
            p.Pos=cedar-V.forward*2.25f;
            Require(!FarmCommands.Preview(w,p.Id,Plant(cedar)),"closed island");
            w.Money=IslandPlots.IslandPrice(4);
            FarmCommands.Apply(w,p.Id,new FarmCommand{Action=Verb.BuyIsland,Target=4});
            Require(w.Sites.Exists(s=>s.Kind==SiteKind.Tree&&IslandPlots.IslandAt(s.Pos)==4),"cedar reserve");
            Require(FarmCommands.Preview(w,p.Id,Plant(cedar)),"owned island");
            p.Pack.SetStock(ItemId.Sapling,0);
            Require(!FarmCommands.Preview(w,p.Id,Plant(cedar)),"out of seedlings");
#if UNITY_EDITOR
            Debug.Log("Vysota grove checks passed");
#endif
        }
    }
}
