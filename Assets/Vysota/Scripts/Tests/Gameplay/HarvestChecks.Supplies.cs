using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public static partial class HarvestChecks
    {
        public static void Supplies()
        {
            var rules=GameRules.Current.Cultivation;
            int count=rules.StumpCount+rules.ScrapCount;
            var starts=new System.Collections.Generic.HashSet<Vector3>();
            for(int seed=0;seed<32;seed++)
            {
                var island=Farm.Create(seed);
                var spots=island.Sites.Where(FieldSupplies.Resource).ToList();
                Check(spots.Count(s=>s.Kind==SiteKind.Stump)==rules.StumpCount&&
                    spots.Count(s=>s.Kind==SiteKind.Scrap)==rules.ScrapCount,"supply counts");
                starts.Add(spots.First().Pos);
                island.Sites.RemoveAll(FieldSupplies.Resource);
                foreach(var s in spots)
                {
                    Check(Meadow.ClearGround(island,s.Pos)&&Farm.CanPlace(island,s.Pos),"free resource ground");
                    Check(spots.All(t=>t==s||Vector3.Distance(t.Pos,s.Pos)>rules.SupplySpacing),"supply spacing");
                }
            }
            Check(starts.Count>16,"varied starting locations");

            var w=Farm.Create(941);
            var p=Farm.Join(w,1,"Host","owner");
            var other=Farm.Join(w,2,"Helper","friend");
            foreach(var s in w.Sites.Where(FieldSupplies.Resource).ToArray())
            {
                p.Pos=other.Pos=s.Pos+Vector3.back;
                var request=Requests.Use(s.Id,Tool.Empty,s.Pos);
                if(s.Kind==SiteKind.Stump)
                {
                    Hold(w,p,ItemId.Hoe);
                    Act(w,p,request,false);
                    Hold(w,p,ItemId.Axe);
                    Hold(w,other,ItemId.Axe);
                }
                Act(w,p,request);
                Act(w,other,request,false);
                Check(WorldQuery.FindSite(w,s.Id)==null&&Farm.CanPlace(w,s.Pos),"old square free");
                Hold(w,p,ItemId.Hoe);
                Act(w,p,Requests.Use(0,Tool.Hoe,s.Pos));
            }
            Check(!w.Sites.Any(FieldSupplies.Resource)&&w.SupplyReturns.Count==count,"exhausted island");
            var harvested=w.SupplyReturns.ToArray();
            float first=harvested.Min(s=>s.Cooldown);
            Farm.Tick(w,first-.5f);
            Check(!w.Sites.Any(FieldSupplies.Resource),"no early replacement");
            RoundTrip(w,"waiting for resources");
            var restored=Wire.Decode<WorldState>(Wire.Encode(w));
            Farm.Tick(w,1);
            Check(w.Sites.Any(s=>s.Kind==SiteKind.Stump)&&w.SupplyReturns.Count>0,"independent timers");
            Farm.Tick(w,rules.ScrapRegrowth);
            Farm.Tick(restored,1);Farm.Tick(restored,rules.ScrapRegrowth);
            var returned=w.Sites.Where(FieldSupplies.Resource).ToList();
            Check(returned.Count==count&&w.SupplyReturns.Count==0,"supply population recovers");
            Check(returned.All(s=>WorldQuery.FindSite(restored,s.Id)?.Pos==s.Pos),"same respawn after reload");
            foreach(var old in harvested)
                Check(WorldQuery.FindSite(w,old.Id)==null&&w.Sites.Any(t=>t.Kind==SiteKind.Tilled&&t.Pos==old.Pos)&&
                    returned.All(t=>t.Pos!=old.Pos),"new ID and planted square preserved");
            RoundTrip(w,"scattered supplies");

            var legacy=Farm.Create(141);
            var spent=legacy.Sites.First(s=>s.Kind==SiteKind.Scrap);
            spent.Cooldown=23;
            FieldSupplies.Import(legacy);
            Check(WorldQuery.FindSite(legacy,spent.Id)==null&&legacy.SupplyReturns.Single().Cooldown==23,"legacy timer");
            // Fill every candidate patch with bushes just before the timer expires.
            Farm.Tick(legacy,22.75f);
            var cover=legacy.Works.Meadow;
            for(int i=0;i<cover.Length;i++)cover[i]=-1;
            Farm.Tick(legacy,.5f);
            Check(legacy.SupplyReturns.Single().Cooldown>0&&legacy.Sites.Count(FieldSupplies.Resource)==count-1,
                "wait when every patch is occupied");
            for(int i=0;i<cover.Length;i++)cover[i]=0;
            Farm.Tick(legacy,IslandPlan.Rules.BloomSeconds+1);
            Check(legacy.SupplyReturns.Count==0&&legacy.Sites.Count(FieldSupplies.Resource)==count&&
                legacy.Sites.All(s=>s.Pos!=spent.Pos),"legacy replacement");
        }
    }
}
