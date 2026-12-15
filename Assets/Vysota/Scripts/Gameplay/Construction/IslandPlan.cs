using System;
using UnityEngine;

namespace Vysota
{
    // All carried structures share the same centred footprint for preview and placement.
    public static class IslandPlan
    {
        public static readonly Vector3 HomeMill=new(-17.7f,0,11.25f);
        public static readonly Vector3 CartHome=new(7.5f,0,-9);
        public static HarvestRules Rules=>GameRules.Current.Harvest;
        public static Vector2 Half(BuildingKind kind,int turn=0)
        {
            Vector2 size=kind switch
            {
                BuildingKind.Field=>new(6,2),
                BuildingKind.Mill=>new(2,2),
                BuildingKind.Incubator=>new(1.5f,1),
                BuildingKind.Cage=>new(1.5f,1),
                BuildingKind.Barn or BuildingKind.Shed=>new(2,1.5f),
                BuildingKind.Fence=>new(1,.2f),
                BuildingKind.WoodTable or BuildingKind.SmithTable or BuildingKind.AssemblyTable=>new(.7f,.7f),
                BuildingKind.SparkHome or BuildingKind.WhaleHome=>new(2.5f,2.5f),
                _=>new(.5f,.5f)
            };
            return ((turn&1)==0?size:new Vector2(size.y,size.x))*WorldQuery.Grid;
        }
        public static string Name(BuildingKind kind)=>kind switch
        {
            BuildingKind.Mill=>Loc.Get("Build.Mill"),
            BuildingKind.Incubator=>Loc.Get("Build.Incubator"),
            BuildingKind.Cage=>Loc.Get("Build.Cage"),
            BuildingKind.Barn=>Loc.Get("Build.Barn"),
            BuildingKind.Fence=>Loc.Get("Build.Fence"),
            BuildingKind.Shed=>Loc.Get("Build.Shed"),
            BuildingKind.Sprinkler=>Loc.Item(ItemId.Sprinkler),
            BuildingKind.Beacon=>Loc.Item(ItemId.Beacon),
            BuildingKind.WoodTable or BuildingKind.SmithTable or BuildingKind.AssemblyTable=>Production.TableName(Table(kind)),
            BuildingKind.SparkHome=>Loc.Get("Build.SparkHome"),
            BuildingKind.WhaleHome=>Loc.Get("Build.WhaleHome"),
            _=>Loc.Get("Build.Select")
        };
        public static string Description(BuildingKind kind)=>kind switch
        {
            BuildingKind.Mill=>Loc.Get("Build.MillTip"),
            BuildingKind.Incubator=>Loc.Get("Build.IncubatorTip"),
            BuildingKind.Cage=>Loc.Get("Build.CageTip"),
            BuildingKind.Barn=>Loc.Get("Build.BarnTip"),
            BuildingKind.Fence=>Loc.Get("Build.FenceTip"),
            BuildingKind.Shed=>Loc.Get("Build.ShedTip"),
            BuildingKind.Sprinkler=>Loc.Get("Build.SprinklerTip"),
            BuildingKind.Beacon=>Loc.Get("Build.BeaconTip"),
            BuildingKind.SparkHome or BuildingKind.WhaleHome=>Loc.Get("Build.YardTip"),
            _=>Loc.Get("Build.TableTip")
        };

