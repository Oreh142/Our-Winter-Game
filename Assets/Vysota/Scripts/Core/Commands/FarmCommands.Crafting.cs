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
                    if(p.Hp>=GameRules.Current.Workers.Health) return Loc.Get("Craft.FullHealth");
                    if(p.Pack[ItemId.Rye]<GameRules.Current.Economy.BreadRye) return Loc.Get("Craft.Requires")+Cost(t);
                    ok=true;
                    if(!act) return Loc.Format("Craft.Bake", GameRules.Current.Economy.BreadHeal);
                    p.Pack.TryRemove(ItemId.Rye,GameRules.Current.Economy.BreadRye);
                    p.Hp=Math.Min(GameRules.Current.Workers.Health,p.Hp+GameRules.Current.Economy.BreadHeal);
                    return Loc.Get("Craft.AteBread")+p.Hp;
                case Tool.Sickle:
                    if(p.Pack[ItemId.Sickle]==0)return Loc.Get("Craft.NeedSickle");
                    if(p.Pack.Level(ItemId.Sickle)>=WorldQuery.MaxSickle) return Loc.Get("Craft.SickleMax");
                    if(p.Pack[ItemId.Moon]<GameRules.Current.Economy.SickleMoon||p.Pack[ItemId.Iron]<GameRules.Current.Economy.SickleIron||w.Money<GameRules.Current.Economy.SicklePrice) return Loc.Get("Craft.Requires")+Cost(t);
                    ok=true;
                    if(!act) return Loc.Format("Craft.UpgradeSickle", GameRules.Current.Combat.SickleUpgradeDamage);
                    p.Pack.TryRemove(ItemId.Moon,GameRules.Current.Economy.SickleMoon);
                    p.Pack.TryRemove(ItemId.Iron,GameRules.Current.Economy.SickleIron);
                    w.Money-=GameRules.Current.Economy.SicklePrice;
                    p.Pack.SetToolLevel(ItemId.Sickle,p.Pack.Level(ItemId.Sickle)+1);
                    return Loc.Get("Craft.SickleLevel")+p.Pack.Level(ItemId.Sickle);
                case Tool.Fertilizer:
                    if(p.Pack[ItemId.Beet]<GameRules.Current.Economy.FertilizerBeet||w.Money<GameRules.Current.Economy.FertilizerPrice) return Loc.Get("Craft.Requires")+Cost(t);
                    var economy=GameRules.Current.Economy;
                    ReadOnlySpan<ItemStack> cost=stackalloc ItemStack[]{new(ItemId.Beet,economy.FertilizerBeet)};
                    ReadOnlySpan<ItemStack> output=stackalloc ItemStack[]{new(ItemId.Fertilizer,economy.FertilizerYield)};
                    if(!p.Pack.CanExchange(cost,output))return Loc.Get("Pack.FreeSlot");
                    ok=true;
                    if(!act) return Loc.Format("Craft.Fertilizer", economy.FertilizerYield);
                    p.Pack.TryExchange(cost,output);
                    w.Money-=GameRules.Current.Economy.FertilizerPrice;
                    return Loc.Format("Craft.FertilizerMade", GameRules.Current.Economy.FertilizerYield);
                default: return Loc.Get("Craft.NoRecipe");
            }
        }
    }
}
