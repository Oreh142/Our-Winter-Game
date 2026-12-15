using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public enum HaulAction : byte { Hitch=1, Release, Transfer, ToStore, CartToStore, Recall, TakeBag, TipBag }
    public static class Hauling
    {
        public static bool Receiver(WorldState w,Vector3 at)
        {
            if(Farm.Near(at,IslandPlan.HomeMill,6.5f))return true;
            foreach(var station in w.Layout.Stations)
                if(Farm.Near(at,Freight.Warehouse(station),7f)||Farm.Near(at,station.Pos,6.5f))return true;
            foreach(var b in w.Works.Buildings)
                if(b.Kind is BuildingKind.Mill or BuildingKind.Barn && IslandPlan.Distance(b,at)<4.5f)return true;
            return false;
        }
        public static bool NearCart(WorldState w,Worker p)=>w.Works.HasCart&&(w.Works.Puller==p.Id||
            (Farm.Near(w.Works.CartAt,p.Pos,5.6f)&&Abs(p.Pos.y-w.Works.CartAt.y)<5f));
        public static bool CartInRange(WorldState w)=>w.Works.HasCart&&w.Works.HasTractor&&Farm.Near(w.Tractor.Pos,w.Works.CartAt,6.7f)&&
            Abs(w.Works.CartAt.y-w.Tractor.Pos.y)<3;
        public static ItemId FreightItem(int i)=>i==3?ItemId.Straw:PackInventory.Crop(i);
        public static IServerCall Request(WorldState w,HaulAction op)=>Requests.Haul(op,w.Works.CartRevision);
        public static HaulAction Context(WorldState w,Worker p)
        {
            var a=w.Works;
            if((a.BinCount>0||a.Bin[3]>0)&&(p.Tractor||CartInRange(w)&&NearCart(w,p)))
            {
                if(Receiver(w,w.Tractor.Pos))return HaulAction.ToStore;
                return HaulAction.Transfer;
            }
            if((a.CartCount>0||a.Cart[3]>0)&&NearCart(w,p)&&
                (Receiver(w,a.CartAt)||a.Puller==p.Id&&Receiver(w,p.Pos)))return HaulAction.CartToStore;
            return NearCart(w,p)&&(a.CartCount>0||a.Cart[3]>0)?HaulAction.CartToStore:
                p.Tractor?HaulAction.ToStore:HaulAction.CartToStore;
        }
        static bool Land(WorldState w,Vector3 at)=>CrewActions.FlatGround(w,at)&&
            !IslandPlan.Blocked(w,at,.9f,true)&&!FishBreeding.PenBlocked(w,at)&&!w.Layout.OnTrack(at,1.8f);
        public static void Park(WorldState w)
        {
            var a=w.Works;
            if(a.Puller==0)return;
            a.Puller=0;a.CartRevision++;
            var pos=a.CartAt;pos.y=0;
            if(Land(w,pos))a.CartAt=pos;
            else a.CartAt=IslandPlan.CartHome;
        }
        internal static void Tick(WorldState w,float dt)
        {
            var a=w.Works;
            if(a.Pour>0)a.Pour=Max(0,a.Pour-dt);
            if(a.Puller==0)return;
            var p=WorldQuery.Player(w,a.Puller);
            bool fly=p!=null&&p.Flying&&p.Ride==MountKind.Whale&&a.Installed(Kit.Trailer);
            if(p==null||p.Hp<=0||!fly&&p.Activity!=0&&!p.Tractor||p.Snag!=0||p.HookedBy!=0)
            {Park(w);return;}
            float length=fly?3:p.Tractor?4.52f:1.96f;
            var hook=p.Pos;hook.y=fly?Max(0,hook.y-3.4f):0;
            var delta=hook-a.CartAt;delta.y=0;
            float angle=delta.sqrMagnitude>.02f?Atan2(delta.x,delta.z)*Rad2Deg:p.Yaw;
            if(Abs(DeltaAngle(angle,p.Yaw))>90||fly||a.CartAt.y>0)angle=p.Yaw;
            float yaw=MoveTowardsAngle(a.CartYaw,angle,dt*210);
            var point=hook-Quaternion.Euler(0,yaw,0)*Vector3.forward*length;
            if(fly&&p.Pos.y>4||Land(w,point))
            {a.CartAt=point;a.CartYaw=yaw;}
            else if(delta.magnitude>length+2.7f)Park(w);
        }
        static RpcResult Hand(RpcContext ctx,bool take)
        {
            var p=ctx.Player;var a=ctx.World.Works;
            if(!NearCart(ctx.World,p))return RpcResult.Reject(Loc.Get("Cargo.ToCart"));
            for(int i=0;i<4;i++)
            {
                ItemId id=FreightItem(i);
                int n=take?Min(a.Cart[i],PackEconomy.PackCapacity(p.Pack)-p.Pack.Load):
                    Min(p.Pack[id],a.CartCapacity-(i==3?a.Cart[3]:a.CartCount));
                if(n<=0)continue;
                if(take&&!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(id,n)}))return RpcResult.Reject(Loc.Get("Pack.FreeSlot"));
                if(!ctx.IsPreview)
                {
                    if(take)p.Pack.TryAdd(id,n);else p.Pack.TryRemove(id,n);
                    a.Cart[i]+=take?-n:n;a.CartRevision++;
                }
                return RpcResult.Allow(Loc.Item(id)+"   ×"+n);
            }
            return RpcResult.Reject(Loc.Get("Cargo.Hand"));
        }
        [ServerRpc(Access=Access.Free)]
        internal static RpcResult Haul(RpcContext ctx,HaulAction action,int revision)
        {
            var w=ctx.World;var a=w.Works;var p=ctx.Player;
            if(!a.HasTractor)return RpcResult.Reject(Loc.Get("TractorShop.First"));
            if(!a.HasCart&&action!=HaulAction.ToStore)return RpcResult.Reject(Loc.Get("TractorShop.BuyCart"));
            if(a.CartRevision!=revision)return RpcResult.Reject(Loc.Get("Build.Changed"));
            if(p.Seat!=0||p.Passenger)return RpcResult.Reject(Loc.Get("Worker.LeaveBench"));
            bool flying=p.Flying&&p.Ride==MountKind.Whale&&a.Installed(Kit.Trailer);
            if(p.Flying&&!flying)return RpcResult.Reject(Loc.Get("Cargo.Harness"));
            if(action==HaulAction.Release)
            {
                if(a.Puller!=p.Id)return RpcResult.Reject(Loc.Get("Cargo.Other"));
                if(flying&&p.Pos.y>3.5f)return RpcResult.Reject(Loc.Get("Worker.GetOnGround"));
                if(!ctx.IsPreview)Park(w);
                return RpcResult.Allow(Loc.Get("Cargo.Detach"));
            }
            if(action is HaulAction.Recall or HaulAction.Hitch)
            {
                if(a.Puller!=0)return RpcResult.Reject(Loc.Get("Cargo.Other"));
                if(p.Tractor&&!Machinery.Servicing(w,p))return RpcResult.Reject(Loc.Get("Works.Bring"));
                if(p.Tractor&&action==HaulAction.Hitch&&a.Tool!=Implement.None)return RpcResult.Reject(Loc.Get("TractorShop.Bare"));
                if(action==HaulAction.Hitch&&!NearCart(w,p))return RpcResult.Reject(Loc.Get("Cargo.ToCart"));
                if(action==HaulAction.Recall)
                {
                    if(a.CartCount!=0||a.Cart[3]!=0)return RpcResult.Reject(Loc.Get("Cargo.EmptyFirst"));
                    Vector3 point=p.Pos-Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*(p.Tractor?4.5f:2.5f);
                    if(!Land(w,point)||p.Pos.y>.5f)return RpcResult.Reject(Loc.Get("Cargo.Free"));
                    if(!ctx.IsPreview){a.CartAt=point;a.CartYaw=p.Yaw;a.CartRevision++;}
                    return RpcResult.Allow(Loc.Get("Cargo.Recall"));
                }
                if(!ctx.IsPreview){a.Puller=p.Id;a.CartRevision++;a.CartYaw=p.Yaw;}
                return RpcResult.Allow(Loc.Get("Cargo.Pull"));
            }
            if(action is HaulAction.TakeBag or HaulAction.TipBag)return Hand(ctx,action==HaulAction.TakeBag);
            if(action is not (HaulAction.Transfer or HaulAction.ToStore or HaulAction.CartToStore))
                return RpcResult.Reject(Loc.Get("Action.Unknown"));
            bool fromCart=action==HaulAction.CartToStore,intoCart=action==HaulAction.Transfer;
            if(fromCart?!NearCart(w,p):!p.Tractor&&!Farm.Near(w.Tractor.Pos,p.Pos,6.7f))
                return RpcResult.Reject(Loc.Get("Action.MoveCloser"));
            if(intoCart&&!CartInRange(w))return RpcResult.Reject(Loc.Get("Cargo.Alongside"));
            if(!intoCart&&!Receiver(w,fromCart?a.CartAt:w.Tractor.Pos)&&!(fromCart&&a.Puller==p.Id&&Receiver(w,p.Pos)))
                return RpcResult.Reject(Loc.Get("Cargo.UnloadAt"));
            if(a.Pour>0)return RpcResult.Reject(Loc.Get("Cargo.Busy"));
            var source=fromCart?a.Cart:a.Bin;
            int room=intoCart?a.CartCapacity-a.CartCount:w.Trade.Free;
            if(FarmWorks.Load(source)+source[3]==0)return RpcResult.Reject(Loc.Get("Cargo.Empty"));
            int n=0;
            for(int i=0;i<4;i++)
            {
                int count=Min(source[i],intoCart&&i==3?a.CartCapacity-a.Cart[3]:room);
                if(count<=0)continue;
                n+=count;room-=count;
                if(ctx.IsPreview)continue;
                source[i]-=count;
                if(intoCart)a.Cart[i]+=count;else w.Trade.Stock[(int)FreightItem(i)]+=count;
            }
            if(n==0)return RpcResult.Reject(Loc.Get("Cargo.Full"));
            if(!ctx.IsPreview)
            {
                a.CartRevision++;
                if(!intoCart)w.Trade.Revision++;
                a.PourAt=intoCart?a.CartAt:(fromCart?a.CartAt:w.Tractor.Pos)+Quaternion.Euler(0,fromCart?a.CartYaw:w.Tractor.Yaw,0)*Vector3.right*2.4f;
                a.Pour=1.35f;a.FromCart=fromCart;
            }
            return RpcResult.Allow(Loc.Format(intoCart?"Cargo.Tipped":"Cargo.Stored",n));
        }
    }
}
