using UnityEngine;

namespace Vysota
{
    public enum MachineAction : byte { Select=1, Lower, Guide, Grain, Fill, Upgrade, CoupleDrill, Buy }
    public static class Machinery
    {
        static HarvestRules Rules=>GameRules.Current.Harvest;
        public static string Name(Implement tool)=>tool switch
        {
            Implement.Drill=>Loc.Get("Works.Drill"),
            Implement.Header=>Loc.Get("Works.Header"),
            Implement.Spreader=>Loc.Get("Works.Spreader"),
            Implement.Tank=>Loc.Get("Works.Tank"),
            Implement.Plough=>Loc.Get("Works.Plough"),
            _=>Loc.Get("Works.Bare")
        };
        public static string UpgradeName(Kit kit)=>kit switch
        {
            Kit.Wide=>Loc.Get("Works.Wide"),
            Kit.Tank=>Loc.Get("Works.Tank"),
            Kit.Bin=>Loc.Get("Works.Bin"),
            Kit.Motor=>Loc.Get("Works.Motor"),
            Kit.Trailer=>Loc.Get("Works.Trailer"),
            Kit.Deep=>Loc.Get("Works.Deep"),
            Kit.AutoFeed=>Loc.Get("Works.AutoFeed"),
            _=>""
        };
        public static int Price(Kit kit)=>kit switch
        {
            Kit.Wide=>Rules.WidePrice,Kit.Tank=>Rules.TankerPrice,Kit.Bin=>Rules.LargeBinPrice,
            Kit.Motor=>Rules.TractorPrice,Kit.Trailer=>Rules.TrailerPrice,
            Kit.AutoFeed=>Rules.AutoFeedPrice,Kit.Deep=>Rules.DeepPrice,_=>0
        };
        // Every mounted product uses its Implement number. The wagon is purchased
        // separately and can only be attached through Hauling.
        public const int Tractor=0,Cart=5,LastProduct=(int)Implement.Plough;
        public static string Product(int number)=>number switch
        {
            Tractor=>Loc.Get("Hud.Tractor"),Cart=>Loc.Get("TractorShop.Cart"),_=>Name((Implement)number)
        };
        public static int Cost(int number)=>number switch
        {
            Tractor=>Rules.TractorCost,Cart=>Rules.WagonCost,(int)Implement.Plough=>Rules.PloughCost,
            (int)Implement.Drill=>Rules.DrillCost,(int)Implement.Header=>Rules.HeaderCost,
            (int)Implement.Spreader=>Rules.SpreaderCost,(int)Implement.Tank=>Price(Kit.Tank),_=>0
        };
        public static bool Bought(FarmWorks a,int number)=>number switch
        {
            Tractor=>a.HasTractor,Cart=>a.HasCart,_=>a.Owns((Implement)number)
        };
        // A garage reserves enough room in front for a bare tractor. The same
        // position drives placement, plant clearance, servicing and delivery.
        public const float BayOffset=4.3f,BayHalf=1.82f;
        public static Vector3 Door(Vector3 at,int turn)=>at+Quaternion.Euler(0,turn*90,0)*Vector3.back*BayOffset;
        public static Vector3 Door(Worksite b)=>Door(b.Pos,b.Turn);
        public static bool NearShed(WorldState w,Vector3 at)=>Garage(w,at,out _);
        public static Vector3 NearestGarage(WorldState w,Vector3 at)
        {
            var pad=TractorActions.TractorHome;
            float best=Farm.DistanceSq(at,pad);
            foreach(var b in w.Works.Buildings)
            {
                if(b.Kind!=BuildingKind.Shed)continue;
                var door=Door(b);
                float d=Farm.DistanceSq(at,door);
                if(d>=best)continue;
                pad=door;best=d;
            }
            return pad;
        }
        static bool Garage(WorldState w,Vector3 at,out Vector3 pad)
        {
            pad=NearestGarage(w,at);
            return Mathf.Abs(at.y)<=.55f&&Farm.Near(at,pad,Rules.GarageReach);
        }
        public static bool Servicing(WorldState w,Worker p)=>
            InReach(w,p)&&Garage(w,p.Pos,out var pad)&&Farm.Near(w.Tractor.Pos,pad,Rules.GarageReach)
            &&Mathf.Abs(w.Tractor.Pos.y)<.3f;