        public static int Table(BuildingKind kind)=>(int)kind-(int)BuildingKind.WoodTable+1;
        public static bool IsPen(BuildingKind kind)=>kind is BuildingKind.SparkHome or BuildingKind.WhaleHome;
        public static ItemId Item(BuildingKind kind)=>kind switch
        {
            BuildingKind.Mill=>ItemId.MillKit,
            BuildingKind.Incubator=>ItemId.IncubatorKit,
            BuildingKind.Cage=>ItemId.CageKit,
            BuildingKind.Barn=>ItemId.BarnKit,
            BuildingKind.Shed=>ItemId.ShedKit,
            BuildingKind.Fence=>ItemId.FenceKit,
            BuildingKind.Sprinkler=>ItemId.Sprinkler,
            BuildingKind.Beacon=>ItemId.Beacon,
            BuildingKind.WoodTable=>ItemId.WoodBench,
            BuildingKind.SmithTable=>ItemId.MetalBench,
            BuildingKind.AssemblyTable=>ItemId.WorkBench,
            BuildingKind.SparkHome=>ItemId.SparkPen,
            BuildingKind.WhaleHome=>ItemId.WhalePen,
            _=>ItemId.None
        };
        public static BuildingKind Kind(ItemId item)=>item switch
        {
            ItemId.MillKit=>BuildingKind.Mill,
            ItemId.IncubatorKit=>BuildingKind.Incubator,
            ItemId.CageKit=>BuildingKind.Cage,
            ItemId.BarnKit=>BuildingKind.Barn,
            ItemId.ShedKit=>BuildingKind.Shed,
            ItemId.FenceKit=>BuildingKind.Fence,
            ItemId.Sprinkler=>BuildingKind.Sprinkler,
            ItemId.Beacon=>BuildingKind.Beacon,
            ItemId.WoodBench=>BuildingKind.WoodTable,
            ItemId.MetalBench=>BuildingKind.SmithTable,
            ItemId.WorkBench=>BuildingKind.AssemblyTable,
            ItemId.SparkPen=>BuildingKind.SparkHome,
            ItemId.WhalePen=>BuildingKind.WhaleHome,
            _=>0
        };

