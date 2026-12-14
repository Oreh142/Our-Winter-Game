using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class Forestry
    {
        public static float SaplingReach => GameRules.Current.Cultivation.SaplingReach;
        public static float ChopReach => GameRules.Current.Cultivation.ChopReach;
        public static float ChopInterval => GameRules.Current.Cultivation.ChopInterval;
        public static float TreeSeconds => GameRules.Current.Cultivation.TreeSeconds;
        public const int GroveSegments = 24;
        public static readonly V MeadowBirch=new(10.61f,0,10.93f);

        // Stable species and scale need no extra per-tree network state. They are
        // functions of the plot and the planting coordinates, never of purchase order.
        public static int TreeStyle(V at)
        {
            int id=IslandPlots.IslandAt(at);
            if(id==2||id==4||id==6)return id;
            if(id==1)return 2;
            if(id==3||id==5)return 1;
            if(Farm.Near(at,MeadowBirch,.05f)||Abs(at.x)<16.5f&&at.z>0)return 0;
            return (TreeHash(at)&3)==0?1:0;
        }
        public static int TreeHash(V at)
        {
            uint value=unchecked((uint)(RoundToInt(at.x*11)*73856093^RoundToInt(at.z*11)*19349663));
            value=unchecked((value^(value>>16))*0x45d9f3bu);
            return (int)((value^(value>>16))&0x7fffffffu);
        }
        public static string TreeName(V at)=>TreeStyle(at) switch
        {
            1=>"Ель",2=>"Рябина",4=>"Кедр",6=>"Ива",_=>"Берёза"
        };
        static bool HardTree(Site s) => TreeStyle(s.Pos) is 1 or 4;
        public static int TreeCuts(Site s)=>HardTree(s)?GameRules.Current.Cultivation.HardTreeCuts:GameRules.Current.Cultivation.TreeCuts;
        public static bool GroveSlot(int id,int j)=>id is 2 or 4 or 6||j%4==0;

        static bool OrchardClear(WorldState w,V p,float separation)
        {
            if(FishBreeding.PenBlocked(w,p)||IslandGarages.InParking(p))return false;
            foreach(var s in w.Sites)
            {
                float gap=s.Kind switch
                {
                    SiteKind.Workbench=>2.1f,
                    SiteKind.Tree=>2.52f,
                    SiteKind.Well=>3.11f,
                    SiteKind.Depot=>3.53f,
                    _=>separation
                };
                if(Farm.Near(s.Pos,p,gap))return false;
            }
            return true;
        }

        public static void SeedGrove(WorldState w,int island)
        {
            if(!IslandPlots.Owned(w,island))return;
            // Never overwrite a player-built structure when opening a legacy map.
            foreach(var tree in w.Sites)
                if(tree.Kind==SiteKind.Tree&&IslandPlots.IslandAt(tree.Pos)==island)return;
            foreach(var pos in GrovePositions(w.Seed,island))
            {
                if(IslandPlots.IslandAt(pos)!=island||!OrchardClear(w,pos,2.15f))continue;
                Farm.Add(w,SiteKind.Tree,pos).Growth=1;
            }
        }

        public static IEnumerable<V> GrovePositions(int seed,int island)
        {
            var rnd=new System.Random(unchecked(seed*107+island*2971));
            float R(float lo,float hi)=>lo+(hi-lo)*(float)rnd.NextDouble();
            if(island!=0)
            {
                for(int j=0;j<GroveSegments;j++)
                {
                    if(!GroveSlot(island,j))continue;
                    float angle=j*2*PI/GroveSegments+R(-.045f,.045f);
                    if(Abs(Sin(angle))<.36f)continue;
                    yield return IslandPlots.IslandCenter(island)+new V(Sin(angle),0,Cos(angle))*(IslandPlots.IslandRadius(island)-R(2.17f,3.57f));
                }
                yield break;
            }
            yield return MeadowBirch;
            yield return new V(-13.97f,0,6.17f);
            yield return new V(-15.72f,0,8.35f);
            yield return new V(14.02f,0,.85f);
            yield return new V(14.1f,0,12.22f);
            for(int i=0;i<118;i++)
            {
                float a=(i+R(-.41f,.41f))*2*PI/118;
                var at=new V(Sin(a),0,Cos(a))*R(21.72f,29.26f);
                if(Abs(at.z-20.7f)<4.56f||at.z>14&&Abs(at.x)<15)continue;
                if(at.x>16&&at.z>=8&&at.z<18||Farm.Near(at,new V(-17.7f,0,13.8f),3.58f))continue;
                if(Abs(at.x+20)<6.32f&&Abs(at.z)<6.32f||Abs(at.x-22)<8.32f&&Abs(at.z+2)<8.32f)continue;
                if(at.z< -15&&Abs(at.x)<16.7f||Abs(at.z+24.7f)<1.41f&&Abs(at.x)<13.74f)continue;
                yield return at;
            }
        }

        static float ForestRate(WorldState w,Site s)
        {
            float season=WorldSeasons.SeasonIndex(w) switch {0=>GameRules.Current.Cultivation.WinterTreeRate,1=>GameRules.Current.Cultivation.SpringTreeRate,2=>GameRules.Current.Cultivation.SummerTreeRate,_=>1};
            return season*(IslandPlots.IslandAt(s.Pos)==4?GameRules.Current.Cultivation.ForestTreeRate:1f)*(1+GameRules.Current.Cultivation.TreeMastery*Progression.Mastery(w,Discipline.Works));
        }
        public static void GrowTree(WorldState w,Site s,float dt)
        {
            if(s.Kind!=SiteKind.Tree||s.Growth>=1||!(dt>0)||!Farm.Finite(dt))return;
            s.Growth=Clamp01(s.Growth+dt*ForestRate(w,s)/TreeSeconds);
        }

        static string CheckSapling(WorldState w,Worker player,V at)
        {
            if(player.Pack.Held.Id!=ItemId.Sapling)return PackInventory.Need(player.Pack,ItemId.Sapling);
            if(!Farm.Finite(at.x)||!Farm.Finite(at.z)||!Farm.Finite(at.y)||Abs(at.y)>.25f)return "Выберите землю";
            int id=IslandPlots.IslandAt(at);
            if(!IslandPlots.Owned(w,id)||!CrewActions.FlatGround(at))return "Нужна своя земля";
            if(id!=IslandPlots.IslandAt(player.Pos)||!Farm.Near(at,player.Pos,SaplingReach))return "Подойдите ближе";
            if(!Farm.Near(at,IslandPlots.IslandCenter(id),IslandPlots.IslandRadius(id)-2.13f))return "Слишком близко к краю";
            if(id==0)
            {
                if(at.z>14.1f&&at.z<25.3f||at.z< -16.2f&&Abs(at.x)<16.7f||
                   at.x>16&&at.z>=8&&at.z<18||Farm.Near(at,new V(-17.7f,0,13.8f),3.58f))
                    return "Оставьте проход к станции и стоянке";
                if(at.x>=4.18f&&at.x<12.82f&&at.z> -1.38f&&at.z<8.4f)return "Оставьте проход к дому";
                if(Farm.Near(at,Farm.Spawn,1.87f)||Farm.Near(at,TractorActions.TractorHome,2.69f)||Farm.Near(at,SkyFishing.AirPad,3.47f))
                    return "Оставьте место для проезда";
                if(Abs(at.x+20)<5.17f&&Abs(at.z)<5.17f||Abs(at.x-22)<7.17f&&Abs(at.z+2)<7.17f)
                    return "Слишком близко к загону";
            }
            else
            {
                V d=at-IslandPlots.IslandCenter(id);
                if(d.z>IslandPlots.IslandRadius(id)-8.34f&&Abs(d.x)<5.3f)return "Здесь стоит постройка";
                if(Farm.Near(at,IslandPlots.IslandBay(id),3.1f)||Farm.Near(at,IslandPlots.IslandPad(id),4.27f)||
                   Farm.Near(at,IslandGarages.IslandParking(id,0),3.32f)||Farm.Near(at,IslandGarages.IslandParking(id,1),3.32f))return "Оставьте место для посадки";
            }
            foreach(var other in w.Workers)
                if(other.Pos.y<3&&Farm.Near(other.Pos,at,other.Flying?2.55f:1.04f))
                    return other==player?"Отойдите на шаг":"Здесь стоит работник";
            foreach(var car in w.Cars)if(Farm.Near(car.Pos,at,2.58f))return "Здесь стоит машина";
            if(w.Tractor!=null&&Farm.Near(at,w.Tractor.Pos,2.68f))return "Рядом трактор";
            if(!OrchardClear(w,at,1.42f))return "Нужно больше места";
            return null;
        }

        public static string TreeAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0||p.Flying||p.Tractor||p.WellId!=0||p.RailSeat!=0||p.Seat!=0||RescueLines.Guided(p))
                return "Сначала встаньте на землю";
            if(cmd.Action==Verb.PlantTree)
            {
                string reason=CheckSapling(w,p,cmd.Point);
                if(reason!=null)return reason;
                var at=cmd.Point;
                at.y=0; // keep the ray's actual x and z, even between field tiles
                ok=true;
                if(!act)return "Посадить   •   "+TreeName(at);
                Farm.Add(w,SiteKind.Tree,at);
                p.Pack.TryUseHeld(ItemId.Sapling,true);
                return "Посажено   •   "+TreeName(at)+"   •   В запасе "+p.Pack[ItemId.Sapling];
            }
            if(cmd.Action!=Verb.ChopTree)return "Выберите дерево";
            var tree=WorldQuery.FindSite(w,cmd.Target);
            if(tree==null||tree.Kind!=SiteKind.Tree)return "Дерева уже нет";
            int island=IslandPlots.IslandAt(tree.Pos);
            if(!IslandPlots.Owned(w,island)||island!=IslandPlots.IslandAt(p.Pos)||!Farm.Near(p.Pos,tree.Pos,ChopReach))return "Подойдите к дереву";
            if(tree.Growth<1)
            {
                int left=CeilToInt((1-tree.Growth)*TreeSeconds/ForestRate(w,tree));
                return TreeName(tree.Pos)+"   •   Рост "+FloorToInt(tree.Growth*100)+"%   •   ~"+left+" с";
            }
            if(p.Pack.Held.Id!=ItemId.Axe)return PackInventory.Need(p.Pack,ItemId.Axe);
            int cuts=TreeCuts(tree);
            string progress=TreeName(tree.Pos)+"   •   "+tree.Cuts+" / "+cuts;
            if(p.AttackCd>0)return progress;
            int timber=Progression.Yield(w,true)+(HardTree(tree)?GameRules.Current.Cultivation.HardTreeTimber:GameRules.Current.Cultivation.TreeTimber);
            int sold=0;
            if(tree.Cuts+1>=cuts&&!PackEconomy.Receive(w,p.Pack,stackalloc ItemStack[]{
                new(ItemId.Wood,timber),new(ItemId.Sapling,GameRules.Current.Cultivation.FelledSaplings)
            },act,out sold))return "Освободите ячейку в рюкзаке";
            ok=true;
            if(!act)return progress;
            p.AttackCd=ChopInterval;
            tree.Cuts++;
            if(tree.Cuts<cuts)return "";
            w.Sites.Remove(tree);
            Progression.Earn(w,Discipline.Works,GameRules.Current.Cultivation.TreeExperience,p);
            return "Дерево +"+timber+$"   •   Саженец +{GameRules.Current.Cultivation.FelledSaplings}"+PackEconomy.Overflow(sold);
        }
    }
}