        static RpcResult Purchase(WorldState w,Worker p,int number,bool act)
        {
            var a=w.Works;
            if((uint)number>LastProduct)return RpcResult.Reject(Loc.Get("Action.Unknown"));
            if(!Garage(w,p.Pos,out var pad))return RpcResult.Reject(Loc.Get("Works.NeedShed"));
            if(Bought(a,number))return RpcResult.Reject(Loc.Get("TractorShop.Owned"));
            if(number!=Tractor&&!a.HasTractor)return RpcResult.Reject(Loc.Get("TractorShop.First"));
            int price=Cost(number);
            if(w.Money<price)return RpcResult.Reject(Loc.Format("Trade.Cost",price-w.Money));
            bool home=pad==TractorActions.TractorHome;
            float yaw=180;
            if(!home)
                foreach(var b in a.Buildings)if(b.Kind==BuildingKind.Shed&&Door(b)==pad){yaw+=90*b.Turn;break;}
            if(number==Cart)
                pad=home?IslandPlan.CartHome:pad+Quaternion.Euler(0,yaw,0)*Vector3.right*3.3f;
            if(number is Tractor or Cart)
            {
                if(!CrewActions.FlatGround(w,pad)||IslandPlan.Blocked(w,pad,1.6f,true)||FishBreeding.PenBlocked(w,pad)||
                    w.Layout.OnTrack(pad,2)||a.HasTractor&&Farm.Near(w.Tractor.Pos,pad,2.9f))
                    return RpcResult.Reject(Loc.Get("TractorShop.Clear"));
                foreach(var worker in w.Workers)
                    if(worker.Pos.y<2.5f&&IslandPlan.Touch(pad,Vector2.one*BayHalf,worker.Pos,0))
                        return RpcResult.Reject(Loc.Get(worker==p?"TractorShop.StepAway":"TractorShop.AskClear"));
                foreach(var s in w.Sites)
                    if(s.Kind is not (SiteKind.Plot or SiteKind.Tilled)&&Farm.Near(s.Pos,pad,1.7f))return RpcResult.Reject(Loc.Get("TractorShop.Clear"));
                foreach(var car in w.Cars)
                    if(Farm.Near(car.Pos,pad,2.6f))return RpcResult.Reject(Loc.Get("TractorShop.Clear"));
            }
            if(!act)return RpcResult.Allow(Loc.Format("TractorShop.Buy",price));
            w.Money-=price;a.DriverRevision++;
            if(number==Tractor)
            {
                a.Equipment|=FarmWorks.TractorKey;
                w.Tractor.Pos=pad;w.Tractor.Yaw=yaw;
            }
            else if(number==Cart)
            {
                a.Equipment|=FarmWorks.CartKey;
                a.CartAt=pad;a.CartYaw=yaw;a.CartRevision++;
            }
            else if(number==(int)Implement.Tank)a.Kits|=1<<(int)Kit.Tank;
            else a.Equipment|=number==(int)Implement.Plough?FarmWorks.PloughKey:1<<number;
            return RpcResult.Success(number==Tractor?Loc.Get("TractorShop.Parked"):
                number==Cart?Loc.Get("TractorShop.Delivered"):Loc.Get("TractorShop.Ready"));
        }
        public static readonly Vector3 Rack=new(0,.26f,-1.68f);
        public static Worksite Bay(WorldState w,Worker p,out bool ready,bool pullingAway=false)
        {
            ready=false;
            if(p==null||!p.Tractor||!w.Works.HasTractor||!w.Works.Owns(Implement.Drill)||w.Works.Puller==p.Id||Mathf.Abs(p.Pos.y)>.25f||
                w.Works.Tool!=Implement.None&&!(pullingAway&&w.Works.Tool==Implement.Drill))
                return null;
            Worksite nearest=null;float distance=10;
            foreach(var b in w.Works.Buildings)
            {
                if(b.Kind!=BuildingKind.Shed)continue;
                var local=b.Local(p.Pos);
                if(local.z> -3.5f||-local.z>=distance||Mathf.Abs(local.x)>3.25f)continue;
                float angle=Mathf.Abs(Mathf.DeltaAngle(p.Yaw,180+90*b.Turn));
                if(angle>56)continue;
                nearest=b;distance=-local.z;
                var hook=b.Local(Fieldwork.Hitch(p.Pos,p.Yaw,Implement.Drill));
                ready=angle<21&&Mathf.Abs(hook.x)<.93f&&hook.z is <= -1.6f and >= -3.35f;
            }
            return nearest;
        }
        public static bool InReach(WorldState w,Worker p)=>w.Works.HasTractor&&(p.Tractor||
            (TractorActions.TractorDriver(w)==null&&w.Tractor.TowCar==0&&Farm.Near(p.Pos,w.Tractor.Pos,4.5f)));
        public static IServerCall Request(WorldState w,MachineAction op,int value=0)=>
            Requests.OperateMachine(op,value,w.Works.DriverRevision);
        public static string LoadLabel(FarmWorks a)=>a.Tool switch
        {
            Implement.Plough=>Loc.Get(a.Width==1?"Works.OneRow":"Works.TwoRows"),
            Implement.Drill=>Loc.Item(PackInventory.Seed(a.Grain))+" "+a.Seed[a.Grain]+Loc.Get("Simple.Of")+Rules.DrillCapacity,
            Implement.Spreader=>Loc.Item(ItemId.Fertilizer)+" "+a.Fertilizer,
            Implement.Tank=>Loc.Format("Works.Water",a.Water,Rules.DrillCapacity),
            _=>Loc.Format("Works.Fill",a.BinCount,a.BinCapacity)
        };
        public static string Guide(WorldState w,Worker p)
        {
            var a=w.Works;
            if(a.Lowered&&a.Tool==Implement.Header&&a.BinCapacity-a.BinCount<Rules.FieldYield)
                return Loc.Get("Works.Full");
            if(a.Lowered&&a.Tool==Implement.Drill&&a.Seed[a.Grain]==0)
                return Loc.Get("Works.AddSeed");
            if(a.Tool==Implement.None)return Loc.Get("Works.Choose");
            if(a.Tool==Implement.Plough)
            {
                if(Fieldwork.BedsFull(w))return Loc.Get("Hoe.Limit");
                if(!a.Lowered)return Loc.Get("Works.PloughRaised");
                if(!Fieldwork.Guide(w,p.Pos,p.Yaw,out float axis,out _))return Loc.Get("Works.Parallel");
                var line=new Fieldwork.Furrow(axis,a.Width);
                if(a.Assist&&!line.HasRoomAhead(w,p.Pos))
                    return Loc.Get("Works.NoGround");
                return Loc.Get(a.Assist?"Works.PloughStraight":"Works.PloughAhead");
            }
            if(!a.Lowered)return Loc.Get("Works.Raised");
            if(!Fieldwork.Guide(w,p.Pos,p.Yaw,out _,out float offset))return Loc.Get("Works.Parallel");
            return a.Assist?Loc.Get("Works.Assist"):Loc.Format("Works.Drift",Mathf.RoundToInt(offset*100));
        }
        [ServerRpc(Access=Access.Ground|Access.Tractor)]
        internal static RpcResult OperateMachine(RpcContext ctx,MachineAction action,int value,int revision)
        {
            var w=ctx.World;var a=w.Works;var p=ctx.Player;
            bool act=!ctx.IsPreview;
            bool byTractor=InReach(w,p)&&Mathf.Abs(p.Pos.y)<.3f;
            if(revision!=a.DriverRevision)return RpcResult.Reject(Loc.Get("Build.Changed"));
            if(action==MachineAction.Buy)return Purchase(w,p,value,act);
            if(action==MachineAction.Upgrade)
            {
                if(value<1||value>(int)Kit.Deep)return RpcResult.Reject(Loc.Get("Action.Unknown"));
                Kit kit=(Kit)value;
                if(kit==Kit.Tank)return Purchase(w,p,(int)Implement.Tank,act);
                if(kit is Kit.AutoFeed or Kit.Deep)
                {
                    if(!NearShed(w,p.Pos)&&!Freight.Near(w,p))return RpcResult.Reject(Loc.Get("Works.NeedShed"));
                }
                else
                {
                    if(!a.HasTractor)return RpcResult.Reject(Loc.Get("TractorShop.First"));
                    if(!Servicing(w,p))return RpcResult.Reject(Loc.Get("Works.Bring"));
                    if(kit==Kit.Trailer&&!a.HasCart)return RpcResult.Reject(Loc.Get("TractorShop.BuyCart"));
                    if(kit==Kit.Bin&&!a.Owns(Implement.Header))return RpcResult.Reject(Loc.Get("TractorShop.BuyHeader"));
                    if(a.Lowered)return RpcResult.Reject(Loc.Get("Works.LiftFirst"));
                }
                if(a.Installed(kit))return RpcResult.Reject(Loc.Get("Works.Installed"));
                if(w.Money<Price(kit))return RpcResult.Reject(Loc.Format("Trade.Cost",Price(kit)-w.Money));
                if(act)
                {
                    a.Kits|=1<<value;w.Money-=Price(kit);a.DriverRevision++;
                }
                return RpcResult.Allow(UpgradeName(kit));
            }
            if(!a.HasTractor)return RpcResult.Reject(Loc.Get("TractorShop.First"));
            if(!byTractor)return RpcResult.Reject(Loc.Get("Works.ApproachTractor"));
            if(action==MachineAction.CoupleDrill)
            {
                var shed=Bay(w,p,out bool ready);
                if(!Servicing(w,p)||!ready||shed==null||shed.Id!=value)return RpcResult.Reject(Loc.Get("Works.Reverse"));
                if(act){a.Tool=Implement.Drill;a.LastDriver=0;a.DriverRevision++;}
                return RpcResult.Allow(Loc.Get("Works.Locked"));
            }
            if(action==MachineAction.Lower)
            {
                if(!p.Tractor||a.Tool==Implement.None)return RpcResult.Reject(Loc.Get("Works.Choose"));
                if(value!=(a.Lowered?0:1))return RpcResult.Reject(Loc.Get("Build.Changed"));
                if(act){a.Lowered=!a.Lowered;a.LastDriver=0;a.DriverRevision++;}
                return RpcResult.Allow(Loc.Get(value==0?"Works.Raised":"Works.Down"));
            }
            if(action==MachineAction.Guide)
            {
                if(value!=(a.Assist?0:1))return RpcResult.Reject(Loc.Get("Build.Changed"));
                if(act){a.Assist=!a.Assist;a.DriverRevision++;}
                return RpcResult.Allow(Loc.Get(value==1?"Works.Assist":"Works.Manual"));
            }
            if(a.Lowered)return RpcResult.Reject(Loc.Get("Works.LiftFirst"));
            if(action==MachineAction.Select)
            {
                if((uint)value>LastProduct||value==Cart)return RpcResult.Reject(Loc.Get("Action.Unknown"));
                if(!Servicing(w,p))return RpcResult.Reject(Loc.Get("Works.Bring"));
                if(!a.Owns((Implement)value))return RpcResult.Reject(Loc.Get("TractorShop.BuyFirst"));
                if(value==(int)a.Tool)return RpcResult.Reject(Loc.Get("Works.Installed"));
                if(a.Puller==p.Id&&value!=0)return RpcResult.Reject(Loc.Get("TractorShop.Unhook"));
                if(act){a.Tool=(Implement)value;a.LastDriver=0;a.DriverRevision++;}
                return RpcResult.Allow(Name((Implement)value));
            }
            if(action==MachineAction.Grain)
            {
                if(a.Tool!=Implement.Drill)return RpcResult.Reject(Loc.Get("Works.Tool"));
                if((uint)value>=3)return RpcResult.Reject(Loc.Get("Action.Unknown"));
                if(act){a.Grain=value;a.DriverRevision++;}
                return RpcResult.Allow(Loc.Item(PackInventory.Seed(value)));
            }
            if(action!=MachineAction.Fill)return RpcResult.Reject(Loc.Get("Action.Unknown"));
            if(a.Tool==Implement.Tank)
            {
                bool well=NearShed(w,p.Pos)||Freight.Near(w,p);
                foreach(var point in w.Layout.Wells)if(Farm.Near(point.Pos,p.Pos,6))well=true;
                if(!well)return RpcResult.Reject(Loc.Get("Works.Well"));
                if(act){a.Water=Rules.DrillCapacity;a.DriverRevision++;}
                return RpcResult.Allow(Loc.Get("Works.TankReady"));
            }
            bool seed=a.Tool==Implement.Drill;
            if(!seed&&a.Tool!=Implement.Spreader)return RpcResult.Reject(Loc.Get("Works.Tool"));
            ItemId item=seed?PackInventory.Seed(a.Grain):ItemId.Fertilizer;
            int left=Rules.DrillCapacity-(seed?a.Seed[a.Grain]:a.Fertilizer);
            int number=Mathf.Min(left,p.Pack[item]+w.Trade.Stored(item));
            if(number<=0)return RpcResult.Reject(left==0?LoadLabel(a):Loc.Get("Pack.Missing")+Loc.Item(item));
            if(act)
            {
                Freight.Pay(w,p,item,number);
                if(seed)a.Seed[a.Grain]+=number;else a.Fertilizer+=number;
                a.DriverRevision++;
            }
            return RpcResult.Allow(Loc.Item(item)+"   +"+number);
        }
    }
}
