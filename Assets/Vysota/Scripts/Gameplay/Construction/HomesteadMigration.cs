using System.IO;
using UnityEngine;

namespace Vysota
{
    public static class HomesteadMigration
    {
        // Apply once to pre-0.9 saves, before validation and before any guests can join.
        public static void Import(WorldState w)
        {
            if(w.Works?.Buildings==null||w.Tractor==null||w.Sites==null||w.Nursery?.Pens==null||
                w.Works.Seed?.Length!=3||w.Works.Bin?.Length!=4||w.Works.Cart?.Length!=4)
                throw new InvalidDataException("Incomplete legacy homestead");
            var a=w.Works;
            bool cart=a.Puller!=0||a.CartCount>0||a.Cart[3]!=0||a.CartAt!=IslandPlan.CartHome||a.CartRevision!=0||a.Installed(Kit.Trailer);
            bool tractor=cart||a.Tool!=Implement.None||a.Sown>0||a.Harvested>0||a.BinCount>0||a.Bin[3]>0||
                a.Seed[0]+a.Seed[1]+a.Seed[2]>0||a.Fertilizer>0||a.Water>0||a.Installed(Kit.Tank)||
                a.Installed(Kit.Motor)||a.Installed(Kit.Bin)||a.Installed(Kit.Wide)||w.Tractor.Score>0||
                w.Tractor.TowCar!=0||w.Tractor.Pos!=TractorActions.TractorHome||TractorActions.TractorDriver(w)!=null;
            if(tractor)a.Equipment=FarmWorks.TractorKey;
            if(cart)a.Equipment|=FarmWorks.CartKey;
            if(a.Tool is Implement.Drill or Implement.Header or Implement.Spreader)a.Equipment|=1<<(int)a.Tool;
            if(a.Tool==Implement.Tank)a.Kits|=1<<(int)Kit.Tank;
            if(a.Sown>0||a.Seed[0]+a.Seed[1]+a.Seed[2]>0)a.Equipment|=1<<(int)Implement.Drill;
            if(a.Harvested>0||a.Installed(Kit.Bin)||a.BinCount>0||a.Bin[3]>0)a.Equipment|=1<<(int)Implement.Header;
            if(a.Fertilizer>0)a.Equipment|=1<<(int)Implement.Spreader;

            foreach(var p in w.Workers)GiveHoe(p.Pack);
            foreach(var p in w.Absent)GiveHoe(p.Pack);
            for(int k=a.Buildings.Count-1;k>=0;k--)
            {
                var b=a.Buildings[k];
                if(b==null)throw new InvalidDataException("Missing legacy building");
                b.Grant=false;
                if(b.Kind==BuildingKind.Pipe)
                    w.Sites.Add(new Site{Id=b.Id,Kind=SiteKind.Sprinkler,Pos=b.Pos,Tank=IrrigationTanks.TankCapacity});
                else if(b.Kind==BuildingKind.Field)ConvertRows(w,b);
                else continue;
                a.Buildings.RemoveAt(k);
            }
            a.Grants=0;
            a.LayoutRevision++;
            Forestry.OuterGrove(w);
            Meadow.Seed(w);
        }

        static void GiveHoe(Inventory pack)
        {
            if(pack[ItemId.Hoe]==0)pack.TryAdd(ItemId.Hoe);
        }

        // One planted cell per former section preserves yield. Its other three
        // cells are prepared for sowing. Integer offsets avoid midpoint rounding.
        static void ConvertRows(WorldState w,Worksite b)
        {
            var f=b.Field;
            if(f==null)throw new InvalidDataException("Missing legacy rows");
            WorksValidation.CheckField(f);
            for(int i=0;i<FieldState.Count;i++)
            {
                bool planted=f.Crop[i]>0;
                for(int j=0;j<4;j++)
                {
                    int x=4*(i%3)-6+(j+2)%4,z=i/3-2;
                    Vector3 pos=WorldQuery.Snap(b.World(new Vector3(x,0,z)*WorldQuery.Grid));
                    if(w.Sites.Exists(s=>Farm.Near(s.Pos,pos,1.34f)))continue;
                    var bed=Farm.Add(w,SiteKind.Tilled,pos);
                    if(!planted)continue;
                    Fieldwork.Sow(bed,(Tool)(f.Crop[i]-1));
                    bed.Watered=f.Wet(i);
                    bed.Growth=f.Growth[i]*.001f;
                    if(f.Fed(i))bed.Growth=Mathf.Max(bed.Growth,GameRules.Current.Cultivation.FertilizedGrowth);
                    planted=false;
                }
                if(planted)throw new InvalidDataException("Legacy row overlaps other crops");
            }
        }
    }
}
