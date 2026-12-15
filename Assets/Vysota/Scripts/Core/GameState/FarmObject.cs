using System;
using System.IO;

namespace Vysota
{
    // The layout is fixed for the session. State follows the same order, commands use permanent IDs.
    [ReplicatedEntity]
    public sealed partial class FarmObject
    {
        [EntityId] public int Id;
        [Replicated] private FarmMechanic _State;

        internal static void Spawn(WorldState world)
        {
            foreach(var place in world.Layout.Objects)
            {
                foreach(var site in world.Sites)
                {
                    float margin=site.Kind is SiteKind.Tree or SiteKind.Stump or SiteKind.Scrap?0:.7f;
                    if(place.Settings.Landmark?Farm.Near(place.Frame.Pos,site.Pos,place.Radius+margin):place.Covers(site.Pos,margin))
                        throw new InvalidOperationException($"Object at {place.Frame.Pos} overlaps {site.Kind} #{site.Id}");
                }
                world.Objects.Add(new FarmObject {Id=++world.NextId,State=place.Settings.Instantiate()});
            }
            for(int i=0;i<world.Objects.Count;i++)
                world.Objects[i].State.Create(world,world.Layout.Objects[i].Frame);
        }

        internal static void Tick(WorldState world,float dt)
        {
            for(int i=0;i<world.Objects.Count;i++)
                world.Objects[i].State.Tick(world,world.Layout.Objects[i].Frame,dt);
        }

        public static FarmObject Find(WorldState w,int id)
        {
            foreach(var instance in w.Objects)if(instance.Id==id)return instance;
            return null;
        }
        public MechanicPlacement Place(WorldState w) => w.Layout.Objects[w.Objects.IndexOf(this)];
        public static MechanicPlacement Placement(WorldState w,int id) => Find(w,id).Place(w);

        public static FarmObject Nearest<T>(WorldState world,UnityEngine.Vector3 at) where T:FarmMechanic
        {
            FarmObject result=null;
            float best=float.PositiveInfinity;
            foreach(int i in world.Layout.Slots<T>())
            {
                float distance=Farm.DistanceSq(at,world.Layout.Objects[i].Frame.Pos);
                if(distance>=best)continue;
                best=distance;
                result=world.Objects[i];
            }
            return result;
        }

        [ServerRpc]
        internal RpcResult Interact(RpcContext ctx,int zone,int action,int slot)
        {
            var place=Place(ctx.World);
            var binding=place.Binding(zone,action);
            if(binding==null||slot!=binding.Slot||!State.Available(action))return RpcResult.Reject(Loc.Get("Action.TargetChanged"));
            var point=State.Target(ctx.World,Id,place,binding);
            float reach=place.Reach(binding);
            if(!State.CanReach(ctx.World,ctx.Player,point,reach))
                return RpcResult.Reject(Loc.Get("Action.MoveCloser"));
            if(!ctx.Visible(Id,zone,point))return RpcResult.Reject(Loc.Get("Action.Obstructed"));
            return State.Interact(ctx,Id,place,binding);
        }

        [ServerRpc(Access=Access.Interacting|Access.Bench|Access.Rail|Access.Well)]
        internal RpcResult ContinueInteraction(RpcContext ctx,uint revision,int command,int value)
        {
            var player=ctx.Player;
            if(player.OwnerId!=Id||player.ActivityRevision!=revision)return RpcResult.Reject(Loc.Get("Action.Finished"));
            if(command!=0)return State.Continue(ctx,command,value);
            return State.Cancel(ctx);
        }

        public static IServerCall Input(Worker p,int command=0,int value=0) =>
            Requests.ContinueInteraction(p.OwnerId,p.ActivityRevision,command,value);

        public static void Release(WorldState world,Worker worker)
        {
            if(worker.Activity==0||worker.Flying||worker.Tractor)return;
            if(!worker.OnBus)Find(world,worker.OwnerId)?.State.Released(world,worker);
            worker.Exit();
        }

        public static void Validate(WorldState world)
        {
            if(world.Objects==null||world.Objects.Count!=world.Layout.Objects.Count)
                throw new InvalidDataException("Invalid homestead object count");
            var ids=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<world.Objects.Count;i++)
            {
                var obj=world.Objects[i];
                if(obj?.State==null||obj.Id<=0||!ids.Add(obj.Id)||obj.Id>world.NextId||WorldQuery.FindSite(world,obj.Id)!=null||
                    obj.State.Kind!=world.Layout.Objects[i].Kind)
                    throw new InvalidDataException("Object does not match the homestead layout");
            }
        }
    }
}
