using UnityEngine;

namespace Vysota
{
    public static class Construction
    {
        static HarvestRules Rules=>GameRules.Current.Harvest;
        public static IServerCall Plan(WorldState w,BuildingKind kind,Vector3 point,int turn)=>
            Requests.Blueprint(kind,IslandPlan.Snap(kind,point),turn,w.Works.LayoutRevision);

        [ServerRpc]
        internal static RpcResult Blueprint(RpcContext ctx,BuildingKind kind,Vector3 point,int turn,int revision)
        {
            if(ctx.World.Works.LayoutRevision!=revision)return RpcResult.Reject(Loc.Get("Build.Changed"));
            if(!Farm.Finite(point.sqrMagnitude)||Mathf.Abs(point.y)>.1f)return RpcResult.Reject(Loc.Get("Build.Ground"));
            return Install(ctx.World,ctx.Player,kind,WorldQuery.Snap(point),turn,!ctx.IsPreview);
        }

        // Foliage in the footprint will be cleared. A wall or a tree outside it
        // still stops the ray, using the same host sight test as harvesting.
        static bool ClearsTree(Site site,Vector3 pos,Vector2 half,Vector3? bay)=>
            site.Kind==SiteKind.Tree&&(IslandPlan.Touch(pos,half,site.Pos,1.29f)||
            bay.HasValue&&IslandPlan.Touch(bay.Value,Vector2.one*Machinery.BayHalf,site.Pos,1.29f));

        static bool CanSee(WorldState w,Worker p,Vector3 pos,Vector2 half,Vector3? bay)
        {
            var sight=w.Visibility;
            var target=pos+Vector3.up*.38f;
            if(sight==null||sight(p,typeof(Worksite),0,0,target))return true;
            foreach(var s in w.Sites)
                if(ClearsTree(s,pos,half,bay)&&
                    sight(p,typeof(Site),s.Id,0,target))return true;
            return false;
        }

        internal static RpcResult Install(WorldState w,Worker p,BuildingKind kind,Vector3 pos,int turn,bool act)
        {
            var item=IslandPlan.Item(kind);
            if(item==ItemId.None)return RpcResult.Reject(Loc.Get("Build.Select"));
            if(p.Pack.Held.Id!=item)return RpcResult.Reject(PackInventory.Need(p.Pack,item));
            string reason=IslandPlan.Check(w,p,kind,pos,turn);
            if(reason!=null)return RpcResult.Reject(reason);
            if(IslandPlan.IsPen(kind)&&w.Nursery.Pens.Count>=FishBreeding.PenLimit)return RpcResult.Reject(Loc.Get("Pen.Max"));
            var half=IslandPlan.Half(kind,turn);
            Vector3? bay=kind==BuildingKind.Shed?Machinery.Door(pos,turn):null;
            if(!CanSee(w,p,pos,half,bay))return RpcResult.Reject(Loc.Get("Action.Obstructed"));
            if(!act)return RpcResult.Allow(IslandPlan.ClearsTrees(w,pos,half)||
                bay.HasValue&&IslandPlan.ClearsTrees(w,bay.Value,Vector2.one*Machinery.BayHalf)?
                Loc.Get("Place.Clear"):Loc.Format("Place.Set",Loc.Item(item).ToLowerInvariant()));
            if(!p.Pack.TryUseHeld(item,true))return RpcResult.Reject(Loc.Get("Build.Changed"));
            for(int i=w.Sites.Count-1;i>=0;i--)
            {
                var s=w.Sites[i];
                if(ClearsTree(s,pos,half,bay))w.Sites.RemoveAt(i);
            }
            Meadow.Clear(w,pos,half);
            if(bay.HasValue)Meadow.Clear(w,bay.Value,Vector2.one*Machinery.BayHalf);
            var farm=w.Works;
            farm.LayoutRevision++;
            if(kind is BuildingKind.Sprinkler or BuildingKind.Beacon)
                Farm.Add(w,kind==BuildingKind.Sprinkler?SiteKind.Sprinkler:SiteKind.Beacon,pos);
            else if(IslandPlan.IsPen(kind))
                w.Nursery.Pens.Add(new FishPen{Id=++w.NextId,Kind=kind==BuildingKind.SparkHome?MountKind.Spark:MountKind.Whale,Pos=pos});
            else if(IslandPlan.Table(kind) is >=1 and <=3)
                Farm.Add(w,SiteKind.Workbench,pos).Table=IslandPlan.Table(kind);
            else
            {
                var b=new Worksite{Id=++w.NextId,Kind=kind,Pos=pos,Turn=turn};
                if(kind==BuildingKind.Mill)b.Mill=new MillState();
                if(kind==BuildingKind.Barn){w.Trade.BarnSlots+=Rules.StoreStep;w.Trade.Revision++;}
                farm.Buildings.Add(b);
            }
            return RpcResult.Success(kind==BuildingKind.Sprinkler?Loc.Get("Field.EmptyTank"):
                Loc.Format("Place.Done",IslandPlan.Name(kind)));
        }

