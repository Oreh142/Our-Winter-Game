using System;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static class Production
    {
        public static string TableCost => $"Дерево {GameRules.Current.Production.TableWood}   ·   Железо {GameRules.Current.Production.TableIron}";
        public static int MachineLimit => GameRules.Current.Production.MachineLimit;
        public static string TableName(int n)=>n switch
        {
            1=>"Столярный стол",2=>"Слесарный стол",3=>"Сборочный стол",_=>"Мастерская"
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
            if (r.Product == RecipeProduct.NetworkUpgrade && w.Workshop.Rank >= MachineLimit) return "Максимальный уровень";
            var ingredients = new System.Collections.Generic.List<string>();
            void Ingredient(string name, int count) { if (count > 0) ingredients.Add(name + " " + count); }
            foreach (var input in GameRules.Current.Production.Cost(id))
                Ingredient(Items.Get(input.Id).Name,input.Count);
            Ingredient("Руб.",r.RankPrice * (w.Workshop.Rank + 1));
            return string.Join("  ·  ", ingredients);
        }

        static bool TableSpace(WorldState w,V at)
        {
            if(FishBreeding.PenBlocked(w,at)||Farm.Near(w.Tractor.Pos,at,2.25f))return false;
            foreach(var car in w.Cars)if(Farm.Near(at,car.Pos,2.6f))return false;
            foreach(var p in w.Workers)if(p.Pos.y<2.2f&&Farm.Near(p.Pos,at,1.18f))return false;
            foreach(var s in w.Sites)if(Farm.Near(s.Pos,at,s.Kind==SiteKind.Tree?2f:1.39f))return false;
            return true;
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
            reason = bag[id]>0 ? PackInventory.Need(bag,id) : "Сначала соберите установку   ·   Рюкзак → Станки";
            return false;
        }

        public static string TableAction(WorldState w,Worker p,Site table,bool remove,bool act,out bool ok)
        {
            ok=false;
            if(!Farm.Near(table.Pos,p.Pos,WorldQuery.Reach))return "Подойдите ближе";
            if(!remove){ok=true;return TableName(table.Table);}
            if(PublicTable(w,table))return "Общий станок остаётся в мастерской";
            if(p.Pack.Load+GameRules.Current.Production.TableWood+GameRules.Current.Production.TableIron>PackEconomy.PackCapacity(p.Pack))return $"Освободите места в рюкзаке   ·   {GameRules.Current.Production.TableWood+GameRules.Current.Production.TableIron}";
            ReadOnlySpan<ItemStack> refund=stackalloc ItemStack[]{
                new(ItemId.Wood,GameRules.Current.Production.TableWood),new(ItemId.Iron,GameRules.Current.Production.TableIron)
            };
            ok=act?p.Pack.TryExchange(default,refund):p.Pack.CanExchange(default,refund);
            if(!ok)return "Освободите ячейку в рюкзаке";
            if(!act)return "Разобрать   ·   "+TableCost;
            w.Sites.Remove(table);
            return "Станок разобран   ·   "+TableCost;
        }

        [ServerRpc]
        internal static RpcResult BuildTable(RpcContext ctx, int tableType, V point)
        {
            var w=ctx.World;
            var p=ctx.Player;
            var cost=GameRules.Current.Production;
            if (tableType<1 || tableType>3) return RpcResult.Reject("Выберите станок");
            if (p.Pack[ItemId.Wood]<cost.TableWood || p.Pack[ItemId.Iron]<cost.TableIron)
                return RpcResult.Reject("Нужно   ·   "+TableCost);
            V at=WorldQuery.Snap(point);
            if (!Farm.Finite(at.x) || !Farm.Finite(at.z) || !Farm.Near(at,p.Pos,WorldQuery.Reach))
                return RpcResult.Reject("Подойдите ближе");
            if (!Farm.CanPlace(w,at) || !TableSpace(w,at)) return RpcResult.Reject("Выберите свободный участок");
            if (ctx.IsPreview) return RpcResult.Allow("Поставить   ·   "+TableName(tableType));
            p.Pack.TryRemove(ItemId.Wood,cost.TableWood);
            p.Pack.TryRemove(ItemId.Iron,cost.TableIron);
            CreateTable(w,tableType,at);
            return RpcResult.Success(TableName(tableType)+" установлен");
        }

        internal static string ProduceAt(WorldState w, Worker p, Site table, byte recipeCode, bool act, out bool ok)
        {
            ok=false;
            int id=recipeCode;
            if(RecipeTable(id)==0)return "Неизвестный рецепт";
            if(table==null||table.Kind!=SiteKind.Workbench)return "Станок перенесён";
            if(table.Table!=RecipeTable(id))return "Нужен другой станок   ·   "+TableName(RecipeTable(id));
            if(!Farm.Near(p.Pos,table.Pos,WorldQuery.Reach))return "Подойдите ближе к станку";
            var a=w.Workshop;
            var recipe = Recipe(id);
            if (recipe.Product == RecipeProduct.NetworkUpgrade && a.Rank >= MachineLimit) return "Сеть улучшена до предела";
            int price = recipe.RankPrice * (a.Rank + 1);
            var costs = GameRules.Current.Production.Cost(id);
            int load = p.Pack.Load;
            foreach (var input in costs)
            {
                if (p.Pack[input.Id] < input.Count) return "Нужно   ·   " + WorkCost(w,id);
                load -= Items.Get(input.Id).Weight * input.Count;
            }
            if (w.Money < price) return "Нужно   ·   " + WorkCost(w,id);
            ReadOnlySpan<ItemStack> rewards = recipe.Product == RecipeProduct.NetworkUpgrade ? default :
                stackalloc ItemStack[] { new(recipe.Output,recipe.Quantity) };
            foreach (var output in rewards) load += Items.Get(output.Id).Weight * output.Count;
            if (load > PackEconomy.PackCapacity(p.Pack)) return "Освободите место в рюкзаке";
            ok = act ? p.Pack.TryExchange(costs,rewards) : p.Pack.CanExchange(costs,rewards);
            if (!ok) return "Результат не помещается в рюкзак";
            if (!act) return WorkProduct(id);
            w.Money -= price;
            if (recipe.Product == RecipeProduct.NetworkUpgrade)
            {
                a.Rank += recipe.Quantity;
                Farm.Announce(w,"Радиус всех поливалок и маяков вырос на 0,5 м");
            }
            // Cooldown is an animation pulse. No production is in flight after
            // the command, so simultaneous users spend the remaining stock atomically.
            table.Cooldown=GameRules.Current.Production.WorkPulse;
            Progression.Earn(w,Discipline.Works,recipe.Experience,p);
            return recipe.Product==RecipeProduct.NetworkUpgrade?"":"Готово   ·   "+WorkProduct(id);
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
