using System;

namespace Vysota
{
    public static class PackEconomy
    {
        // One shared cargo space per unit. The seed box, tool belt and watering cans are separate.
        public const int MaxPack = 2;
        public static int FirstPackCost => GameRules.Current.Economy.FirstPackCost;
        public static int SecondPackCost => GameRules.Current.Economy.SecondPackCost;
        public static int PackCapacity(WorldState w) => w.PackLevel<=0 ? GameRules.Current.Economy.SmallPack : w.PackLevel==1 ? GameRules.Current.Economy.MediumPack : GameRules.Current.Economy.LargePack;
        public static int PackUsed(WorldState w) =>
            w.Wood+w.Iron+w.Harvest[0]+w.Harvest[1]+w.Harvest[2]+w.SmallFish+w.BigFish;

        static (int wood,int iron,int price,int capacity) Expansion(WorldState w) =>
            w.PackLevel==0 ? (GameRules.Current.Economy.FirstPackWood,GameRules.Current.Economy.FirstPackIron,FirstPackCost,GameRules.Current.Economy.MediumPack) : (GameRules.Current.Economy.SecondPackWood,GameRules.Current.Economy.SecondPackIron,SecondPackCost,GameRules.Current.Economy.LargePack);

        public static string PackCost(WorldState w)
        {
            if(w.PackLevel>=MaxPack) return "Рюкзак улучшен до предела";
            var part=Expansion(w);
            return $"Дерево {part.wood}  ·  Железо {part.iron}  ·  {part.price} руб.";
        }

        internal static string ExpandPack(WorldState w,bool act,out bool ok)
        {
            ok=false;
            if(w.PackLevel>=MaxPack) return PackCost(w);
            var part=Expansion(w);
            if(w.Wood<part.wood || w.Iron<part.iron || w.Money<part.price)
                return "Для расширения нужно  ·  "+PackCost(w);
            ok=true;
            if(!act) return "Расширить рюкзак до "+part.capacity+" мест";
            w.Wood-=part.wood;
            w.Iron-=part.iron;
            w.Money-=part.price;
            w.PackLevel++;
            Farm.Announce(w,"Рюкзак бригады расширен до "+PackCapacity(w)+" мест");
            return w.Notice;
        }

        // Keep one beacon's worth of materials, or the second upgrade when that costs more.
        // Even the largest contract (8+8+8) and this reserve fit in the current bag.
        static int SellStock(WorldState w,int limit,bool act)
        {
            int income=0;
            void Offer(ref int stock,int keep,int price)
            {
                int count=Math.Min(Math.Max(stock-keep,0),limit);
                limit-=count;
                income+=count*price;
                if(act) stock-=count;
            }
            Offer(ref w.Wood,w.PackLevel==1?6:4,GameRules.Current.Economy.WoodPrice);
            Offer(ref w.Harvest[0],FarmCommands.Required(w,Tool.Rye),GameRules.Current.Economy.RyePrice);
            Offer(ref w.Harvest[1],FarmCommands.Required(w,Tool.Beet),GameRules.Current.Economy.BeetPrice);
            Offer(ref w.Iron,w.PackLevel==1?4:3,GameRules.Current.Economy.IronPrice);
            Offer(ref w.Harvest[2],FarmCommands.Required(w,Tool.Moon),GameRules.Current.Economy.MoonPrice);
            Offer(ref w.SmallFish,0,GameRules.Current.Economy.SparkPrice);
            Offer(ref w.BigFish,0,GameRules.Current.Economy.WhalePrice);
            if(act) w.Money+=income;
            return income;
        }

        public static int PackSale(WorldState w) => SellStock(w,int.MaxValue,false);

        internal static string SellSurplus(WorldState w,bool act,out bool ok)
        {
            int value=SellStock(w,int.MaxValue,act);
            ok=value>0;
            if(!ok) return "Лишнего нет. Запасы на заказ и стройку отложены";
            return (act?"Излишки проданы  ·  +":"Продать излишки за ")+value+" руб.";
        }

        // Used both by old-save migration and by every shared loot source. No produce
        // required for the active train contract can be sold, even with a full bag.
        internal static int FitPack(WorldState w)
        {
            int over=PackUsed(w)-PackCapacity(w);
            return over>0?SellStock(w,over,true):0;
        }

        internal static string Overflow(int rubles) => rubles>0?"  ·  Излишки проданы за "+rubles+" руб.":"";

        public static void NormalizePack(WorldState w)
        {
            w.PackLevel=Math.Min(MaxPack,Math.Max(w.PackLevel,0));
            int paid=FitPack(w);
            PackInventory.SyncPack(w);
            if(paid>0) Farm.Announce(w,"Излишки из рюкзака проданы за "+paid+" руб.");
        }

        public static string AddCatch(WorldState w,bool big)
        {
            string name=big?"Китолёт":"Искра";
            if(PackUsed(w)>=PackCapacity(w))
            {
                int value=big?GameRules.Current.Economy.WhalePrice:GameRules.Current.Economy.SparkPrice;
                w.Money+=value;
                return name+"  ·  Рюкзак полон, улов продан за "+value+" руб.";
            }
            if(big) w.BigFish++;
            else w.SmallFish++;
            PackInventory.SyncPack(w);
            return name+"  ·  Улов в рюкзаке";
        }
    }
}
