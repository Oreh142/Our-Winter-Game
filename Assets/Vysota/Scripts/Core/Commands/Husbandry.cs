using UnityEngine;

namespace Vysota
{
    public static partial class FarmCommands
    {
        static readonly string[] NameKeys={"Item.Rye","Item.Beet","Item.Moon","Item.Sprinkler","Item.Beacon","Item.Bread","Item.Sickle","Item.Fertilizer","Item.Backpack","Item.Axe","Item.WateringCan","Item.Sapling","Item.EmptyHand"};
        static readonly string[] CostKeys={
            "Craft.OneSeed", "Craft.OneSeed", "Craft.OneSeed", "Craft.UseWorkshop", "Craft.UseWorkshop",
            "Craft.DefaultBreadCost", "Craft.DefaultSickleCost", "Craft.DefaultFertilizerCost", "Craft.PackTiers"
        };
        public static string Name(Tool t) => (int)t<NameKeys.Length ? Loc.Get(NameKeys[(int)t]):"?";
        public static string Cost(Tool t) => t switch {
            Tool.Bread => Loc.Format("Craft.BreadCost", GameRules.Current.Economy.BreadRye),
            Tool.Sickle => Loc.Format("Craft.SickleCost", GameRules.Current.Economy.SickleIron, GameRules.Current.Economy.SickleMoon, GameRules.Current.Economy.SicklePrice),
            Tool.Fertilizer => Loc.Format("Craft.FertilizerCost", GameRules.Current.Economy.FertilizerBeet, GameRules.Current.Economy.FertilizerPrice),
            _ => (int)t < CostKeys.Length ? Loc.Get(CostKeys[(int)t]) : "?"
        };
        public static string Name(BeastKind k) => k switch {
            BeastKind.Mite => Loc.Get("Enemy.Mite"), BeastKind.Wisp => Loc.Get("Enemy.Wisp"),
            BeastKind.Bell => Loc.Get("Enemy.Bell"), BeastKind.Reaper => Loc.Get("Enemy.Reaper"), BeastKind.Leviathan => Loc.Get("Enemy.Leviathan"), _ => "?"
        };

