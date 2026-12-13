using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static partial class Farm
    {
        public const float SaplingReach=4.25f, ChopReach=3.28f, ChopInterval=.63f;
        public const float TreeSeconds=102;
        public const int GroveSegments=24;
        public static readonly V MeadowBirch=new(10.61f,0,10.93f);

        // Stable species and scale need no extra per-tree network state. They are
        // functions of the plot and the planting coordinates, never of purchase order.
        public static int TreeStyle(V at)
        {
            int id=IslandAt(at);
            if(id==2||id==4||id==6)return id;
            if(id==1)return 2;
            if(id==3||id==5)return 1;
            if(Near(at,MeadowBirch,.05f)||Abs(at.x)<16.5f&&at.z>0)return 0;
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
        public static int TreeCuts(Site s)=>TreeStyle(s.Pos) is 1 or 4?4:3;
        public static bool GroveSlot(int id,int j)=>id is 2 or 4 or 6||j%4==0;

        static bool OrchardClear(WorldState w,V p,float separation)
        {
            if(PenBlocked(w,p)||InParking(p))return false;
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
                if(Near(s.Pos,p,gap))return false;
            }
            return true;
        }

        public static void SeedGrove(WorldState w,int island)
        {
            if(!Owned(w,island))return;
            // Never overwrite a player-built structure when opening a legacy map.
            foreach(var tree in w.Sites)
                if(tree.Kind==SiteKind.Tree&&IslandAt(tree.Pos)==island)return;
            foreach(var pos in GrovePositions(w.Seed,island))
            {
                if(IslandAt(pos)!=island||!OrchardClear(w,pos,2.15f))continue;
                Add(w,SiteKind.Tree,pos).Growth=1;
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
                    yield return IslandCenter(island)+new V(Sin(angle),0,Cos(angle))*(IslandRadius(island)-R(2.17f,3.57f));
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
                if(at.x>16&&at.z>=8&&at.z<18||Near(at,new V(-17.7f,0,13.8f),3.58f))continue;
                if(Abs(at.x+20)<6.32f&&Abs(at.z)<6.32f||Abs(at.x-22)<8.32f&&Abs(at.z+2)<8.32f)continue;
                if(at.z< -15&&Abs(at.x)<16.7f||Abs(at.z+24.7f)<1.41f&&Abs(at.x)<13.74f)continue;
                yield return at;
            }
        }

        static float ForestRate(WorldState w,Site s)
        {
            float season=SeasonIndex(w) switch {0=>.85f,1=>1.35f,2=>1.12f,_=>1};
            return season*(IslandAt(s.Pos)==4?1.4f:1f)*(1+.25f*Mastery(w,Discipline.Works));
        }
        public static void GrowTree(WorldState w,Site s,float dt)
        {
            if(s.Kind!=SiteKind.Tree||s.Growth>=1||!(dt>0)||!Finite(dt))return;
            s.Growth=Clamp01(s.Growth+dt*ForestRate(w,s)/TreeSeconds);
        }

        static string CheckSapling(WorldState w,Worker player,V at)
        {
            if(w.Saplings<=0)return "Саженцы кончились   •   Срубите взрослое дерево";
            if(!Finite(at.x)||!Finite(at.z)||!Finite(at.y)||Abs(at.y)>.25f)return "Выберите землю";
            int id=IslandAt(at);
            if(!Owned(w,id)||!FlatGround(at))return "Нужна своя земля";
            if(id!=IslandAt(player.Pos)||!Near(at,player.Pos,SaplingReach))return "Подойдите ближе";
            if(!Near(at,IslandCenter(id),IslandRadius(id)-2.13f))return "Слишком близко к краю";
            if(id==0)
            {
                if(at.z>14.1f&&at.z<25.3f||at.z< -16.2f&&Abs(at.x)<16.7f||
                   at.x>16&&at.z>=8&&at.z<18||Near(at,new V(-17.7f,0,13.8f),3.58f))
                    return "Оставьте проход к станции и стоянке";
                if(at.x>=4.18f&&at.x<12.82f&&at.z> -1.38f&&at.z<8.4f)return "Оставьте проход к дому";
                if(Near(at,Spawn,1.87f)||Near(at,TractorHome,2.69f)||Near(at,AirPad,3.47f))
                    return "Оставьте место для проезда";
                if(Abs(at.x+20)<5.17f&&Abs(at.z)<5.17f||Abs(at.x-22)<7.17f&&Abs(at.z+2)<7.17f)
                    return "Слишком близко к загону";
            }
            else
            {
                V d=at-IslandCenter(id);
                if(d.z>IslandRadius(id)-8.34f&&Abs(d.x)<5.3f)return "Здесь стоит постройка";
                if(Near(at,IslandBay(id),3.1f)||Near(at,IslandPad(id),4.27f)||
                   Near(at,IslandParking(id,0),3.32f)||Near(at,IslandParking(id,1),3.32f))return "Оставьте место для посадки";
            }
            foreach(var other in w.Workers)
                if(other.Pos.y<3&&Near(other.Pos,at,other.Flying?2.55f:1.04f))
                    return other==player?"Отойдите на шаг":"Здесь стоит работник";
            foreach(var car in w.Cars)if(Near(car.Pos,at,2.58f))return "Здесь стоит машина";
            if(w.Tractor!=null&&Near(at,w.Tractor.Pos,2.68f))return "Рядом трактор";
            if(!OrchardClear(w,at,1.42f))return "Нужно больше места";
            return null;
        }

        public static string TreeAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null||p.Hp<=0||p.Flying||p.Tractor||p.WellId!=0||p.RailSeat!=0||p.Seat!=0||Guided(p))
                return "Сначала встаньте на землю";
            if(cmd.Action==Verb.PlantTree)
            {
                string reason=CheckSapling(w,p,cmd.Point);
                if(reason!=null)return reason;
                var at=cmd.Point;
                at.y=0; // keep the ray's actual x and z, even between field tiles
                ok=true;
                if(!act)return "Посадить   •   "+TreeName(at);
                Add(w,SiteKind.Tree,at);
                w.Saplings--;
                return "Посажено   •   "+TreeName(at)+"   •   В запасе "+w.Saplings;
            }
            if(cmd.Action!=Verb.ChopTree)return "Выберите дерево";
            var tree=FindSite(w,cmd.Target);
            if(tree==null||tree.Kind!=SiteKind.Tree)return "Дерева уже нет";
            int island=IslandAt(tree.Pos);
            if(!Owned(w,island)||island!=IslandAt(p.Pos)||!Near(p.Pos,tree.Pos,ChopReach))return "Подойдите к дереву";
            if(tree.Growth<1)
            {
                int left=CeilToInt((1-tree.Growth)*TreeSeconds/ForestRate(w,tree));
                return TreeName(tree.Pos)+"   •   Рост "+FloorToInt(tree.Growth*100)+"%   •   ~"+left+" с";
            }
            int cuts=TreeCuts(tree);
            string progress=TreeName(tree.Pos)+"   •   "+tree.Cuts+" / "+cuts;
            if(p.AttackCd>0)return progress;
            ok=true;
            if(!act)return progress;
            p.AttackCd=ChopInterval;
            tree.Cuts++;
            if(tree.Cuts<cuts)return "";
            w.Sites.Remove(tree);
            int timber=Yield(w,true)+(cuts==4?3:2);
            w.Wood+=timber;
            w.Saplings++;
            Earn(w,Discipline.Works,6);
            int sold=FitPack(w);
            SyncPack(w);
            return "Дерево +"+timber+"   •   Саженец +1"+Overflow(sold);
        }
    }
}
