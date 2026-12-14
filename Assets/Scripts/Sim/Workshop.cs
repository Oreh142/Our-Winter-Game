using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Vysota
{
    [Serializable] public sealed class Workshop
    {
        public int Boards,Frames,Plates,Drives,Sprinklers,Beacons,Rank;
        public int[] Home=new int[3];
    }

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
            if (r.Product == 7 && w.Workshop.Rank >= MachineLimit) return "Максимальный уровень";
            var ingredients = new System.Collections.Generic.List<string>();
            void Ingredient(string name, int count) { if (count > 0) ingredients.Add(name + " " + count); }
            Ingredient("Дерево",r.Wood); Ingredient("Железо",r.Iron);
            Ingredient("Доски",r.Boards); Ingredient("Рама",r.Frames);
            Ingredient("Привод",r.Drives); Ingredient("Пластины",r.Plates);
            Ingredient("Лунник",r.Moon); Ingredient("Руб.",r.RankPrice * (w.Workshop.Rank + 1));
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

        // On migration prefer the free strip west of the well. If a legacy player
        // cultivated it, retain every old site and search the nearest legal tile.
        public static void EnsureTables(WorldState w)
        {
            var ws=w.Workshop??=new Workshop();
            if(ws.Home?.Length!=3)ws.Home=new int[3];
            for(int i=0;i<3;i++)
            {
                var existing=WorldQuery.FindSite(w,ws.Home[i]);
                if(existing?.Table==i+1&&PublicTable(w,existing))continue;
                V preferred=new(-12+i*3,0,0);
                V best=default;
                float distance=float.PositiveInfinity;
                for(int x=-8;x<=8;x++)for(int z=-6;z<=8;z++)
                {
                    var at=new V(x*WorldQuery.Grid,0,z*WorldQuery.Grid);
                    float d=Farm.DistanceSq(at,preferred);
                    if(d>=distance||!Farm.CanPlace(w,at)||!TableSpace(w,at))continue;
                    best=at;distance=d;
                }
                // These verges lie outside the old crop grid and parking bays.
                // Keep the same spacing even on a completely planted save.
                if(float.IsInfinity(distance))for(int k=0;k<14;k++)
                {
                    var at=k<3?new V(-13.8f,0,2.3f-k*2.3f):new V((k-8)*2.2f,0,-11.5f);
                    if(!TableSpace(w,at)||!CrewActions.FlatGround(at))continue;
                    best=at;distance=0;break;
                }
                if(!float.IsInfinity(distance))ws.Home[i]=CreateTable(w,i+1,best).Id;
            }
        }

        public static int MachineStock(WorldState w,Tool tool)=>tool==Tool.Sprinkler?w.Workshop.Sprinklers:
            tool==Tool.Beacon?w.Workshop.Beacons:0;
        public static bool TakeMachine(WorldState w,Tool tool,bool act,out string reason)
        {
            reason="";
            if(MachineStock(w,tool)<1)
            {
                reason="Сначала соберите установку   ·   Tab   Станки";
                return false;
            }
            if(act)
            {
                if(tool==Tool.Sprinkler)w.Workshop.Sprinklers--;
                else w.Workshop.Beacons--;
            }
            return true;
        }
        public static void ReturnMachine(WorldState w,SiteKind type)
        {
            if(type==SiteKind.Sprinkler)w.Workshop.Sprinklers++;
            if(type==SiteKind.Beacon)w.Workshop.Beacons++;
        }

        public static string TableAction(WorldState w,Worker p,Site table,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(!Farm.Near(table.Pos,p.Pos,WorldQuery.Reach))return "Подойдите ближе";
            if(cmd.Action==Verb.Use){ok=true;return TableName(table.Table);}
            if(cmd.Action!=Verb.Remove||PublicTable(w,table))return "Общий станок остаётся в мастерской";
            if(PackEconomy.PackUsed(w)+GameRules.Current.Production.TableWood+GameRules.Current.Production.TableIron>PackEconomy.PackCapacity(w))return $"Освободите места в рюкзаке   ·   {GameRules.Current.Production.TableWood+GameRules.Current.Production.TableIron}";
            ok=true;
            if(!act)return "Разобрать   ·   "+TableCost;
            w.Sites.Remove(table);
            w.Wood+=GameRules.Current.Production.TableWood;w.Iron+=GameRules.Current.Production.TableIron;
            return "Станок разобран   ·   "+TableCost;
        }
        public static string ProductionAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0||p.Flying||p.Tractor||p.Seat!=0||p.RailSeat!=0||p.WellId!=0)
                return "Встаньте у станка";
            if(cmd.Action==Verb.BuildTable)
            {
                if(cmd.Target<1||cmd.Target>3)return "Выберите станок";
                if(w.Wood<GameRules.Current.Production.TableWood||w.Iron<GameRules.Current.Production.TableIron)return "Нужно   ·   "+TableCost;
                V at=WorldQuery.Snap(cmd.Point);
                if(!Farm.Finite(at.x)||!Farm.Finite(at.z)||!Farm.Near(at,p.Pos,WorldQuery.Reach))return "Подойдите ближе";
                if(!Farm.CanPlace(w,at)||!TableSpace(w,at))return "Выберите свободный участок";
                ok=true;
                if(!act)return "Поставить   ·   "+TableName(cmd.Target);
                w.Wood-=GameRules.Current.Production.TableWood;w.Iron-=GameRules.Current.Production.TableIron;
                CreateTable(w,cmd.Target,at);
                return TableName(cmd.Target)+" установлен";
            }
            if(cmd.Action!=Verb.Produce)return "Нет действия";
            var table=WorldQuery.FindSite(w,cmd.Target);
            int id=cmd.Count;
            if(RecipeTable(id)==0)return "Неизвестный рецепт";
            if(table==null||table.Kind!=SiteKind.Workbench)return "Станок перенесён";
            if(table.Table!=RecipeTable(id))return "Нужен другой станок   ·   "+TableName(RecipeTable(id));
            if(!Farm.Near(p.Pos,table.Pos,WorldQuery.Reach))return "Подойдите ближе к станку";
            var a=w.Workshop;
            var recipe = Recipe(id);
            if (recipe.Product == 7 && a.Rank >= MachineLimit) return "Сеть улучшена до предела";
            int price = recipe.RankPrice * (a.Rank + 1);
            ok = w.Wood >= recipe.Wood && w.Iron >= recipe.Iron && a.Boards >= recipe.Boards &&
                 a.Frames >= recipe.Frames && a.Plates >= recipe.Plates && a.Drives >= recipe.Drives &&
                 w.Harvest[2] >= recipe.Moon && w.Money >= price;
            if (!ok) return "Нужно   ·   " + WorkCost(w,id);
            if (!act) return WorkProduct(id);
            w.Wood -= recipe.Wood;
            w.Iron -= recipe.Iron;
            w.Harvest[2] -= recipe.Moon;
            w.Money -= price;
            a.Boards -= recipe.Boards;
            a.Frames -= recipe.Frames;
            a.Plates -= recipe.Plates;
            a.Drives -= recipe.Drives;
            switch (recipe.Product)
            {
                case 1: a.Boards += recipe.Quantity; break;
                case 2: a.Frames += recipe.Quantity; break;
                case 3: a.Plates += recipe.Quantity; break;
                case 4: a.Drives += recipe.Quantity; break;
                case 5: a.Sprinklers += recipe.Quantity; break;
                case 6: a.Beacons += recipe.Quantity; break;
                case 7:
                    a.Rank += recipe.Quantity;
                    Farm.Announce(w,"Радиус всех поливалок и маяков вырос на 0,5 м");
                    break;
            }
            // Cooldown is an animation pulse. No production is in flight after
            // the command, so simultaneous users spend the remaining stock atomically.
            table.Cooldown=GameRules.Current.Production.WorkPulse;
            Progression.Earn(w,Discipline.Works,recipe.Experience);
            return recipe.Product==7?"":"Готово   ·   "+WorkProduct(id);
        }
    }
}
