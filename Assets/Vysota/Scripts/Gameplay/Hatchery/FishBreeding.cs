using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class FishBreeding
    {
        public static int PenPrice => GameRules.Current.Fishing.PenPrice;
        public static int PenWood => GameRules.Current.Fishing.PenWood;
        public static int PenIron => GameRules.Current.Fishing.PenIron;
        public static int PenLimit => GameRules.Current.Fishing.PenLimit;
        public static int PenPlaces => GameRules.Current.Fishing.PenPlaces;
        public static int RoePrice => GameRules.Current.Fishing.RoePrice;
        public static int RoeCapacity => GameRules.Current.Fishing.RoeCapacity;
        public static int BroodRanks => GameRules.Current.Fishing.BroodRanks;
        public static float PenReach => GameRules.Current.Fishing.PenReach;
        public static float PenHalf => GameRules.Current.Fishing.PenHalf;

        public static string PetName(MountKind kind)=>kind==MountKind.Spark?"Искра":"Китолёт";
        public static int CountPets(WorldState w,MountKind kind)=>!SkyFishing.Tamed(w,kind)?0:
            1+(kind==MountKind.Spark?w.Nursery.Sparks:w.Nursery.Whales);
        public static int PetCapacity(WorldState w,MountKind kind)
        {
            int n=1;
            foreach(var pen in w.Nursery.Pens)if(pen.Kind==kind)n+=PenPlaces;
            return n;
        }
        public static int AtHome(WorldState w,MountKind kind)
        {
            int n=CountPets(w,kind);
            foreach(var p in w.Workers)if(SkyFishing.Riding(p)&&p.Ride==kind)n--;
            return Max(0,n);
        }
        public static int FeedCost(WorldState w)=>GameRules.Current.Fishing.FeedCostBase*(w.Nursery.Rank+1);
        public static float DailyRoe(WorldState w)
        {
            int home=AtHome(w,MountKind.Spark)+AtHome(w,MountKind.Whale);
            // The first full satellite pen brings the two home pens up to 5 eggs
            // per day. Keep every extra resident useful within the shared limit.
            float baseRate=home<=4?GameRules.Current.Fishing.RoeBaseRate*Sqrt(home):GameRules.Current.Fishing.RoeBaseRate*Sqrt(4)+2*(home-4f)/(PenPlaces*PenLimit-2);
            return Min(GameRules.Current.Fishing.DailyRoeLimit,baseRate*(1+GameRules.Current.Fishing.BroodRankYield*w.Nursery.Rank));
        }
        public static void HatcheryTick(WorldState w,float dt)
        {
            var h=w.Nursery??=new Hatchery();
            if(h.Roe>=RoeCapacity||dt<=0||!Farm.Finite(dt))return;
            h.Progress+=dt*DailyRoe(w)/WorldQuery.DayLength;
            if(h.Progress<1)return;
            int n=FloorToInt(h.Progress);
            h.Roe=Min(RoeCapacity,h.Roe+n);
            h.Progress=h.Roe>=RoeCapacity?0:h.Progress-n;
        }

        internal static string StockFish(WorldState w,Worker p,MountKind kind,bool act,out bool ok)
        {
            ok=false;
            if(kind!=MountKind.Spark&&kind!=MountKind.Whale)return "Выберите вид рыбы";
            bool big=kind==MountKind.Whale;
            if(CountPets(w,kind)>=PetCapacity(w,kind))return "Не хватает мест   ·   Постройте загон";
            var fish=big?ItemId.Whale:ItemId.Spark;
            if(p.Pack[fish]<=0)return "Сначала поймайте рыбу   ·   "+PetName(kind);
            ok=true;
            if(!act)return "Приручить   ·   "+PetName(kind);
            p.Pack.TryRemove(fish);
            if(SkyFishing.Tamed(w,kind))
            {
                if(big)w.Nursery.Whales++;else w.Nursery.Sparks++;
            }
            else w.Tamed|=(byte)kind;
            p.Ride=kind;
            Farm.Announce(w,"Новый спутник   ·   "+PetName(kind)+"   "+CountPets(w,kind)+" / "+PetCapacity(w,kind));
            return "";
        }

        static bool PenSquare(Vector3 a,Vector3 b,float half)=>Abs(a.x-b.x)<half&&Abs(a.z-b.z)<half;
        public static bool PenBlocked(WorldState w,Vector3 at)
        {
            if(w.Nursery==null)return false;
            foreach(var pen in w.Nursery.Pens)if(PenSquare(pen.Pos,at,PenHalf+.91f))return true;
            return false;
        }
        public static FishPen ClosestPen(WorldState w,Worker p)
        {
            FishPen nearest=null;
            float best=PenReach*PenReach;
            foreach(var pen in w.Nursery.Pens)
            {
                float d=Farm.DistanceSq(pen.Pos,p.Pos);
                if(d>best)continue;
                nearest=pen;best=d;
            }
            return nearest;
        }
        public static bool PenAffordable(WorldState w,IInventoryView bag)=>w.Money>=PenPrice&&bag[ItemId.Wood]>=PenWood&&bag[ItemId.Iron]>=PenIron;
        static string PenSite(WorldState w,Worker p,Vector3 center)
        {
            int island=IslandPlots.IslandAt(center);
            if(island!=0)return "Нужна своя земля";
            if(!Farm.Near(p.Pos,center,PenReach))return "Подойдите ближе";
            Vector3 pad=SkyFishing.AirPad;
            if(PenSquare(center,pad,PenHalf+2.65f))return "Оставьте свободной площадку H";
            if(PenSquare(center,w.Tractor.Pos,PenHalf+2.2f))return "Уберите трактор";
            foreach(var car in w.Cars)
                if(PenSquare(center,car.Pos,PenHalf+2.45f))return "Уберите машину";
            foreach(var worker in w.Workers)
                if(worker.Pos.y<3.4f&&PenSquare(center,worker.Pos,PenHalf+.59f))
                    return worker==p?"Отойдите на пару шагов":"На участке стоит работник";
            // The pen occupies a whole 5x5 footprint on the shared 1.5 m grid.
            // Check every tile so wells, plots, machine pads and trees stay accessible.
            for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++)
                if(!Farm.CanPlace(w,center+new Vector3(x*WorldQuery.Grid,0,z*WorldQuery.Grid)))return "Нужен свободный участок 6 × 6 м";
            return null;
        }

        [ServerRpc]
        internal static RpcResult Stock(RpcContext ctx, int species)
        {
            string message = ResolveStock(ctx.World, ctx.Player, species, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        static string ResolveStock(WorldState w, Worker p, int species, bool act, out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            if(species!=1&&species!=2)return "Выберите вид рыбы";
            return StockFish(w,p,(MountKind)species,act,out ok);
        }

        [ServerRpc]
        internal static RpcResult BuildPen(RpcContext ctx, int species, Vector3 point)
        {
            string message = ResolveBuildPen(ctx.World, ctx.Player, species, point, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        static string ResolveBuildPen(WorldState w, Worker p, int species, Vector3 point, bool act, out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            if(species!=1&&species!=2)return "Выберите вид рыбы";
            if(!CrewActions.Grounded(p)||!Farm.Finite(point.x)||!Farm.Finite(point.z))return "Выберите участок на земле";
            if(h.Pens.Count>=PenLimit)return "Все загоны построены";
            if(!PenAffordable(w,p.Pack))return "Нужно 100 руб., 6 дерева и 3 железа";
            var at=WorldQuery.Snap(point);
            var issue=PenSite(w,p,at);
            if(issue!=null)return issue;
            ok=true;
            if(!act)return "Поставить загон   ·   "+PetName((MountKind)species);
            p.Pack.TryRemove(ItemId.Wood,PenWood);p.Pack.TryRemove(ItemId.Iron,PenIron);w.Money-=PenPrice;
            h.Pens.Add(new FishPen{Id=++w.NextId,Kind=(MountKind)species,Pos=at});
            Farm.Announce(w,"Новый загон   ·   "+PetName((MountKind)species)+"   +2 места");
            return "";
        }

        [ServerRpc]
        internal static RpcResult DismantlePen(RpcContext ctx, int penId)
        {
            string message = ResolveDismantlePen(ctx.World, ctx.Player, penId, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        static string ResolveDismantlePen(WorldState w, Worker p, int penId, bool act, out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            var pen=ClosestPen(w,p);
            if(pen==null||pen.Id!=penId)return "Подойдите к своему загону";
            if(PetCapacity(w,pen.Kind)-PenPlaces<CountPets(w,pen.Kind))
                return "Загон занят. Рыбам нужно другое место";
            ok=true;
            if(!act)return "Разобрать загон   ·   +50 руб.";
            h.Pens.Remove(pen);w.Money+=PenPrice/2;
            return "Загон разобран   ·   +50 руб.";
        }

        [ServerRpc]
        internal static RpcResult SellRoe(RpcContext ctx)
        {
            string message = ResolveSellRoe(ctx.World, ctx.Player, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        static string ResolveSellRoe(WorldState w, Worker p, bool act, out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            if(h.Roe<1)return "Пока нет икры";
            int earned=h.Roe*RoePrice;
            ok=true;
            if(act){w.Money+=earned;h.Roe=0;}
            return (act?"Икра продана":"Продать икру")+"   ·   +"+earned+" руб.";
        }

        [ServerRpc]
        internal static RpcResult FeedRoe(RpcContext ctx)
        {
            string message = ResolveFeedRoe(ctx.World, ctx.Player, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        static string ResolveFeedRoe(WorldState w, Worker p, bool act, out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            if(h.Rank>=BroodRanks)return "Питомник полностью улучшен";
            int cost=FeedCost(w);
            if(h.Roe<cost)return "Нужно икры   ·   "+cost;
            ok=true;
            if(!act)return "Улучшить питомник   ·   "+cost+" икры";
            h.Roe-=cost;h.Rank++;
            Farm.Announce(w,"Питомник   ·   уровень "+h.Rank+"   ·   +15% к выходу икры");
            return "";
        }
    }
}
