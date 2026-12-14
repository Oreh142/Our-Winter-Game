using UnityEngine;

namespace Vysota
{
    public static partial class FarmCommands
    {
        static readonly string[] Names={"Рожь","Свёкла","Лунник","Поливалка","Маяк","Хлеб","Серп","Подкормка","Рюкзак","Топор","Лейка","Саженец","Пустая рука"};
        static readonly string[] Costs={
            "1 семя", "1 семя", "1 семя", "Изготовить на станках", "Изготовить на станках",
            "2 ржи", "2 железа, 1 лунник, 4 руб.", "1 свёкла, 1 руб.", "Два уровня расширения"
        };
        public static string Name(Tool t) => (int)t<Names.Length ? Names[(int)t]:"?";
        public static string Cost(Tool t) => t switch {
            Tool.Bread => $"{GameRules.Current.Economy.BreadRye} ржи",
            Tool.Sickle => $"{GameRules.Current.Economy.SickleIron} железа, {GameRules.Current.Economy.SickleMoon} лунник, {GameRules.Current.Economy.SicklePrice} руб.",
            Tool.Fertilizer => $"{GameRules.Current.Economy.FertilizerBeet} свёкла, {GameRules.Current.Economy.FertilizerPrice} руб.",
            _ => (int)t < Costs.Length ? Costs[(int)t] : "?"
        };
        public static string Name(BeastKind k) => k switch {
            BeastKind.Mite => "Клещевик", BeastKind.Wisp => "Катушка",
            BeastKind.Bell => "Звонарь", BeastKind.Reaper => "Жнец", BeastKind.Leviathan => "Левиафан", _ => "?"
        };

        public static RpcResult Evaluate(WorldState w, ulong id, IServerCall request)
        {
            var p = w == null ? null : WorldQuery.Player(w, id);
            if (p == null) return RpcResult.Reject("Ожидание работника");
            if (p.Hp <= 0) return RpcResult.Reject("Возвращение через " + Mathf.CeilToInt(p.Respawn) + " с");
            var mode = p.HookedBy != 0 ? Access.Hooked : p.DropSpeed > 0 ? Access.Falling :
                p.Snag != 0 ? Access.Line : p.WellId != 0 ? Access.Well : p.RailSeat != 0 ? Access.Rail :
                p.Tractor ? Access.Tractor : p.Seat > 0 ? Access.Bench : p.Flying ? Access.Flying : Access.Ground;
            if ((mode & request.Access) == 0) return RpcResult.Reject(mode switch
            {
                Access.Hooked => "Жмите пробел, чтобы сорваться",
                Access.Falling => "Дождитесь приземления",
                Access.Line => "Сначала смотайте леску",
                Access.Well => "Сначала отпустите ворот",
                Access.Rail => "Сначала сойдите с поезда",
                Access.Tractor => "Сначала выйдите из трактора",
                Access.Bench => "Сначала встаньте со скамьи",
                Access.Flying => "Сначала приземлитесь",
                _ => "Нет действия"
            });
            return request.Invoke(new RpcContext(w, p, true, default));
        }

        public static bool Preview(WorldState w, ulong id, IServerCall request) => Evaluate(w, id, request).Allowed;
        public static string Hint(WorldState w, ulong id, IServerCall request) => Evaluate(w, id, request).Hint;

        public static string Apply(WorldState w, ulong id, IServerCall request) =>
            Apply(w, id, request, default).Hint;

        public static RpcResult Apply(WorldState w, ulong id, IServerCall request, ClientTargets clients)
        {
            var decision = Evaluate(w, id, request);
            if (!decision.Allowed) return decision;
            return request.Invoke(new RpcContext(w, WorldQuery.Player(w, id), false, clients));
        }

