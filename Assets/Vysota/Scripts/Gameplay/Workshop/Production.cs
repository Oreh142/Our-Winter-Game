using System;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class Production
    {
        public static int MachineLimit => GameRules.Current.Production.MachineLimit;
        public static string TableName(int n)=>n switch
        {
            1=>Loc.Get("Workshop.Carpentry"),2=>Loc.Get("Workshop.Metalwork"),3=>Loc.Get("Workshop.Assembly"),_=>Loc.Get("Workshop.Name")
        };
        public static WorkshopRecipe Recipe(int id) => GameRules.Current.Production.Entry(
            (uint)id < GameRules.Current.Production.Count ? id : 0);

        public static int RecipeCount => GameRules.Current.Production.Count - 1;
        public static int RecipeTable(int id) => Recipe(id).Station;
        public static string WorkProduct(int id)
        {
            var recipe = Recipe(id);
            return recipe.Quantity > 1 ? recipe.Label + "  ×" + recipe.Quantity : recipe.Label;
        }

        public static string WorkCost(WorldState w, int id)
        {
            var r = Recipe(id);
            if (r.Id == 0) return r.Label;
            if (r.Product == RecipeProduct.NetworkUpgrade && w.Workshop.Rank >= MachineLimit) return Loc.Get("Workshop.MaxLevel");
            var ingredients = new System.Collections.Generic.List<string>();
            void Ingredient(string name, int count) { if (count > 0) ingredients.Add(name + " " + count); }
            foreach (var input in GameRules.Current.Production.Cost(id))
                Ingredient(Loc.Item(input.Id),input.Count);
            Ingredient(Loc.Get("Workshop.Rubles"),r.RankPrice * (w.Workshop.Rank + 1));
            return string.Join(", ", ingredients);
        }

        static Site CreateTable(WorldState w,int type,V at)
        {
            var s=Farm.Add(w,SiteKind.Workbench,at);
            s.Table=type;
            return s;
        }
        public static bool PublicTable(WorldState w,Site s)=>s!=null&&s.Kind==SiteKind.Workbench&&
            s.Table>=1&&s.Table<=3&&w.Workshop.Home[s.Table-1]==s.Id;

        internal static void CreateHomeTables(WorldState w)
        {
            for(int i=0;i<w.Workshop.Home.Length;i++)
            {
                var at=WorldQuery.Snap(new V(-12+i*3,0,0));
                w.Workshop.Home[i]=CreateTable(w,i+1,at).Id;
            }
        }

        public static ItemId Machine(Tool tool) => tool == Tool.Sprinkler ? ItemId.Sprinkler :
            tool == Tool.Beacon ? ItemId.Beacon : ItemId.None;
        public static int MachineStock(IInventoryView bag, Tool tool) => bag[Machine(tool)];
        internal static bool TakeMachine(IInventory bag, Tool tool, bool act, out string reason)
        {
            var id=Machine(tool);
            if(bag.TryUseHeld(id,act)){reason="";return true;}
            reason = bag[id]>0 ? PackInventory.Need(bag,id) : Loc.Get("Workshop.BuildFirst");
            return false;
        }

        public static string TableAction(WorldState w,Worker p,Site table,bool remove,bool act,out bool ok)
        {
            ok=false;
            if(!Farm.Near(table.Pos,p.Pos,WorldQuery.Reach))return Loc.Get("Action.MoveCloser");
            if(!remove){ok=true;return TableName(table.Table);}
            if(PublicTable(w,table))return Loc.Get("Workshop.Permanent");
            var result=Construction.Pack(w,p,PlanTarget.Find(w,table.Id),act);
            ok=result.Allowed;
            return result.Hint;
        }

        [ServerRpc]
        internal static RpcResult BuildTable(RpcContext ctx, int tableType, V point)
        {
            if(tableType<1||tableType>3)return RpcResult.Reject(Loc.Get("Workshop.Select"));
            return Construction.Blueprint(ctx,(BuildingKind)((int)BuildingKind.WoodTable+tableType-1),
                point,0,ctx.World.Works.LayoutRevision);
        }

        internal static string ProduceAt(WorldState w, Worker p, Site table, byte recipeCode, bool act, out bool ok)
        {
            ok=false;
            int id=recipeCode;
            if(RecipeTable(id)==0)return Loc.Get("Workshop.UnknownRecipe");
            if(table==null||table.Kind!=SiteKind.Workbench)return Loc.Get("Workshop.Moved");
            if(table.Table!=RecipeTable(id))return Loc.Get("Workshop.WrongTable")+TableName(RecipeTable(id));
            if(!Farm.Near(p.Pos,table.Pos,WorldQuery.Reach))return Loc.Get("Workshop.Approach");
            var a=w.Workshop;
            var recipe = Recipe(id);
            if (recipe.Product == RecipeProduct.NetworkUpgrade && a.Rank >= MachineLimit) return Loc.Get("Workshop.MaxNetwork");
            int price = recipe.RankPrice * (a.Rank + 1);
            var costs = GameRules.Current.Production.Cost(id);
            int load = p.Pack.Load;
            foreach (var input in costs)
            {
                if (p.Pack[input.Id] < input.Count) return Loc.Get("Workshop.Requires") + WorkCost(w,id);
                load -= Items.Get(input.Id).Weight * input.Count;
            }
            if (w.Money < price) return Loc.Get("Workshop.Requires") + WorkCost(w,id);
            ReadOnlySpan<ItemStack> rewards = recipe.Product == RecipeProduct.NetworkUpgrade ? default :
                stackalloc ItemStack[] { new(recipe.Output,recipe.Quantity) };
            foreach (var output in rewards) load += Items.Get(output.Id).Weight * output.Count;
            if (load > PackEconomy.PackCapacity(p.Pack)) return Loc.Get("Workshop.NeedSpace");
            ok = act ? p.Pack.TryExchange(costs,rewards) : p.Pack.CanExchange(costs,rewards);
            if (!ok) return Loc.Get("Workshop.NoRoom");
            if (!act) return WorkProduct(id);
            w.Money -= price;
            if (recipe.Product == RecipeProduct.NetworkUpgrade)
            {
                a.Rank += recipe.Quantity;
                Farm.Announce(w,Loc.Get("Workshop.Radius"));
            }
            // Cooldown is an animation pulse. No production is in flight after
            // the command, so simultaneous users spend the remaining stock atomically.
            table.Cooldown=GameRules.Current.Production.WorkPulse;
            Progression.Earn(w,Discipline.Works,recipe.Experience,p);
            return recipe.Product==RecipeProduct.NetworkUpgrade?"":Loc.Get("Workshop.Done")+WorkProduct(id);
        }
    }

    public sealed partial class Site
    {
        [ServerRpc]
        internal RpcResult Produce(RpcContext ctx, byte recipe)
        {
            string message = Production.ProduceAt(ctx.World, ctx.Player, this, recipe, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
