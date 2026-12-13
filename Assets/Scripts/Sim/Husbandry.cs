using System;
using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        static readonly string[] Names={"Рожь","Свёкла","Лунник","Поливалка","Маяк","Хлеб","Серп","Подкормка","Рюкзак"};
        static readonly string[] Costs={
            "1 семя", "1 семя", "1 семя", "Изготовить на станках", "Изготовить на станках",
            "2 ржи", "2 железа, 1 лунник, 4 руб.", "1 свёкла, 1 руб.", "Два уровня расширения"
        };
        public static string Name(Tool t) => (int)t<Names.Length ? Names[(int)t]:"?";
        public static string Cost(Tool t) => (int)t<Costs.Length ? Costs[(int)t]:"?";
        public static string Name(BeastKind k) => k switch {
            BeastKind.Mite => "Клещевик", BeastKind.Wisp => "Катушка",
            BeastKind.Bell => "Звонарь", BeastKind.Reaper => "Жнец", BeastKind.Leviathan => "Левиафан", _ => "?"
        };

        // All state comes from the farm snapshot, including the seed for repeatable contracts.
        public static int Required(WorldState w,Tool crop)
        {
            int i=(int)crop;
            if(i>2) return 0;
            if(w.Orders==0) return i==0?4:i==1?2:0;
            if(w.Orders==1) return i==1?4:2;
            uint h=unchecked((uint)(w.Seed*31+w.Orders*7919+i*9311));
            h=(h^(h>>16))*0x45d9f3bu;
            int beds=1+(int)((h^(h>>16))%(uint)Math.Min(4,2+w.Orders/3));
            return 2*beds;
        }
        public static bool Ready(WorldState w)
        {
            for(int i=0;i<3;i++) if(w.Harvest[i]<Required(w,(Tool)i)) return false;
            return true;
        }
        public static string Order(WorldState w)
        {
            string s="";
            for(int i=0;i<3;i++)
            {
                int need=Required(w,(Tool)i);
                if(need>0) s+=(s.Length>0?"  ·  ":"")+Name((Tool)i)+" "+w.Harvest[i]+"/"+need;
            }
            return s;
        }
        public static string Goal(WorldState w)
        {
            if(w.Incursion>0)
            {
                var b=Leader(w);
                if(b==null || w.Incursion<=RetreatTime) return "Дождитесь освобождения платформы";
                if(b.Intent==Intent.Windup)
                    return (b.Aim-b.Pos).sqrMagnitude>.1f?"Рывок! Шагните в сторону":"Удар! Выйдите из круга";
                return "Остановите машины или дождитесь их отхода";
            }
            if(Incoming(w)) return "Отойдите от платформы. Подготовьте маяк";
            if(w.Dispatch>0) return "Возврат состава через "+Mathf.CeilToInt(w.Dispatch)+" с";
            if(Ready(w)) return "Отнесите урожай к поезду на севере";
            bool dry=false;
            Tool missing=Tool.Rye;
            bool need=false;
            for(int i=0;i<3;i++)
            {
                int deficit=Required(w,(Tool)i)-w.Harvest[i];
                if(deficit<=0) continue;
                foreach(var s in w.Sites)
                {
                    if(s.Kind!=SiteKind.Plot || (int)s.Crop!=i) continue;
                    if(s.Growth>=1) return "Соберите урожай  ·  "+Name(s.Crop);
                    deficit-=2;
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
        public static bool Preview(WorldState w,ulong id,FarmCommand cmd)
        {
            Resolve(w,id,cmd,false,out bool allowed);
            return allowed;
        }
        public static string Hint(WorldState w,ulong id,FarmCommand cmd) => Resolve(w,id,cmd,false,out _);
        public static string Apply(WorldState w,ulong id,FarmCommand cmd){
            var result=Resolve(w,id,cmd,true,out bool ok);
            if(ok)SyncPack(w);
            return result;
        }

        static string Resolve(WorldState w,ulong id,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            var p=Player(w,id);
            if(p==null) return "Ожидание работника";
            if(p.Hp<=0) return "Возвращение через "+Mathf.CeilToInt(p.Respawn)+" с";
            if(cmd.Action==Verb.Voice){
                if(!p.Fan||cmd.Target is <0 or >1)return "";
                ok=true;
                if(act)p.Speaking=cmd.Target==1;
                return "";
            }
            if(p.HookedBy!=0||p.DropSpeed>0||p.Snag!=0||cmd.Action is Verb.Snag or Verb.Struggle or Verb.Jump)
                return LineAction(w,p,cmd,act,out ok);
            if(p.WellId!=0||cmd.Action==Verb.Winch)return Winch(w,p,cmd,act,out ok);
            if(p.RailSeat!=0||cmd.Action==Verb.Rail)return RideTrain(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.PlantTree or Verb.ChopTree or Verb.Produce or Verb.BuildTable){
                if(p.Flying||p.Tractor||p.Seat!=0)return "Сначала встаньте на землю";
                if(cmd.Action is Verb.PlantTree or Verb.ChopTree)return TreeAction(w,p,cmd,act,out ok);
                return ProductionAction(w,p,cmd,act,out ok);
            }
            if(cmd.Action==Verb.Slide)return Slide(w,p,cmd.Target,act,out ok);
            if(cmd.Action==Verb.Tune)return Tune(w,p,cmd,act,out ok);
            if(cmd.Action is Verb.BuildPen or Verb.Stock or Verb.SellRoe or Verb.FeedRoe or Verb.DismantlePen)
                return HatcheryAction(w,p,cmd,act,out ok);
            if(cmd.Action==Verb.PackMove)return MoveStack(w,p,cmd,act,out ok);
            if(cmd.Action==Verb.BuyIsland)return BuyIsland(w,p,cmd,act,out ok);
            if(cmd.Action==Verb.Study)return Study(w,cmd.Target,cmd.Count,act,out ok);
            if(p.Tractor||cmd.Action is Verb.Tractor or Verb.Tow or Verb.Trick)return TractorAction(w,p,cmd,act,out ok);
            if(cmd.Action==Verb.Flight || cmd.Action>=Verb.Sit) return CrewAction(w,p,cmd,act,out ok);
            if(p.Seat>0) return "Сначала встаньте со скамьи";
            if(cmd.Action>=Verb.Flight) return AirAction(w,p,cmd,act,out ok);
            if(p.Flying) return "Сначала приземлитесь";
            if(cmd.Action==Verb.Sell) return SellSurplus(w,act,out ok);
            if(cmd.Action==Verb.Craft) return Craft(w,p,cmd.Tool,act,out ok);
            if(cmd.Action==Verb.Attack) return Strike(w,p,cmd,act,out ok);
            if(cmd.Action!=Verb.Use && cmd.Action!=Verb.Remove) return "Нет действия";
            if(!Finite(cmd.Point.x)||!Finite(cmd.Point.z)) return "Укажите участок";
            Site s=cmd.Target==0?null:FindSite(w,cmd.Target);
            if(cmd.Target!=0 && s==null) return "Цель изменилась";
            if(cmd.Target==0)
            {
                var tile=Snap(cmd.Point);
                foreach(var site in w.Sites)
                {
                    if(!Near(site.Pos,tile,.01f)) continue;
                    s=site;
                    break;
                }
            }
            if(s==null)
            {
                if(cmd.Action==Verb.Remove) return "Укажите грядку или постройку";
                if(!Near(p.Pos,Snap(cmd.Point),Reach)) return "Подойдите ближе";
                return Place(w,cmd.Tool,Snap(cmd.Point),act,out ok);
            }
            if(!Near(p.Pos,s.Pos,Reach)) return "Подойдите ближе";
            if(s.Kind==SiteKind.Tree)return "ЛКМ   Рубить дерево";
            if(s.Kind==SiteKind.Workbench)return TableAction(w,p,s,cmd,act,out ok);
            if(cmd.Action==Verb.Remove)
            {
                if(s.Kind==SiteKind.Plot)
                {
                    ok=true;
                    if(!act) return "Убрать посев. Вернётся семя";
                    w.Seeds[(int)s.Crop]++;
                    w.Sites.Remove(s);
                    return "Семя возвращено";
                }
                if(s.Kind!=SiteKind.Beacon && s.Kind!=SiteKind.Sprinkler) return "Нельзя разобрать";
                ok=true;
                if(!act) return "Вернуть установку на склад";
                ReturnMachine(w,s.Kind);
                w.Sites.Remove(s);
                return "Установка на складе";
            }
            switch(s.Kind)
            {
                case SiteKind.Plot:
                    int i=(int)s.Crop;
                    string crop=Name(s.Crop);
                    if(s.Growth>=1)
                    {
                        ok=true;
                        if(!act) return "Собрать  ·  "+crop;
                        Earn(w,Discipline.Field,4+i);
                        w.Harvest[i]+=2;
                        w.Seeds[i]+=2;
                        w.Sites.Remove(s);
                        return crop+" +2  ·  Семена +2"+Overflow(FitPack(w));
                    }
                    if(s.Watered) return crop+"  ·  "+(int)(s.Growth*100)+"%  ·  Полито";
                    if(p.Water<1) return "Наберите воду в колодце";
                    ok=true;
                    if(!act) return "Полить  ·  "+crop;
                    p.Water--;
                    s.Watered=true;
                    return "Грядка полита";
                case SiteKind.Well:return StartWell(w,p,s,act,out ok);
                case SiteKind.Beacon:
                    return $"Маяк  ·  Радиус {BeaconRange(w):0.#} м";
                case SiteKind.Sprinkler:
                    return FillTank(p,s,act,out ok);
                case SiteKind.Scrap:
                case SiteKind.Stump:
                    if(s.Cooldown>0) return "Восстановится через "+Mathf.CeilToInt(s.Cooldown)+" с";
                    bool wood=s.Kind==SiteKind.Stump;
                    ok=true;
                    if(!act) return wood?"Собрать древесину":"Собрать лом";
                    int yieldCount=Yield(w,wood);
                    if(wood) w.Wood+=yieldCount;
                    else w.Iron+=yieldCount;
                    s.Cooldown=(wood?135f:175f)/(1+.6f*Mastery(w,Discipline.Works));
                    Earn(w,Discipline.Works,3);
                    return (wood?"Дерево +":"Железо +")+yieldCount+Overflow(FitPack(w));
                case SiteKind.Depot: return SendCargo(w,act,out ok);
                default: return "Нет действия";
            }
        }

        static string SendCargo(WorldState w,bool act,out bool ok)
        {
            ok=false;
            if(w.Dispatch>0) return "Состав в пути  ·  "+Mathf.CeilToInt(w.Dispatch)+" с";
            if(w.Incursion>0) return "Платформа занята машинами";
            if(!Ready(w)) return "Нужен урожай  ·  "+Order(w);
            ok=true;
            int reward=Math.Max(8+Math.Min(12,w.Orders*2),
                2+Required(w,Tool.Rye)+Required(w,Tool.Beet)+2*Required(w,Tool.Moon));
            // Winter orders include a fixed heating allowance, other seasons favour one crop.
            int season=SeasonIndex(w);
            int premium=season==0?2:Required(w,(Tool)(season-1))/2;
            reward=FreightPay(w,reward+premium,act);
            if(!act) return "Сдать заказ  ·  +"+reward+" руб.";
            for(int j=0;j<3;j++) w.Harvest[j]-=Required(w,(Tool)j);
            Earn(w,Discipline.Freight,16);
            w.Orders++;
            w.Money+=reward;
            w.Dispatch=TrainDuration;
            Announce(w,"Заказ №"+w.Orders+" отправлен. Состав вернётся через "+(int)TrainDuration+" с");
            return "Состав ушёл  ·  +"+reward+" руб.";
        }

        static string Place(WorldState w,Tool tool,Vector3 tile,bool act,out bool ok)
        {
            ok=false;
            if(!CanPlace(w,tile)) return "Нужна свободная земля в поле";
            if(tool<=Tool.Moon)
            {
                int i=(int)tool;
                if(w.Seeds[i]<=0) return "Дождитесь сбора семян  ·  "+Name(tool);
                ok=true;
                if(!act) return "Посадить  ·  "+Name(tool)+(w.Fertilizer>0?"  + подкормка":"");
                w.Seeds[i]--;
                var s=Add(w,SiteKind.Plot,tile);
                s.Crop=tool;
                if(w.Fertilizer>0) { w.Fertilizer--; s.Growth=.5f; }
                return "Посев  ·  "+Name(tool);
            }
            if(tool!=Tool.Beacon && tool!=Tool.Sprinkler) return "Выберите семена или постройку";
            bool beacon=tool==Tool.Beacon;
            foreach(var p in w.Workers) if(!p.Flying && Near(tile,p.Pos,1f)) return "Участок занят";
            if(!TakeMachine(w,tool,act,out string reason))return reason;
            ok=true;
            if(!act) return "Поставить  ·  "+Name(tool);
            Add(w,beacon?SiteKind.Beacon:SiteKind.Sprinkler,tile);
            return beacon?"Постройка  ·  "+Name(tool):"Бак пуст   ·   E у поливалки, чтобы налить воду";
        }

        static string Craft(WorldState w,Worker p,Tool t,bool act,out bool ok)
        {
            ok=false;
            switch(t)
            {
                case Tool.Pack:
                    return ExpandPack(w,act,out ok);
                case Tool.Bread:
                    if(p.Hp>=100) return "Здоровье полное";
                    if(w.Harvest[0]<2) return "Нужно  ·  "+Cost(t);
                    ok=true;
                    if(!act) return "Испечь и съесть  ·  +45 здоровья";
                    w.Harvest[0]-=2;
                    p.Hp=Math.Min(100,p.Hp+45);
                    return "Хлеб съеден  ·  Здоровье "+p.Hp;
                case Tool.Sickle:
                    if(w.SickleLevel>=MaxSickle) return "Серпы улучшены до предела";
                    if(w.Harvest[2]<1||w.Iron<2||w.Money<4) return "Нужно  ·  "+Cost(t);
                    ok=true;
                    if(!act) return "Улучшить серпы бригады  ·  +9 урона";
                    w.Harvest[2]--;
                    w.Iron-=2;
                    w.Money-=4;
                    w.SickleLevel++;
                    return "Серпы улучшены  ·  Уровень "+w.SickleLevel;
                case Tool.Fertilizer:
                    if(w.Harvest[1]<1||w.Money<1) return "Нужно  ·  "+Cost(t);
                    ok=true;
                    if(!act) return "Подкормить 4 следующих посева  ·  Рост вдвое быстрее";
                    w.Harvest[1]--;
                    w.Money--;
                    w.Fertilizer+=4;
                    return "Подкормка +4";
                default: return "Нет рецепта";
            }
        }
    }
}
