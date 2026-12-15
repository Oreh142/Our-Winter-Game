using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class NurseryCycle
    {
        public static HarvestRules Rules=>GameRules.Current.Harvest;
        public static MountKind Species(FishLine line)=>line is FishLine.Whale or FishLine.Ironback?MountKind.Whale:MountKind.Spark;
        public static string Name(FishLine line)=>line switch
        {
            FishLine.Spark=>Loc.Item(ItemId.Spark),FishLine.Whale=>Loc.Item(ItemId.Whale),
            FishLine.Glow=>Loc.Get("FishFarm.Glow"),
            FishLine.Frost=>Loc.Get("FishFarm.Frost"),
            FishLine.Gold=>Loc.Get("FishFarm.Gold"),
            FishLine.Ironback=>Loc.Get("FishFarm.Ironback"),
            _=>""
        };
        public static string Trait(FishLine line)=>line switch
        {
            FishLine.Spark=>Loc.Get("FishFarm.Easy"),
            FishLine.Whale=>Loc.Get("FishFarm.Heavy"),
            FishLine.Glow=>Loc.Get("FishFarm.Fast"),
            FishLine.Frost=>Loc.Get("FishFarm.Winter"),
            FishLine.Gold=>Loc.Get("FishFarm.GoldTip"),
            FishLine.Ironback=>Loc.Get("FishFarm.IronTip"),
            _=>""
        };
        public static string Stage(LifeStage stage)=>stage switch
        {
            LifeStage.Eggs=>Loc.Get("FishFarm.Eggs"),
            LifeStage.Fry=>Loc.Get("FishFarm.Fry"),
            LifeStage.Waiting=>Loc.Get("FishFarm.Hold"),
            LifeStage.Rearing=>Loc.Get("FishFarm.Grow"),
            LifeStage.Mature=>Loc.Get("FishFarm.Mature"),
            LifeStage.Guided=>Loc.Get("FishFarm.Flight"),
            LifeStage.Returning=>Loc.Get("FishFarm.Recall"),
            _=>Loc.Get("FishFarm.Free")
        };
        public static bool Lesson(WorldState w)=>w.Orders>0&&!w.Works.Starter;
        public static bool Unlocked(WorldState w,FishLine line)
        {
            if(line==FishLine.Spark&&Lesson(w))return true;
            if(!SkyFishing.Tamed(w,Species(line)))return false;
            return line switch
            {
                FishLine.Whale=>w.Works.Installed(Kit.Deep),
                FishLine.Glow=>w.Fishery.Grown>=1,
                FishLine.Frost=>w.Nursery.Rank>0,
                FishLine.Gold=>w.Fishery.Delivered>=1,
                FishLine.Ironback=>w.Fishery.Grown>=3&&w.Works.Installed(Kit.Deep),
                FishLine.Spark=>true,_=>false
            };
        }
        public static string UnlockHint(FishLine line)=>line switch
        {
            FishLine.Whale=>Loc.Get("FishFarm.OpenWhale"),
            FishLine.Glow=>Loc.Get("FishFarm.OpenGlow"),
            FishLine.Frost=>Loc.Get("FishFarm.OpenFrost"),
            FishLine.Gold=>Loc.Get("FishFarm.OpenGold"),
            FishLine.Ironback=>Loc.Get("FishFarm.OpenIron"),
            _=>Loc.Get("FishFarm.OpenSpark")
        };
        public static float Duration(WorldState w,Brood lot)
        {
            if(lot.Stage==LifeStage.Eggs)return Rules.Incubation;
            float factor=lot.Species==MountKind.Whale?1.25f:lot.Line==FishLine.Frost&&WorldSeasons.SeasonIndex(w)==0?.7f:1;
            return Rules.Rearing*factor;
        }
        public static int Quote(WorldState w,Brood lot,bool flight)
        {
            if(lot==null)return 0;
            bool early=lot.Stage==LifeStage.Fry;
            int price=Market.Price(w.Trade,early?ItemId.Fry:ItemId.School);
            if(lot.Species==MountKind.Whale)price+=price/3;
            if(lot.Line==FishLine.Gold)price+=price/4;
            if(flight&&w.Fishery.PremiumDay!=w.Day)price+=Rules.FlightPremium;
            return price;
        }
        public static IServerCall Request(WorldState w,int id,BroodAction op,FishLine line=FishLine.Spark,int other=0)
        {
            var current=w.Works.Find(id);
            var lot=w.Fishery.Find(current?.Batch??0);
            return Requests.RaiseFish(id,op,line,other,lot?.Id??0,lot?.Revision??0,Quote(w,lot,op==BroodAction.Launch));
        }
        public static Worksite Destination(WorldState w,Worksite incubator,MountKind species)
        {
            Worksite nearest=null;
            float distance=float.MaxValue;
            foreach(var b in w.Works.Buildings)
            {
                if(b.Kind!=BuildingKind.Cage||b.Batch!=0||species==MountKind.Whale&&!w.Works.Installed(Kit.Deep))continue;
                float d=Farm.DistanceSq(b.Pos,incubator.Pos);
                if(d<distance){distance=d;nearest=b;}
            }
            return nearest;
        }
        static bool Water(WorldState w,Worksite b,Worker p,bool act)
        {
            foreach(var site in w.Sites)
                if(site.Kind==SiteKind.Sprinkler&&site.Tank>0&&Farm.Near(b.Pos,site.Pos,Progression.Irrigation(w)))
                {if(act)site.Tank--;return true;}
            if(p.Water<1)return false;
            if(act)p.Water--;
            return true;
        }

        [ServerRpc(Access=Access.Mobile)]
        internal static RpcResult RaiseFish(RpcContext ctx,int id,BroodAction action,FishLine line,int other,int expected,int revision,int quote)
        {
            var w=ctx.World;var p=ctx.Player;var b=w.Works.Find(id);
            bool act=!ctx.IsPreview;
            if(b==null||b.Kind is not (BuildingKind.Incubator or BuildingKind.Cage))return RpcResult.Reject(Loc.Get("Build.Changed"));
            var lot=w.Fishery.Find(b.Batch);
            if(expected!=b.Batch||revision!=(lot?.Revision??0))return RpcResult.Reject(Loc.Get("Build.Changed"));
            if(action==BroodAction.Recall&&lot!=null&&lot.Pilot==p.Id&&lot.Stage==LifeStage.Guided)
            {
                if(act)SchoolFlight.Return(w,lot);
                return RpcResult.Allow(Loc.Get("FishFarm.Recall"));
            }
            if(p.Passenger||IslandPlan.Distance(b,p.Pos)>5.2f||Abs(p.Pos.y)>6)return RpcResult.Reject(Loc.Get("Action.MoveCloser"));
            if(action==BroodAction.Incubate)
            {
                if(b.Kind!=BuildingKind.Incubator||lot!=null)return RpcResult.Reject(Loc.Get("Build.Busy"));
                if(!Unlocked(w,line))return RpcResult.Reject(UnlockHint(line));
                bool free=Lesson(w)&&line==FishLine.Spark;
                if(!free&&w.Nursery.Roe==0)return RpcResult.Reject(Loc.Get("Hatchery.NoRoe"));
                if(!free&&!Freight.CanPay(w,p,ItemId.Feed,1))return RpcResult.Reject(Loc.Get("FishFarm.GetFeed"));
                if(!Water(w,b,p,act))return RpcResult.Reject(Loc.Get("FishFarm.NoWater"));
                if(act)
                {
                    if(free)w.Works.Starter=true;
                    else{w.Nursery.Roe--;Freight.Pay(w,p,ItemId.Feed,1);}
                    var birth=new Brood{Id=++w.NextId,Facility=b.Id,Line=line,Stage=LifeStage.Eggs,Lesson=free,Center=b.Pos+Vector3.up};
                    w.Fishery.Batches.Add(birth);b.Batch=birth.Id;b.Revision++;
                }
                return RpcResult.Allow(Loc.Get(free?"FishFarm.Tutorial":"FishFarm.Start"));
            }
            if(lot==null)return RpcResult.Reject(Loc.Get("FishFarm.Free"));
            if(action==BroodAction.Transfer)
            {
                if(lot.Stage!=LifeStage.Fry)return RpcResult.Reject(Stage(lot.Stage));
                var target=w.Works.Find(other);
                if(target==null||target.Kind!=BuildingKind.Cage||target.Batch!=0)return RpcResult.Reject(Loc.Get("FishFarm.NeedCage"));
                if(lot.Species==MountKind.Whale&&!w.Works.Installed(Kit.Deep))return RpcResult.Reject(UnlockHint(FishLine.Whale));
                if(act)
                {
                    b.Batch=0;b.Revision++;target.Batch=lot.Id;target.Revision++;
                    lot.Facility=target.Id;lot.Progress=0;lot.Revision++;
                    lot.Center=SchoolFlight.Hook(target,0);
                    lot.Deep=lot.Species==MountKind.Whale;
                    lot.Stage=LifeStage.Waiting;
                }
                return RpcResult.Allow(Loc.Get("FishFarm.Move"));
            }
            if(action==BroodAction.Feed)
            {
                if(lot.Stage!=LifeStage.Waiting)return RpcResult.Reject(Stage(lot.Stage));
                if(!lot.Lesson&&!Freight.CanPay(w,p,ItemId.Feed,1))return RpcResult.Reject(Loc.Get("FishFarm.GetFeed"));
                if(act)
                {
                    if(!lot.Lesson)Freight.Pay(w,p,ItemId.Feed,1);
                    lot.Stage=LifeStage.Rearing;lot.Revision++;
                }
                return RpcResult.Allow(Loc.Get("FishFarm.Lower"));
            }
            if(lot.Stage!=LifeStage.Mature&&(action!=BroodAction.Sell||lot.Stage!=LifeStage.Fry))
                return RpcResult.Reject(Stage(lot.Stage));
            if(action==BroodAction.Adopt)
            {
                var kind=lot.Species;
                if(FishBreeding.CountPets(w,kind)>=FishBreeding.PetCapacity(w,kind))return RpcResult.Reject(Loc.Get("Hatchery.NoSlots"));
                if(act)
                {
                    if(!SkyFishing.Tamed(w,kind))w.Tamed|=(byte)kind;
                    else if(kind==MountKind.Whale)w.Nursery.Whales++;else w.Nursery.Sparks++;
                    if(!p.Flying)p.Ride=kind;
                    w.Fishery.Adopted++;w.Fishery.Lines|=1<<(int)lot.Line;
                    Release(w,lot);
                }
                return RpcResult.Allow(Loc.Get("FishFarm.Adopt"));
            }
            bool guide=action==BroodAction.Launch;
            if(action!=BroodAction.Sell&&!guide)return RpcResult.Reject(Loc.Get("Action.Unknown"));
            if(quote!=Quote(w,lot,guide)||w.Money>int.MaxValue-quote-100)return RpcResult.Reject(Loc.Get("Trade.Changed"));
            if(guide)return SchoolFlight.Launch(ctx,lot,quote);
            if(act)Pay(w,lot,quote,false);
            return RpcResult.Allow(Loc.Format("FishFarm.Sell",quote));
        }
        static void Release(WorldState w,Brood lot)
        {
            var b=w.Works.Find(lot.Facility);
            b.Batch=0;b.Revision++;
            w.Fishery.Batches.Remove(lot);
        }
        internal static void Pay(WorldState w,Brood lot,int money,bool flown)
        {
            Market.Record(w.Trade,lot.Stage==LifeStage.Fry?ItemId.Fry:ItemId.School,1);
            w.Money+=money;w.Fishery.Sold++;
            w.Fishery.LastPay=money;
            if(flown)w.Fishery.Delivered++;
            Release(w,lot);
            Progression.Earn(w,Discipline.Fishing,flown?4:2);
            Farm.Announce(w,Loc.Format("FishFarm.Paid",Name(lot.Line),money));
        }
        internal static void Tick(WorldState w,float dt)
        {
            if(w.Workers.Count==0)return;
            for(int i=w.Fishery.Batches.Count-1;i>=0;i--)
            {
                var lot=w.Fishery.Batches[i];var b=w.Works.Find(lot.Facility);
                if(lot.InFlight){SchoolFlight.Tick(w,lot,b,dt);continue;}
                if(lot.Stage==LifeStage.Waiting&&w.Works.Installed(Kit.AutoFeed)&&(lot.Lesson||w.Trade.Stored(ItemId.Feed)>0))
                {
                    if(!lot.Lesson){w.Trade.Stock[(int)ItemId.Feed]--;w.Trade.Revision++;}
                    lot.Stage=LifeStage.Rearing;lot.Revision++;
                }
                if(b.Kind==BuildingKind.Cage)
                {
                    float depth=Rules.LowCage*(lot.Deep?1.55f:1);
                    lot.Winch=MoveTowards(lot.Winch,lot.Stage==LifeStage.Rearing?depth:0,dt*3.5f);
                    lot.Center=SchoolFlight.Hook(b,lot.Winch);
                }
                if(lot.Stage is not (LifeStage.Eggs or LifeStage.Rearing))continue;
                lot.Progress=Min(1,lot.Progress+dt/Duration(w,lot));
                if(lot.Progress<.99999f)continue;
                lot.Progress=1;
                if(lot.Stage==LifeStage.Eggs)lot.Stage=LifeStage.Fry;
                else {lot.Stage=LifeStage.Mature;w.Fishery.Grown++;}
                lot.Revision++;
                Farm.Announce(w,Name(lot.Line)+"    "+Stage(lot.Stage));
            }
        }
    }
}