        public static IServerCall Take(PlanTarget target)=>Requests.Rebuild(target.Id,target.Pos,target.Turn,target.Revision,true);

        // Keep the pre-0.9 call id. Only a nearby pack-up is supported.
        [ServerRpc]
        internal static RpcResult Rebuild(RpcContext ctx,int id,Vector3 point,int turn,int revision,bool demolish)
        {
            var b=PlanTarget.Find(ctx.World,id);
            if(!demolish||!b.Valid||b.Revision!=revision)return RpcResult.Reject(Loc.Get("Build.Changed"));
            return Pack(ctx.World,ctx.Player,b,!ctx.IsPreview);
        }

        internal static RpcResult Pack(WorldState w,Worker p,PlanTarget b,bool act)
        {
            var item=IslandPlan.Item(b.Kind);
            if(item==ItemId.None)return RpcResult.Reject(Loc.Get("Field.CannotDismantle"));
            if(!CrewActions.Grounded(w,p)||!Farm.Near(p.Pos,b.Pos,Rules.BuildRange)||IslandPlots.IslandAt(p.Pos)!=0)
                return RpcResult.Reject(Loc.Get("Action.MoveCloser"));
            var type=b.Building!=null?typeof(Worksite):b.Pen!=null?typeof(FishPen):typeof(Site);
            if(w.Visibility?.Invoke(p,type,b.Id,0,b.Pos+Vector3.up*.58f)==false)
                return RpcResult.Reject(Loc.Get("Action.Obstructed"));
            if(b.Building?.Mill!=null&&b.Building.Mill.Job!=MillJob.None||b.Building?.Batch>0)
                return RpcResult.Reject(Loc.Get("Build.Busy"));
            int slots=b.Kind==BuildingKind.Barn?Rules.StoreStep:0;
            if(w.Trade.Free<slots)return RpcResult.Reject(Loc.Format("Build.EmptyBarn",slots-w.Trade.Free));
            if(b.Pen!=null&&FishBreeding.PetCapacity(w,b.Pen.Kind)-FishBreeding.PenPlaces<FishBreeding.CountPets(w,b.Pen.Kind))
                return RpcResult.Reject(Loc.Get("Pen.Occupied"));
            if(!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(item)}))return RpcResult.Reject(Loc.Get("Pack.NeedSlot"));
            if(!act)return RpcResult.Allow(b.Site?.Tank>0?Loc.Get("Place.Drain"):
                Loc.Format("Place.Take",Loc.Item(item)));
            p.Pack.TryAdd(item);
            if(slots>0){w.Trade.BarnSlots-=slots;w.Trade.Revision++;}
            b.Dismantle(w);
            return RpcResult.Success(Loc.Format("Place.Packed",Loc.Item(item)));
        }
    }
}
