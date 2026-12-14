using System;

namespace Vysota
{
    public static partial class FarmCommands
    {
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
