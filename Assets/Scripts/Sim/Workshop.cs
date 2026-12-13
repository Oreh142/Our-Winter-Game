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

    public static partial class Farm
    {
        public const int MachineLimit=3;
        public static string TableName(int n)=>n switch
        {
            1=>"Столярный стол",2=>"Слесарный стол",3=>"Сборочный стол",_=>"Мастерская"
        };
        public static int RecipeTable(int id)=>id switch{1 or 2=>1,3 or 4=>2,5 or 6 or 7=>3,_=>0};
        public static string WorkProduct(int id)=>id switch
        {
            1=>"Доски  ×2",2=>"Рама",3=>"Пластины  ×2",4=>"Привод",5=>"Поливалка",6=>"Маяк",
            7=>"Усиление сети",_=>"Нет рецепта"
        };
        static int NetworkCost(WorldState w)=>12*(w.Workshop.Rank+1);
        public static string WorkCost(WorldState w,int id)=>id switch
        {
            1=>"Дерево 1",2=>"Доски 4",3=>"Железо 1",4=>"Доски 2  ·  Пластины 2",
            5=>"Рама 1  ·  Привод 1",6=>"Рама 1  ·  Приводы 2  ·  Пластины 2",
            7=>w.Workshop.Rank>=MachineLimit?"Максимальный уровень":
                "Рама + привод + лунник + "+NetworkCost(w)+" руб.",
            _=>"Нет рецепта"
        };

        static bool TableSpace(WorldState w,V at)
        {
            if(PenBlocked(w,at)||Near(w.Tractor.Pos,at,2.25f))return false;
            foreach(var car in w.Cars)if(Near(at,car.Pos,2.6f))return false;
            foreach(var p in w.Workers)if(p.Pos.y<2.2f&&Near(p.Pos,at,1.18f))return false;
            foreach(var s in w.Sites)if(Near(s.Pos,at,s.Kind==SiteKind.Tree?2f:1.39f))return false;
            return true;
        }
        static Site CreateTable(WorldState w,int type,V at)
        {
            var s=Add(w,SiteKind.Workbench,at);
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
                var existing=FindSite(w,ws.Home[i]);
                if(existing?.Table==i+1&&PublicTable(w,existing))continue;
                V preferred=new(-12+i*3,0,0);
                V best=default;
                float distance=float.PositiveInfinity;
                for(int x=-8;x<=8;x++)for(int z=-6;z<=8;z++)
                {
                    var at=new V(x*Grid,0,z*Grid);
                    float d=DistanceSq(at,preferred);
                    if(d>=distance||!CanPlace(w,at)||!TableSpace(w,at))continue;
                    best=at;distance=d;
                }
                // These verges lie outside the old crop grid and parking bays.
                // Keep the same spacing even on a completely planted save.
                if(float.IsInfinity(distance))for(int k=0;k<14;k++)
                {
                    var at=k<3?new V(-13.8f,0,2.3f-k*2.3f):new V((k-8)*2.2f,0,-11.5f);
                    if(!TableSpace(w,at)||!FlatGround(at))continue;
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
            if(!Near(table.Pos,p.Pos,Reach))return "Подойдите ближе";
            if(cmd.Action==Verb.Use){ok=true;return TableName(table.Table);}
            if(cmd.Action!=Verb.Remove||PublicTable(w,table))return "Общий станок остаётся в мастерской";
            if(PackUsed(w)+3>PackCapacity(w))return "Освободите 3 места в рюкзаке";
            ok=true;
            if(!act)return "Разобрать   ·   2 дерева и 1 железо";
            w.Sites.Remove(table);
            w.Wood+=2;w.Iron++;
            return "Станок разобран   ·   Дерево +2   ·   Железо +1";
        }
        public static string ProductionAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0||p.Flying||p.Tractor||p.Seat!=0||p.RailSeat!=0||p.WellId!=0)
                return "Встаньте у станка";
            if(cmd.Action==Verb.BuildTable)
            {
                if(cmd.Target<1||cmd.Target>3)return "Выберите станок";
                if(w.Wood<2||w.Iron<1)return "Нужно 2 дерева и 1 железо";
                V at=Snap(cmd.Point);
                if(!Finite(at.x)||!Finite(at.z)||!Near(at,p.Pos,Reach))return "Подойдите ближе";
                if(!CanPlace(w,at)||!TableSpace(w,at))return "Выберите свободный участок";
                ok=true;
                if(!act)return "Поставить   ·   "+TableName(cmd.Target);
                w.Wood-=2;w.Iron--;
                CreateTable(w,cmd.Target,at);
                return TableName(cmd.Target)+" установлен";
            }
            if(cmd.Action!=Verb.Produce)return "Нет действия";
            var table=FindSite(w,cmd.Target);
            int id=cmd.Count;
            if(RecipeTable(id)==0)return "Неизвестный рецепт";
            if(table==null||table.Kind!=SiteKind.Workbench)return "Станок перенесён";
            if(table.Table!=RecipeTable(id))return "Нужен другой станок   ·   "+TableName(RecipeTable(id));
            if(!Near(p.Pos,table.Pos,Reach))return "Подойдите ближе к станку";
            var a=w.Workshop;
            if(id==7&&a.Rank>=MachineLimit)return "Сеть улучшена до предела";
            ok=id switch
            {
                1=>w.Wood>=1,2=>a.Boards>=4,3=>w.Iron>=1,4=>a.Plates>=2&&a.Boards>=2,
                5=>a.Frames>=1&&a.Drives>=1,
                6=>a.Frames>=1&&a.Drives>=2&&a.Plates>=2,
                7=>a.Frames>=1&&a.Drives>=1&&w.Harvest[2]>=1&&w.Money>=NetworkCost(w),
                _=>false
            };
            if(!ok)return "Нужно   ·   "+WorkCost(w,id);
            if(!act)return WorkProduct(id);
            switch(id)
            {
                case 1:w.Wood--;a.Boards+=2;break;
                case 2:a.Boards-=4;a.Frames++;break;
                case 3:w.Iron--;a.Plates+=2;break;
                case 4:a.Plates-=2;a.Boards-=2;a.Drives++;break;
                case 5:a.Frames--;a.Drives--;a.Sprinklers++;break;
                case 6:a.Frames--;a.Drives-=2;a.Plates-=2;a.Beacons++;break;
                case 7:
                    a.Frames--;a.Drives--;w.Harvest[2]--;w.Money-=NetworkCost(w);a.Rank++;
                    Announce(w,"Радиус всех поливалок и маяков вырос на 0,5 м");
                    break;
            }
            // Cooldown is an animation pulse. No production is in flight after
            // the command, so simultaneous users spend the remaining stock atomically.
            table.Cooldown=.82f;
            Earn(w,Discipline.Works,id<=4?1:id<=6?6:12);
            return id==7?"":"Готово   ·   "+WorkProduct(id);
        }
    }
}
