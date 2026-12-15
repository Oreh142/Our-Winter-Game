using UnityEngine;

namespace Vysota
{
    // Read an existing workshop, machine or fish yard directly from its owner.
    // A public workbench has no portable item and cannot be taken.
    public readonly struct PlanTarget
    {
        public readonly Worksite Building;
        public readonly Site Site;
        public readonly FishPen Pen;
        public readonly BuildingKind Kind;
        public readonly int Revision;
        public int Id=>Building?.Id??Site?.Id??Pen?.Id??0;
        public bool Valid=>Kind!=0;
        public Vector3 Pos=>Building?.Pos??Site?.Pos??Pen?.Pos??default;
        public int Turn=>Building?.Turn??0;
        PlanTarget(WorldState w,BuildingKind kind,Worksite b=null,Site site=null,FishPen pen=null)
        {
            Building=b;Site=site;Pen=pen;Kind=kind;
            Revision=b?.Revision??w.Works.LayoutRevision;
        }
        static BuildingKind Device(WorldState w,Site s)=>s.Kind switch
        {
            SiteKind.Sprinkler=>BuildingKind.Sprinkler,SiteKind.Beacon=>BuildingKind.Beacon,
            SiteKind.Workbench when !Production.PublicTable(w,s)&&s.Table is >=1 and <=3=>
                (BuildingKind)((int)BuildingKind.WoodTable+s.Table-1),
            _=>0
        };
        static PlanTarget Yard(WorldState w,FishPen pen)=>new(w,
            pen.Kind==MountKind.Whale?BuildingKind.WhaleHome:BuildingKind.SparkHome,pen:pen);
        public static PlanTarget Find(WorldState w,int id)
        {
            if(id<=0)return default;
            var b=w.Works.Find(id);
            if(b!=null)return new PlanTarget(w,b.Kind,b);
            foreach(var s in w.Sites)
                if(s.Id==id)return new PlanTarget(w,Device(w,s),site:s);
            foreach(var pen in w.Nursery.Pens)
                if(pen.Id==id)return Yard(w,pen);
            return default;
        }
        public static PlanTarget At(WorldState w,Vector3 point)
        {
            var b=IslandPlan.At(w,point,0);
            if(b!=null)return new PlanTarget(w,b.Kind,b);
            foreach(var pen in w.Nursery.Pens)
                if(IslandPlan.Touch(pen.Pos,Vector2.one*FishBreeding.PenHalf,point,0))return Yard(w,pen);
            foreach(var s in w.Sites)
            {
                var type=Device(w,s);
                if(type!=0&&IslandPlan.Touch(s.Pos,IslandPlan.Half(type),point,.06f))
                    return new PlanTarget(w,type,site:s);
            }
            // Give thin objects (the fence and the sprinkler) a little extra click area.
            b=IslandPlan.At(w,point,.36f);
            return b!=null?new PlanTarget(w,b.Kind,b):default;
        }

        internal void Dismantle(WorldState w)
        {
            if(Building!=null)w.Works.Buildings.Remove(Building);
            else if(Site!=null)w.Sites.Remove(Site);
            else w.Nursery.Pens.Remove(Pen);
            w.Works.LayoutRevision++;
        }
    }
}