        public static RpcResult Evaluate(WorldState w, ulong id, IServerCall request)
        {
            var p = w == null ? null : WorldQuery.Player(w, id);
            if (p == null) return RpcResult.Reject(Loc.Get("Worker.Waiting"));
            if (p.Hp <= 0) return RpcResult.Reject(Loc.Get("Worker.ReturnIn") + Mathf.CeilToInt(p.Respawn) + Loc.Get("Units.Seconds"));
            var mode = p.HookedBy != 0 ? Access.Hooked : p.DropSpeed > 0 ? Access.Falling :
                p.Snag != 0 ? Access.Line : p.Activity!=0 ? p.Activity : Access.Ground;
            if ((mode & request.Access) == 0) return RpcResult.Reject(mode switch
            {
                Access.Interacting => Loc.Get("Worker.FinishFirst"),
                Access.Hooked => Loc.Get("Worker.BreakFree"),
                Access.Falling => Loc.Get("Worker.WaitLanding"),
                Access.Line => Loc.Get("Worker.ReelFirst"),
                Access.Well => Loc.Get("Worker.ReleaseWinch"),
                Access.Rail => Loc.Get("Worker.LeaveTrain"),
                Access.Tractor => Loc.Get("Worker.LeaveTractor"),
                Access.Bench => Loc.Get("Worker.LeaveBench"),
                Access.Flying => Loc.Get("Worker.LandFirst"),
                _ => Loc.Get("Action.None")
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

        [ServerRpc]
        internal static RpcResult Use(RpcContext ctx, int siteId, Tool tool, Vector3 point)
        {
            bool ok;
            string message = FieldAction(ctx.World, ctx.Player, siteId, tool, point, false, !ctx.IsPreview, out ok);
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
        internal static RpcResult BuyIsland(RpcContext ctx, int island) => RpcResult.Reject(Loc.Get("Land.Closed"));

        static string FieldAction(WorldState w, Worker p, int siteId, Tool tool, Vector3 point, bool remove, bool act, out bool ok)
        {
            ok = false;
            if(!Farm.Finite(point.x)||!Farm.Finite(point.z)) return Loc.Get("Land.Select");
            Site s=siteId==0?null:WorldQuery.FindSite(w,siteId);
            if(siteId!=0 && s==null) return Loc.Get("Action.TargetChanged");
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
                if(remove) return Loc.Get("Field.SelectSite");
                if(!Farm.Near(p.Pos,WorldQuery.Snap(point),WorldQuery.Reach)) return Loc.Get("Action.MoveCloser");
                return Place(w,p.Pack,tool,WorldQuery.Snap(point),act,out ok);
            }
            if(!Farm.Near(p.Pos,s.Pos,WorldQuery.Reach)) return Loc.Get("Action.MoveCloser");
            if(w.Visibility?.Invoke(p,typeof(Site),s.Id,0,s.Pos+Vector3.up*.35f)==false)return Loc.Get("Action.Obstructed");
            if(s.Kind==SiteKind.Tree)return Loc.Get("Tree.Chop");
            if(s.Kind==SiteKind.Workbench)return Production.TableAction(w,p,s,remove,act,out ok);
            if(remove)
            {
                if(s.Kind==SiteKind.Plot)
                {
                    var refund=PackInventory.Seed((int)s.Crop);
                    if(!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(refund)}))return Loc.Get("Pack.NeedSlot");
                    ok=true;
                    if(!act) return Loc.Get("Field.RemoveCrop");
                    p.Pack.TryAdd(refund);
                    w.Sites.Remove(s);
                    return Loc.Get("Field.SeedReturned");
                }
                if(s.Kind!=SiteKind.Beacon && s.Kind!=SiteKind.Sprinkler) return Loc.Get("Field.CannotDismantle");
                var machine=s.Kind==SiteKind.Beacon?ItemId.Beacon:ItemId.Sprinkler;
                if(!p.Pack.CanExchange(default,stackalloc ItemStack[]{new(machine)}))return Loc.Get("Pack.NeedSlot");
                ok=true;
                if(!act) return Loc.Get("Field.ReturnDevice");
                p.Pack.TryAdd(machine);
                w.Sites.Remove(s);
                return Loc.Get("Field.DeviceReturned");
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
                        },act,out int sale))return Loc.Get("Pack.FreeSlot");
                        ok=true;
                        if(!act) return Loc.Get("Field.Harvest")+crop;
                        Progression.Earn(w,Discipline.Field,GameRules.Current.Cultivation.CropExperience+i,p);
                        w.Sites.Remove(s);
                        return Loc.Format("Field.Yield", crop, GameRules.Current.Cultivation.HarvestYield, GameRules.Current.Cultivation.SeedYield)+PackEconomy.Overflow(sale);
                    }
                    if(p.Pack.Held.Id==ItemId.Fertilizer)
                    {
                        float growth=GameRules.Current.Cultivation.FertilizedGrowth;
                        if(s.Growth>=growth)return Loc.Get("Field.TooLateToFeed");
                        ok=p.Pack.TryUseHeld(ItemId.Fertilizer,act);
                        if(act&&ok)s.Growth=growth;
                        return act?Loc.Get("Field.Fertilized"):Loc.Get("Field.Fertilize")+crop;
                    }
                    if(s.Watered) return crop+"  ·  "+(int)(s.Growth*100)+Loc.Get("Field.WateredPercent");
                    if(p.Pack.Held.Id!=ItemId.WateringCan)return PackInventory.Need(p.Pack,ItemId.WateringCan);
                    if(p.Water<1) return Loc.Get("Field.GetWater");
                    ok=true;
                    if(!act) return Loc.Get("Field.Water")+crop;
                    p.Water--;
                    s.Watered=true;
                    return Loc.Get("Field.Watered");
                case SiteKind.Beacon:
                    return Loc.Format("Field.BeaconRadius", Progression.BeaconRange(w));
                case SiteKind.Sprinkler:
                    if(p.Pack.Held.Id!=ItemId.WateringCan)return PackInventory.Need(p.Pack,ItemId.WateringCan);
                    return IrrigationTanks.FillTank(p,s,act,out ok);
                case SiteKind.Scrap:
                case SiteKind.Stump:
                    if(s.Cooldown>0) return Loc.Get("Field.RespawnIn")+Mathf.CeilToInt(s.Cooldown)+Loc.Get("Units.Seconds");
                    bool wood=s.Kind==SiteKind.Stump;
                    if(wood&&p.Pack.Held.Id!=ItemId.Axe)return PackInventory.Need(p.Pack,ItemId.Axe);
                    int yieldCount=Progression.Yield(w,wood);
                    if(!PackEconomy.Receive(w,p.Pack,stackalloc ItemStack[]{
                        new(wood?ItemId.Wood:ItemId.Iron,yieldCount)
                    },act,out int extra))return Loc.Get("Pack.FreeSlot");
                    ok=true;
                    if(!act) return wood?Loc.Get("Field.GatherWood"):Loc.Get("Field.GatherScrap");
                    s.Cooldown=(wood?GameRules.Current.Cultivation.StumpRegrowth:GameRules.Current.Cultivation.ScrapRegrowth)/(1+GameRules.Current.Progression.RegrowthBonus*Progression.Mastery(w,Discipline.Works));
                    Progression.Earn(w,Discipline.Works,GameRules.Current.Cultivation.CollectExperience,p);
                    return (wood?Loc.Get("Field.WoodGain"):Loc.Get("Field.IronGain"))+yieldCount+PackEconomy.Overflow(extra);

                default: return Loc.Get("Action.None");
            }
        }

        static string Place(WorldState w,IInventory bag,Tool tool,Vector3 tile,bool act,out bool ok)
        {
            ok=false;
            if(!Farm.CanPlace(w,tile)) return Loc.Get("Field.NeedOpenLand");
            if(tool<=Tool.Moon)
            {
                int i=(int)tool;
                var seed=PackInventory.Seed(i);
                if(!bag.TryUseHeld(seed,act))return PackInventory.Need(bag,seed);
                ok=true;
                if(!act) return Loc.Get("Field.Plant")+Name(tool);
                var s=Farm.Add(w,SiteKind.Plot,tile);
                s.Crop=tool;
                return Loc.Get("Field.Planted")+Name(tool);
            }
            if(tool!=Tool.Beacon && tool!=Tool.Sprinkler) return Loc.Get("Field.SelectTool");
            bool beacon=tool==Tool.Beacon;
            foreach(var p in w.Workers) if(!p.Flying && Farm.Near(tile,p.Pos,1f)) return Loc.Get("Field.Occupied");
            if(!Production.TakeMachine(bag,tool,act,out string reason))return reason;
            ok=true;
            if(!act) return Loc.Get("Field.Place")+Name(tool);
            Farm.Add(w,beacon?SiteKind.Beacon:SiteKind.Sprinkler,tile);
            return beacon?Loc.Get("Field.Built")+Name(tool):Loc.Get("Field.EmptyTank");
        }
    }
}
