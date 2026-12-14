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
            if(cmd.Action==Verb.BuyIsland)return "Продажа участков закрыта"; // Reserved wire value.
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
            if(s.Kind==SiteKind.Tree)return "Рубить дерево";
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