        [ServerRpc(Access = Access.Ground | Access.Rail)]
        internal static RpcResult Use(RpcContext ctx, int siteId, Tool tool, Vector3 point)
        {
            bool ok;
            string message = ctx.Player.RailSeat != 0
                ? TrainRiders.RideTrain(ctx.World, ctx.Player, true, !ctx.IsPreview, out ok)
                : FieldAction(ctx.World, ctx.Player, siteId, tool, point, false, !ctx.IsPreview, out ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc]
        internal static RpcResult Remove(RpcContext ctx, int siteId, Vector3 point)
        {
            string message = FieldAction(ctx.World, ctx.Player, siteId, Tool.Empty, point, true, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc]
        internal static RpcResult Sell(RpcContext ctx)
        {
            string message = PackEconomy.SellSurplus(ctx.World, ctx.Player.Pack, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc]
        internal static RpcResult Craft(RpcContext ctx, Tool tool)
        {
            string message = Craft(ctx.World, ctx.Player, tool, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        // Retired purchase is intentionally a rejection, including in old UI tests.
        [ServerRpc(Access = Access.Free)]
        internal static RpcResult BuyIsland(RpcContext ctx, int island) => RpcResult.Reject("Продажа участков закрыта");

        static string FieldAction(WorldState w, Worker p, int siteId, Tool tool, Vector3 point, bool remove, bool act, out bool ok)
        {
            ok = false;
            if(!Farm.Finite(point.x)||!Farm.Finite(point.z)) return "Укажите участок";
            Site s=siteId==0?null:WorldQuery.FindSite(w,siteId);
            if(siteId!=0 && s==null) return "Цель изменилась";
            if(siteId==0)
            {
                var tile=WorldQuery.Snap(point);
                foreach(var site in w.Sites)
                {
                    if(!Farm.Near(site.Pos,tile,.01f)) continue;
                    s=site;
                    break;
                }
            }
            if(s==null)
            {
                if(remove) return "Укажите грядку или постройку";
                if(!Farm.Near(p.Pos,WorldQuery.Snap(point),WorldQuery.Reach)) return "Подойдите ближе";
                return Place(w,p.Pack,tool,WorldQuery.Snap(point),act,out ok);
            }
            if(!Farm.Near(p.Pos,s.Pos,WorldQuery.Reach)) return "Подойдите ближе";
            if(s.Kind==SiteKind.Tree)return "Рубить дерево";
            if(s.Kind==SiteKind.Workbench)return Production.TableAction(w,p,s,remove,act,out ok);
            if(remove)
            {
                if(s.Kind==SiteKind.Plot)
                {
                    var refund=PackInventory.Seed((int)s.Crop);
                    if(!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(refund)}))return "Освободите ячейку";
                    ok=true;
                    if(!act) return "Убрать посев. Вернётся семя";
                    p.Pack.TryAdd(refund);
                    w.Sites.Remove(s);
                    return "Семя возвращено";
                }
                if(s.Kind!=SiteKind.Beacon && s.Kind!=SiteKind.Sprinkler) return "Нельзя разобрать";
                var machine=s.Kind==SiteKind.Beacon?ItemId.Beacon:ItemId.Sprinkler;
                if(!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(machine)}))return "Освободите ячейку";
                ok=true;
                if(!act) return "Вернуть установку в рюкзак";
                p.Pack.TryAdd(machine);
                w.Sites.Remove(s);
                return "Установка в рюкзаке";
            }
            switch(s.Kind)
            {
                case SiteKind.Plot:
                    int i=(int)s.Crop;
                    string crop=Name(s.Crop);
                    if(s.Growth>=1)
                    {
                        if(p.Pack.Held.Id!=ItemId.Sickle)return PackInventory.Need(p.Pack,ItemId.Sickle);
                        var rules=GameRules.Current.Cultivation;
                        if(!PackEconomy.Receive(w,p.Pack,stackalloc ItemStack[]{
                            new(PackInventory.Crop(i),rules.HarvestYield),new(PackInventory.Seed(i),rules.SeedYield)
                        },act,out int sale))return "Освободите ячейку в рюкзаке";
                        ok=true;
                        if(!act) return "Собрать  ·  "+crop;
                        Progression.Earn(w,Discipline.Field,GameRules.Current.Cultivation.CropExperience+i,p);
                        w.Sites.Remove(s);
                        return $"{crop} +{GameRules.Current.Cultivation.HarvestYield}  ·  Семена +{GameRules.Current.Cultivation.SeedYield}"+PackEconomy.Overflow(sale);
                    }
                    if(p.Pack.Held.Id==ItemId.Fertilizer)
                    {
                        float growth=GameRules.Current.Cultivation.FertilizedGrowth;
                        if(s.Growth>=growth)return "Подкормка уже не ускорит рост";
                        ok=p.Pack.TryUseHeld(ItemId.Fertilizer,act);
                        if(act&&ok)s.Growth=growth;
                        return act?"Грядка подкормлена":"Подкормить  ·  "+crop;
                    }
                    if(s.Watered) return crop+"  ·  "+(int)(s.Growth*100)+"%  ·  Полито";
                    if(p.Pack.Held.Id!=ItemId.WateringCan)return PackInventory.Need(p.Pack,ItemId.WateringCan);
                    if(p.Water<1) return "Наберите воду в колодце";
                    ok=true;
                    if(!act) return "Полить  ·  "+crop;
                    p.Water--;
                    s.Watered=true;
                    return "Грядка полита";
                case SiteKind.Well:
                    if(p.Pack.Held.Id!=ItemId.WateringCan)return PackInventory.Need(p.Pack,ItemId.WateringCan);
                    return WellWinch.StartWell(w,p,s,act,out ok);
                case SiteKind.Beacon:
                    return $"Маяк  ·  Радиус {Progression.BeaconRange(w):0.#} м";
                case SiteKind.Sprinkler:
                    if(p.Pack.Held.Id!=ItemId.WateringCan)return PackInventory.Need(p.Pack,ItemId.WateringCan);
                    return IrrigationTanks.FillTank(p,s,act,out ok);
                case SiteKind.Scrap:
                case SiteKind.Stump:
                    if(s.Cooldown>0) return "Восстановится через "+Mathf.CeilToInt(s.Cooldown)+" с";
                    bool wood=s.Kind==SiteKind.Stump;
                    if(wood&&p.Pack.Held.Id!=ItemId.Axe)return PackInventory.Need(p.Pack,ItemId.Axe);
                    int yieldCount=Progression.Yield(w,wood);
                    if(!PackEconomy.Receive(w,p.Pack,stackalloc ItemStack[]{
                        new(wood?ItemId.Wood:ItemId.Iron,yieldCount)
                    },act,out int extra))return "Освободите ячейку в рюкзаке";
                    ok=true;
                    if(!act) return wood?"Собрать древесину":"Собрать лом";
                    s.Cooldown=(wood?GameRules.Current.Cultivation.StumpRegrowth:GameRules.Current.Cultivation.ScrapRegrowth)/(1+GameRules.Current.Progression.RegrowthBonus*Progression.Mastery(w,Discipline.Works));
                    Progression.Earn(w,Discipline.Works,GameRules.Current.Cultivation.CollectExperience,p);
                    return (wood?"Дерево +":"Железо +")+yieldCount+PackEconomy.Overflow(extra);
                case SiteKind.Depot: return SendCargo(w,p,act,out ok);
                default: return "Нет действия";
            }
        }

        static string Place(WorldState w,IInventory bag,Tool tool,Vector3 tile,bool act,out bool ok)
        {
            ok=false;
            if(!Farm.CanPlace(w,tile)) return "Нужна свободная земля в поле";
            if(tool<=Tool.Moon)
            {
                int i=(int)tool;
                var seed=PackInventory.Seed(i);
                if(!bag.TryUseHeld(seed,act))return PackInventory.Need(bag,seed);
                ok=true;
                if(!act) return "Посадить  ·  "+Name(tool);
                var s=Farm.Add(w,SiteKind.Plot,tile);
                s.Crop=tool;
                return "Посев  ·  "+Name(tool);
            }
            if(tool!=Tool.Beacon && tool!=Tool.Sprinkler) return "Выберите семена или постройку";
            bool beacon=tool==Tool.Beacon;
            foreach(var p in w.Workers) if(!p.Flying && Farm.Near(tile,p.Pos,1f)) return "Участок занят";
            if(!Production.TakeMachine(bag,tool,act,out string reason))return reason;
            ok=true;
            if(!act) return "Поставить  ·  "+Name(tool);
            Farm.Add(w,beacon?SiteKind.Beacon:SiteKind.Sprinkler,tile);
            return beacon?"Постройка  ·  "+Name(tool):"Бак пуст   ·   Наполните его лейкой";
        }
    }
}
