using System;
using UnityEngine;

namespace Vysota
{
    public static partial class FarmCommands
    {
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
    }
}