        public static bool Touch(Vector3 a,Vector2 size,Vector3 b,float extra)=>
            Mathf.Abs(a.x-b.x)<size.x+extra-.001f&&Mathf.Abs(a.z-b.z)<size.y+extra-.001f;
        public static bool Blocked(WorldState w,Vector3 p,float clearance,bool solidsOnly=false)
        {
            foreach(var b in w.Works.Buildings)
            {
                if(Touch(b.Pos,Half(b.Kind,b.Turn),p,clearance))return true;
                if(!solidsOnly&&b.Kind==BuildingKind.Shed&&Touch(Machinery.Door(b),Vector2.one*Machinery.BayHalf,p,clearance))
                    return true;
            }
            return false;
        }
        public static Worksite At(WorldState w,Vector3 point,float extra=.15f)
        {
            foreach(var b in w.Works.Buildings)if(Touch(b.Pos,Half(b.Kind,b.Turn),point,extra))return b;
            return null;
        }
        public static float Distance(Worksite b,Vector3 p)
        {
            var half=Half(b.Kind,b.Turn);
            return new Vector2(Mathf.Max(0,Mathf.Abs(p.x-b.Pos.x)-half.x),Mathf.Max(0,Mathf.Abs(p.z-b.Pos.z)-half.y)).magnitude;
        }
        public static bool OnRim(Vector3 point)
        {
            float inset=IslandPlots.Radius-new Vector2(point.x,point.z).magnitude;
            return inset>=3.1f&&inset<=8.5f;
        }
        public static Vector3 RimPoint(Vector3 point)
        {
            point.y=0;
            if(point.sqrMagnitude<1)point=Vector3.back;
            return WorldQuery.Snap(point.normalized*(IslandPlots.Radius-5));
        }
        public static Vector3 Snap(BuildingKind kind,Vector3 point)
        {
            var at=WorldQuery.Snap(point);
            if(kind==BuildingKind.Cage&&at.magnitude>IslandPlots.Radius-12&&!OnRim(at))return RimPoint(at);
            return at;
        }
        public static bool ClearsTrees(WorldState w,Vector3 point,Vector2 half)
        {
            foreach(var s in w.Sites)
                if(s.Kind==SiteKind.Tree&&Touch(point,half,s.Pos,1.29f))return true;
            return false;
        }
        public static string Check(WorldState w,Worker p,BuildingKind kind,Vector3 point,int turn,int omit=0)
        {
            if(Item(kind)==ItemId.None||(uint)turn>=4||!Farm.Finite(point.sqrMagnitude)||Mathf.Abs(point.y)>.1f)
                return Loc.Get("Build.Select");
            if(!CrewActions.Grounded(w,p)||!Farm.Near(point,p.Pos,Rules.BuildRange)||IslandPlots.IslandAt(p.Pos)!=0)
                return Loc.Get("Build.Ground");
            if(omit==0&&w.Works.Buildings.Count>=Rules.BuildLimit&&kind<=BuildingKind.Shed)
                return Loc.Get("Build.Limit");
            if(kind==BuildingKind.Cage&&!OnRim(point))return Loc.Get("Build.NeedEdge");
            var reason=CheckArea(w,p,point,Half(kind,turn),omit);
            if(reason!=null||kind!=BuildingKind.Shed)return reason;
            // Standing on the apron is fine while building. On vehicle delivery
            // the square must also be clear of people.
            var bay=Machinery.Door(point,turn);
            if(CheckArea(w,null,bay,Vector2.one*Machinery.BayHalf,omit)!=null)
                return Loc.Get("Build.Exit");
            return null;
        }
        static string CheckArea(WorldState w,Worker p,Vector3 point,Vector2 half,int omit)
        {
            float x=Mathf.Abs(point.x)+half.x,z=Mathf.Abs(point.z)+half.y;
            if(x*x+z*z>Mathf.Pow(IslandPlots.Radius-.55f,2))return Loc.Get("Build.Edge");
            bool Near(Vector3 q,float r)=>Touch(point,half,q,r);
            if(Near(HomeMill,2.7f)||Near(new Vector3(8.5f,0,3.55f),4f)||Near(TractorActions.TractorHome,2.45f)||Near(CartHome,1.75f))
                return Loc.Get("Build.Occupied");
            if(BusPier.Reserved(point,half))
                return Loc.Get("Build.Bus");
            foreach(var s in w.Layout.Stations)
            {
                var local=s.Local(point);
                var right=s.Rotation*Vector3.right;
                float span=Mathf.Abs(right.z)*half.x+Mathf.Abs(right.x)*half.y;
                if(Mathf.Abs(local.z-RailTrajectory.TrackOffset)<span+2.5f)
                    return Loc.Get("Build.Track");
            }
            for(float a=-half.x+.25f;a<half.x+.15f;a+=.75f)
                for(float b=-half.y+.25f;b<half.y+.15f;b+=.75f)
                    if(w.Layout.Reserved(point+new Vector3(a,0,b),.4f))return Loc.Get("Build.Access");
            foreach(var site in w.Sites)
                if(site.Id!=omit&&site.Kind!=SiteKind.Tree&&Near(site.Pos,site.Kind==SiteKind.Workbench?1.32f:.72f))
                    return Loc.Get("Build.Bed");
            foreach(var pen in w.Nursery.Pens)if(pen.Id!=omit&&Near(pen.Pos,FishBreeding.PenHalf+.25f))return Loc.Get("Build.Occupied");
            foreach(var b in w.Works.Buildings)
            {
                if(b.Id==omit)continue;
                if(Touch(point,half+Half(b.Kind,b.Turn),b.Pos,0))return Loc.Get("Build.Occupied");
                if(b.Kind==BuildingKind.Shed&&Near(Machinery.Door(b),Machinery.BayHalf))
                    return Loc.Get("Build.LeaveExit");
            }
            if(w.Works.HasTractor&&Near(w.Tractor.Pos,1.9f)||w.Works.HasCart&&Near(w.Works.CartAt,1.33f))return Loc.Get("Build.MoveVehicle");
            foreach(var car in w.Cars)if(Near(car.Pos,2.4f))return Loc.Get("Build.MoveCar");
            if(p==null)return null;
            foreach(var worker in w.Workers)if(worker.Pos.y<4&&Near(worker.Pos,worker.Flying?2.4f:.52f))
                return Loc.Get(worker==p?"Build.StandBack":"Build.Worker");
            return null;
        }
    }
}
