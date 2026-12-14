using System;
using UnityEngine;

namespace Vysota
{
    public static class FarmCommands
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

        // All state comes from the farm snapshot, including the seed for repeatable contracts.
        public static int Required(WorldState w,Tool crop)
        {
            int i=(int)crop;
            if(i>2) return 0;
            if(w.Orders==0) return i==0?GameRules.Current.Economy.FirstOrderRye:i==1?GameRules.Current.Economy.FirstOrderBeet:0;
            if(w.Orders==1) return i==1?GameRules.Current.Economy.SecondOrderBeet:GameRules.Current.Economy.SecondOrderOther;
            uint h=unchecked((uint)(w.Seed*31+w.Orders*7919+i*9311));
            h=(h^(h>>16))*0x45d9f3bu;
            int beds=1+(int)((h^(h>>16))%(uint)Math.Min(GameRules.Current.Economy.MaxOrderBeds,2+w.Orders/3));
            return GameRules.Current.Economy.OrderYield*beds;
        }
        public static bool Ready(WorldState w,IInventoryView bag)
        {
            for(int i=0;i<3;i++) if(bag[PackInventory.Crop(i)]<Required(w,(Tool)i)) return false;
            return true;
        }
        public static string Order(WorldState w,IInventoryView bag)
        {
            string s="";
            for(int i=0;i<3;i++)
            {
                int need=Required(w,(Tool)i);
                if(need>0) s+=(s.Length>0?"  ·  ":"")+Name((Tool)i)+" "+bag[PackInventory.Crop(i)]+"/"+need;
            }
            return s;
        }
        public static string Goal(WorldState w,IInventoryView bag)
        {
            if(w.Incursion>0)
            {
                var b=TrainIncursions.Leader(w);
                if(b==null || w.Incursion<=TrainIncursions.RetreatTime) return "Дождитесь освобождения платформы";
                if(b.Intent==Intent.Windup)
                    return (b.Aim-b.Pos).sqrMagnitude>.1f?"Рывок! Шагните в сторону":"Удар! Выйдите из круга";
                return "Остановите машины или дождитесь их отхода";
            }
            if(TrainIncursions.Incoming(w)) return "Отойдите от платформы. Подготовьте маяк";
            if(w.Dispatch>0) return "Возврат состава через "+Mathf.CeilToInt(w.Dispatch)+" с";
            if(Ready(w,bag)) return "Отнесите урожай к поезду на севере";
            bool dry=false;
            Tool missing=Tool.Rye;
            bool need=false;
            for(int i=0;i<3;i++)
            {
                int deficit=Required(w,(Tool)i)-bag[PackInventory.Crop(i)];
                if(deficit<=0) continue;
                foreach(var s in w.Sites)
                {
                    if(s.Kind!=SiteKind.Plot || (int)s.Crop!=i) continue;
                    if(s.Growth>=1) return "Соберите урожай  ·  "+Name(s.Crop);
                    deficit-=GameRules.Current.Cultivation.HarvestYield;
                    if(!s.Watered) dry=true;
                }
                if(deficit>0 && !need) { need=true; missing=(Tool)i; }
            }
            if(dry) return "Полейте сухие грядки. Вода в колодце";
            if(need) return "Посадите на свободном месте  ·  "+Name(missing);
            if(w.Phase==Phase.Night) return "Посевы растут. Самое время для рыбалки";
            return "Посевы растут. Соберите дерево и железо";
        }

        // The same decision path produces the contextual tooltip and the applied command.
        // Reading a hint is side-effect free, including in the presence of a stale target id.
        public readonly struct Evaluation
        {
            public readonly bool Allowed;
            public readonly string Hint;
            internal Evaluation(bool allowed, string hint) { Allowed = allowed; Hint = hint; }
        }

        public static Evaluation Evaluate(WorldState w, ulong id, FarmCommand command)
        {
            string hint = Resolve(w, id, command, false, out bool allowed);
            return new Evaluation(allowed, hint);
        }

        public static bool Preview(WorldState w, ulong id, FarmCommand command) => Evaluate(w, id, command).Allowed;
        public static string Hint(WorldState w, ulong id, FarmCommand command) => Evaluate(w, id, command).Hint;

        public static string Apply(WorldState w, ulong id, FarmCommand command)
        {
            var decision = Evaluate(w, id, command);
            if (!decision.Allowed) return decision.Hint;
            return Resolve(w, id, command, true, out _);
        }

