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
        public static readonly V MeadowBirch=new(10.61f,0,10.93f);

        public static int TreeStyle(V at)
        {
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
            1=>"Ель",_=>"Берёза"
        };
        static bool HardTree(Site s) => TreeStyle(s.Pos)==1;
        public static int TreeCuts(Site s)=>HardTree(s)?GameRules.Current.Cultivation.HardTreeCuts:GameRules.Current.Cultivation.TreeCuts;
        static bool OrchardClear(WorldState w,V p,float separation)
        {
            if(FishBreeding.PenBlocked(w,p))return false;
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

        internal static void SeedGrove(WorldState w,IEnumerable<V> positions)
        {
            foreach(var pos in positions??SimulationGrove(w.Seed))
            {
                if(IslandPlots.IslandAt(pos)!=0||!OrchardClear(w,pos,2.15f))continue;
                Farm.Add(w,SiteKind.Tree,pos).Growth=1;
            }
        }

        // Headless simulations have no scene references.
        static IEnumerable<V> SimulationGrove(int seed)
        {
            var rnd=new System.Random(unchecked(seed*107));
            float R(float lo,float hi)=>lo+(hi-lo)*(float)rnd.NextDouble();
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
            return season*(1+GameRules.Current.Cultivation.TreeMastery*Progression.Mastery(w,Discipline.Works));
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
            if(id!=0||!CrewActions.FlatGround(at))return "Нужна своя земля";
            if(id!=IslandPlots.IslandAt(player.Pos)||!Farm.Near(at,player.Pos,SaplingReach))return "Подойдите ближе";
            if(!Farm.Near(at,V.zero,IslandPlots.Radius-2.13f))return "Слишком близко к краю";
            if(at.z>14.1f&&at.z<25.3f||at.z< -16.2f&&Abs(at.x)<16.7f||
               at.x>16&&at.z>=8&&at.z<18||Farm.Near(at,new V(-17.7f,0,13.8f),3.58f))
                return "Оставьте проход к станции и стоянке";
            if(at.x>=4.18f&&at.x<12.82f&&at.z> -1.38f&&at.z<8.4f)return "Оставьте проход к дому";
            if(Farm.Near(at,Farm.Spawn,1.87f)||Farm.Near(at,TractorActions.TractorHome,2.69f)||Farm.Near(at,SkyFishing.AirPad,3.47f))
                return "Оставьте место для проезда";
            if(Abs(at.x+20)<5.17f&&Abs(at.z)<5.17f||Abs(at.x-22)<7.17f&&Abs(at.z+2)<7.17f)
                return "Слишком близко к загону";
            foreach(var other in w.Workers)
                if(other.Pos.y<3&&Farm.Near(other.Pos,at,other.Flying?2.55f:1.04f))
                    return other==player?"Отойдите на шаг":"Здесь стоит работник";
            foreach(var car in w.Cars)if(Farm.Near(car.Pos,at,2.58f))return "Здесь стоит машина";
            if(w.Tractor!=null&&Farm.Near(at,w.Tractor.Pos,2.68f))return "Рядом трактор";
            if(!OrchardClear(w,at,1.42f))return "Нужно больше места";
            return null;
        }

        [ServerRpc]
        internal static RpcResult PlantTree(RpcContext ctx, V point)
        {
            string reason = CheckSapling(ctx.World,ctx.Player,point);
            if (reason != null) return RpcResult.Reject(reason);
            point.y = 0; // Keep the ray's actual X and Z, even between field tiles.
            if (ctx.IsPreview) return RpcResult.Allow("Посадить   •   " + TreeName(point));
            Farm.Add(ctx.World,SiteKind.Tree,point);
            ctx.Player.Pack.TryUseHeld(ItemId.Sapling,true);
            return RpcResult.Success("Посажено   •   " + TreeName(point) + "   •   В запасе " + ctx.Player.Pack[ItemId.Sapling]);
        }

        internal static string Chop(WorldState w, Worker p, Site tree, bool act, out bool ok)
        {
            ok = false;
            if(tree==null||tree.Kind!=SiteKind.Tree)return "Дерева уже нет";
            int island=IslandPlots.IslandAt(tree.Pos);
            if(island!=0||island!=IslandPlots.IslandAt(p.Pos)||!Farm.Near(p.Pos,tree.Pos,ChopReach))return "Подойдите к дереву";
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

    public sealed partial class Site
    {
        [ServerRpc]
        internal RpcResult ChopTree(RpcContext ctx)
        {
            string message = Forestry.Chop(ctx.World, ctx.Player, this, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
