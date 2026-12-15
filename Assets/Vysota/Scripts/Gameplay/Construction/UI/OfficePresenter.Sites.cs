using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    public sealed partial class OfficePresenter
    {
        // A number disambiguates multiple buildings of one kind. Keep the stable
        // site id in that case, even when another player packs up a neighbour.
        bool Several(Worksite b)
        {
            foreach(var site in World.Works.Buildings)
                if(site.Kind==b.Kind&&site.Id!=b.Id)return true;
            return false;
        }
        string Title(Worksite b)=>b==null?Loc.Get("Works.VillageMill"):
            IslandPlan.Name(b.Kind)+(Several(b)?" №"+b.Id:"");
        static string StageLabel(Brood lot)=>lot?.Stage==LifeStage.Waiting&&lot.Lesson?
            Loc.Get("FishFarm.Gift"):NurseryCycle.Stage(lot?.Stage??0);
        static string MillStatus(MillState m)=>m.Blocked?Loc.Get("Works.MillFull"):
            m.Job==MillJob.None?Milling.Name(MillJob.None):Milling.Name(m.Job)+"   "+Date(m.Seconds);
        public static string Status(WorldState w,Worksite b)
        {
            if(b==null||b.Mill!=null)return MillStatus(b?.Mill??w.Works.HomeMill);
            if(b.Kind is BuildingKind.Incubator or BuildingKind.Cage)
            {
                var lot=w.Fishery.Find(b.Batch);
                string stage=StageLabel(lot);
                if(lot!=null&&lot.Stage is LifeStage.Eggs or LifeStage.Rearing)
                    stage+="    "+Date((1-lot.Progress)*NurseryCycle.Duration(w,lot));
                return stage;
            }
            return "";
        }
        public static OfficeTab For(Worksite b)=>b?.Kind switch
        {
            BuildingKind.Incubator or BuildingKind.Cage=>OfficeTab.Fish,
            BuildingKind.Mill=>OfficeTab.Mill,BuildingKind.Shed=>OfficeTab.Machines,BuildingKind.Barn=>OfficeTab.Warehouse,
            _=>OfficeTab.Sites
        };
        public void Inspect(Worksite b)
        {
            int index=World.Works.Buildings.IndexOf(b)+1;
            indexes[(int)OfficeTab.Sites]=index;
            var page=For(b);
            Open(page,b.Id,page==OfficeTab.Sites?index:0);
        }
        void Sites(WorldState w,Worker p)
        {
            var all=w.Works.Buildings;
            List(Loc.Get("FarmUI.Island"),Loc.Get("FarmUI.Condition"),1+all.Count);
            int first=selected/7*7;
            for(int i=first;i<Min(first+7,total);i++)
            {
                var site=i==0?null:all[i-1];
                string badge=Status(w,site);
                if(badge.Length==0)badge=Distance(p,site.Pos);
                Row(i,Title(site),badge,Icon(site?.Kind??BuildingKind.Mill),site!=null&&w.Fishery.Find(site.Batch)?.Stage is LifeStage.Fry or LifeStage.Waiting or LifeStage.Mature);
            }
            var b=selected==0?null:all[selected-1];
            var kind=b?.Kind??BuildingKind.Mill;
            Vector3 pos=b?.Pos??IslandPlan.HomeMill;
            string status=Status(w,b);
            Card(Loc.Get("FarmUI.Sites")+"    "+Distance(p,pos),Title(b),Icon(kind),
                IslandPlan.Description(kind)+(status.Length>0?"\n\n"+status:""),
                Loc.Get("FarmUI.Where"));
            var page=b==null?OfficeTab.Mill:For(b);
            if(page!=OfficeTab.Sites)Button(0,Loc.Get("FarmUI.Open"),()=>Switch(page,b?.Id??0),true);
            Route(1,pos,Title(b));
            Button(2,Loc.Get("Simple.Catalog"),()=>ui.WorkshopScreen.Catalog(),false,p.Activity==0);
            Farmyard(3);
            Bottom(Loc.Get("Build.How"));
        }
        void Farmyard(int slot)=>Button(slot,Loc.Get("Hud.Pens"),()=>
        {
            ui.game.Resume();
            ui.HatcheryScreen.ToggleHatchery();
        },false,Player.Activity==0);
        void Missing()
        {
            lastNote=Loc.Get("Build.Changed");Switch(OfficeTab.Sites);lastAt=Time.unscaledTime+3;
        }
        void Mill(WorldState w,Worker p)
        {
            var m=Milling.At(w,at);
            if(m==null){Missing();return;}
            List(Title(w.Works.Find(at)),Loc.Get("Works.CanMake"),9);
            int Supply(ItemStack a)=>a.Empty?int.MaxValue:(p.Pack[a.Id]+Milling.Free(w,a.Id))/a.Count;
            int Possible(MillingRecipe r)=>Min(Supply(r.First),Supply(r.Second));
            for(int i=selected/7*7;i<Min(total,selected/7*7+7);i++)
            {
                var recipe=(MillJob)(i+1);var make=Milling.Recipe(recipe);
                Row(i,Milling.Name(recipe),Possible(make).ToString(),ItemIcon(make.Output.Id),m.Job==recipe);
            }
            var job=(MillJob)(selected+1);var r=Milling.Recipe(job);
            bool idle=m.Job==MillJob.None,near=Milling.Near(w,p,at);
            if(idle)Amount(Possible(r));
            string details=r.Mix+"\n"+Loc.Format("Works.Takes",Date(r.Duration),Loc.Item(r.Output.Id),r.Output.Count);
            if(idle)details+="\n\n"+Loc.Format("Works.Total",r.Output.Count*quantity,Date(r.Duration*quantity));
            else details+="\n\n"+Loc.Format("Works.Processing",Milling.Name(m.Job),m.Remaining);
            Card(Loc.Get("Works.Make"),Milling.Name(job),ItemIcon(r.Output.Id),details,
                m.Blocked?Loc.Get("Works.ClearStorage"):
                Loc.Get("Works.MillHelp"));
            Gauge(MillStatus(m),idle?0:1-m.Seconds/Milling.Recipe(m.Job).Duration);
            if(near&&idle)Command(0,Loc.Get("Works.StartJob"),Milling.Request(w,at,job,quantity),true);
            else Route(0,w.Works.Find(at)?.Pos??IslandPlan.HomeMill,Title(w.Works.Find(at)));
            Button(1,Loc.Get("FarmUI.Warehouse"),()=>Switch(OfficeTab.Warehouse));
            Button(2,Loc.Get("FarmUI.Sites"),()=>Switch(OfficeTab.Sites,0,indexes[4]));
            Bottom(Loc.Get("Works.FeedPath"));
        }
    }
}