        static string Resolve(WorldState w,ulong id,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            var p=WorldQuery.Player(w,id);
            if(p==null) return "Ожидание работника";
            if(p.Hp<=0) return "Возвращение через "+Mathf.CeilToInt(p.Respawn)+" с";
            if(cmd.Action==Verb.Voice){
                if(!p.Fan||cmd.Target is <0 or >1)return "";
                ok=true;
                if(act)p.Speaking=cmd.Target==1;
                return "";
            }
            if(p.HookedBy!=0||p.DropSpeed>0||p.Snag!=0||cmd.Action is Verb.Snag or Verb.Struggle or Verb.Jump)
                return RescueLines.LineAction(w,p,cmd,act,out ok);
            if(p.WellId!=0||cmd.Action==Verb.Winch)return WellWinch.Winch(w,p,cmd,act,out ok);
            if(p.RailSeat!=0||cmd.Action==Verb.Rail)return TrainRiders.RideTrain(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.PlantTree or Verb.ChopTree or Verb.Produce or Verb.BuildTable){
                if(p.Flying||p.Tractor||p.Seat!=0)return "Сначала встаньте на землю";
                if(cmd.Action is Verb.PlantTree or Verb.ChopTree)return Forestry.TreeAction(w,p,cmd,act,out ok);
                return Production.ProductionAction(w,p,cmd,act,out ok);
            }
            if(cmd.Action==Verb.Slide)return BenchSeats.Slide(w,p,cmd.Target,act,out ok);
            if(cmd.Action==Verb.Tune)return VehicleTuning.Tune(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.BuildPen or Verb.Stock or Verb.SellRoe or Verb.FeedRoe or Verb.DismantlePen)
                return FishBreeding.HatcheryAction(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.SelectSlot or Verb.EquipSlot)
                return PackInventory.SelectSlot(p.Pack,cmd,act,out ok);
            if(cmd.Action==Verb.PackMove)return PackInventory.MoveStack(p.Pack,cmd,act,out ok);
            if(cmd.Action==Verb.BuyIsland)return IslandPlots.BuyIsland(w,p,cmd,act,out ok);
            if(cmd.Action==Verb.Study)return Progression.Study(w,cmd.Target,cmd.Count,act,out ok);
            if(p.Tractor||cmd.Action is Verb.Tractor or Verb.Tow or Verb.Trick)return TractorActions.TractorAction(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.Flight or Verb.Sit or Verb.Skin or Verb.BuyCar or Verb.Recall or Verb.Passenger) return CrewActions.CrewAction(w,p,cmd,act,out ok);
            if(p.Seat>0) return "Сначала встаньте со скамьи";
            if(cmd.Action is Verb.Cast or Verb.Reel or Verb.Cancel or Verb.Tame or Verb.Mount) return SkyFishing.AirAction(w,p,cmd,act,out ok);
            if(p.Flying) return "Сначала приземлитесь";
            if(cmd.Action==Verb.Sell) return PackEconomy.SellSurplus(w,p.Pack,act,out ok);
            if(cmd.Action==Verb.Craft) return Craft(w,p,cmd.Tool,act,out ok);
            if(cmd.Action==Verb.Attack) return Combat.Strike(w,p,cmd,act,out ok);
            if(cmd.Action!=Verb.Use && cmd.Action!=Verb.Remove) return "Нет действия";
            if(!Farm.Finite(cmd.Point.x)||!Farm.Finite(cmd.Point.z)) return "Укажите участок";
            Site s=cmd.Target==0?null:WorldQuery.FindSite(w,cmd.Target);
            if(cmd.Target!=0 && s==null) return "Цель изменилась";
            if(cmd.Target==0)
            {
                var tile=WorldQuery.Snap(cmd.Point);
                foreach(var site in w.Sites)
                {
                    if(!Farm.Near(site.Pos,tile,.01f)) continue;
                    s=site;
                    break;
                }
            }
            if(s==null)
            {
                if(cmd.Action==Verb.Remove) return "Укажите грядку или постройку";
                if(!Farm.Near(p.Pos,WorldQuery.Snap(cmd.Point),WorldQuery.Reach)) return "Подойдите ближе";
                return Place(w,p.Pack,cmd.Tool,WorldQuery.Snap(cmd.Point),act,out ok);
            }
            if(!Farm.Near(p.Pos,s.Pos,WorldQuery.Reach)) return "Подойдите ближе";
            if(s.Kind==SiteKind.Tree)return "ЛКМ   Рубить дерево";
            if(s.Kind==SiteKind.Workbench)return Production.TableAction(w,p,s,cmd,act,out ok);
            if(cmd.Action==Verb.Remove)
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

        internal static string SendCargo(WorldState w,Worker p,bool act,out bool ok)
        {
            ok=false;
            if(w.Dispatch>0) return "Состав в пути  ·  "+Mathf.CeilToInt(w.Dispatch)+" с";
            if(w.Incursion>0) return "Платформа занята машинами";
            var bag=p.Pack;
            if(!Ready(w,bag)) return "Нужен урожай  ·  "+Order(w,bag);
            ok=true;
            int reward=Math.Max(GameRules.Current.Economy.FreightFloor+Math.Min(GameRules.Current.Economy.FreightGrowthCap,w.Orders*GameRules.Current.Economy.FreightGrowth),
                 GameRules.Current.Economy.FreightBase+Required(w,Tool.Rye)+Required(w,Tool.Beet)+GameRules.Current.Economy.MoonFreight*Required(w,Tool.Moon));
            // Winter orders include a fixed heating allowance, other seasons favour one crop.
            int season=WorldSeasons.SeasonIndex(w);
            int premium=season==0?GameRules.Current.Economy.WinterPremium:Required(w,(Tool)(season-1))/GameRules.Current.Economy.PremiumUnits;
            reward=Progression.FreightPay(w,reward+premium,act);
            if(!act) return "Сдать заказ  ·  +"+reward+" руб.";
            for(int j=0;j<3;j++)
            {
                int need=Required(w,(Tool)j);
                if(need>0)bag.TryRemove(PackInventory.Crop(j),need);
            }
            Progression.Earn(w,Discipline.Freight,GameRules.Current.Economy.FreightXP,p);
            w.Orders++;
            w.Money+=reward;
            w.Dispatch=WorldQuery.TrainDuration;
            Farm.Announce(w,"Заказ №"+w.Orders+" отправлен. Состав вернётся через "+(int)WorldQuery.TrainDuration+" с");
            return "Состав ушёл  ·  +"+reward+" руб.";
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
            return beacon?"Постройка  ·  "+Name(tool):"Бак пуст   ·   E у поливалки, чтобы налить воду";
        }

        static string Craft(WorldState w,Worker p,Tool t,bool act,out bool ok)
        {
            ok=false;
            switch(t)
            {
                case Tool.Pack:
                    return PackEconomy.ExpandPack(w,p.Pack,act,out ok);
                case Tool.Bread:
                    if(p.Hp>=GameRules.Current.Workers.Health) return "Здоровье полное";
                    if(p.Pack[ItemId.Rye]<GameRules.Current.Economy.BreadRye) return "Нужно  ·  "+Cost(t);
                    ok=true;
                    if(!act) return $"Испечь и съесть  ·  +{GameRules.Current.Economy.BreadHeal} здоровья";
                    p.Pack.TryRemove(ItemId.Rye,GameRules.Current.Economy.BreadRye);
                    p.Hp=Math.Min(GameRules.Current.Workers.Health,p.Hp+GameRules.Current.Economy.BreadHeal);
                    return "Хлеб съеден  ·  Здоровье "+p.Hp;
                case Tool.Sickle:
                    if(p.Pack[ItemId.Sickle]==0)return "Нужен серп";
                    if(p.Pack.Level(ItemId.Sickle)>=WorldQuery.MaxSickle) return "Серп улучшен до предела";
                    if(p.Pack[ItemId.Moon]<GameRules.Current.Economy.SickleMoon||p.Pack[ItemId.Iron]<GameRules.Current.Economy.SickleIron||w.Money<GameRules.Current.Economy.SicklePrice) return "Нужно  ·  "+Cost(t);
                    ok=true;
                    if(!act) return $"Улучшить серп  ·  +{GameRules.Current.Combat.SickleUpgradeDamage} урона";
                    p.Pack.TryRemove(ItemId.Moon,GameRules.Current.Economy.SickleMoon);
                    p.Pack.TryRemove(ItemId.Iron,GameRules.Current.Economy.SickleIron);
                    w.Money-=GameRules.Current.Economy.SicklePrice;
                    p.Pack.SetToolLevel(ItemId.Sickle,p.Pack.Level(ItemId.Sickle)+1);
                    return "Серп улучшен  ·  Уровень "+p.Pack.Level(ItemId.Sickle);
                case Tool.Fertilizer:
                    if(p.Pack[ItemId.Beet]<GameRules.Current.Economy.FertilizerBeet||w.Money<GameRules.Current.Economy.FertilizerPrice) return "Нужно  ·  "+Cost(t);
                    var economy=GameRules.Current.Economy;
                    ReadOnlySpan<ItemStack> cost=stackalloc ItemStack[]{new(ItemId.Beet,economy.FertilizerBeet)};
                    ReadOnlySpan<ItemStack> output=stackalloc ItemStack[]{new(ItemId.Fertilizer,economy.FertilizerYield)};
                    if(!p.Pack.CanExchange(cost,output))return "Освободите ячейку в рюкзаке";
                    ok=true;
                    if(!act) return $"Изготовить подкормку  ·  {economy.FertilizerYield}";
                    p.Pack.TryExchange(cost,output);
                    w.Money-=GameRules.Current.Economy.FertilizerPrice;
                    return $"Подкормка +{GameRules.Current.Economy.FertilizerYield}";
                default: return "Нет рецепта";
            }
        }
    }
}
