using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    [Serializable] public sealed class FishPen
    {
        public int Id;
        public Vector3 Pos;
        public MountKind Kind;
    }

    [Serializable] public sealed class Hatchery
    {
        // The first companion of each species still lives in WorldState.Tamed.
        // This preserves old snapshots and avoids counting the same fish twice.
        public int Sparks,Whales,Roe,Rank;
        public float Progress;
        public List<FishPen> Pens=new();
    }

    public static partial class Farm
    {
        public const int PenPrice=100,PenWood=6,PenIron=3,PenLimit=8,PenPlaces=2;
        public const int RoePrice=5,RoeCapacity=30,BroodRanks=3;
        public const float PenReach=7.75f,PenHalf=2.7f;

        public static string PetName(MountKind kind)=>kind==MountKind.Spark?"Искра":"Китолёт";
        public static int CountPets(WorldState w,MountKind kind)=>!Tamed(w,kind)?0:
            1+(kind==MountKind.Spark?w.Nursery.Sparks:w.Nursery.Whales);
        public static int PetCapacity(WorldState w,MountKind kind)
        {
            int n=1;
            foreach(var pen in w.Nursery.Pens)if(pen.Kind==kind)n+=PenPlaces;
            return n;
        }
        public static int AtHome(WorldState w,MountKind kind)
        {
            int n=CountPets(w,kind);
            foreach(var p in w.Workers)if(Riding(p)&&p.Ride==kind)n--;
            return Max(0,n);
        }
        public static int FeedCost(WorldState w)=>4*(w.Nursery.Rank+1);
        public static float DailyRoe(WorldState w)
        {
            int home=AtHome(w,MountKind.Spark)+AtHome(w,MountKind.Whale);
            // The first full satellite pen brings the two home pens up to 5 eggs
            // per day. Keep every extra resident useful within the shared limit.
            float baseRate=home<=4?2.5f*Sqrt(home):5+2*(home-4f)/(PenPlaces*PenLimit-2);
            return Min(10,baseRate*(1+.15f*w.Nursery.Rank));
        }
        public static void HatcheryTick(WorldState w,float dt)
        {
            var h=w.Nursery??=new Hatchery();
            if(h.Roe>=RoeCapacity||dt<=0||!Finite(dt))return;
            h.Progress+=dt*DailyRoe(w)/DayLength;
            if(h.Progress<1)return;
            int n=FloorToInt(h.Progress);
            h.Roe=Min(RoeCapacity,h.Roe+n);
            h.Progress=h.Roe>=RoeCapacity?0:h.Progress-n;
        }

        static string StockFish(WorldState w,Worker p,MountKind kind,bool act,out bool ok)
        {
            ok=false;
            if(kind!=MountKind.Spark&&kind!=MountKind.Whale)return "Выберите вид рыбы";
            bool big=kind==MountKind.Whale;
            if(CountPets(w,kind)>=PetCapacity(w,kind))return "Не хватает мест   ·   B   Построить загон";
            if((big?w.BigFish:w.SmallFish)<=0)return "Сначала поймайте рыбу   ·   "+PetName(kind);
            ok=true;
            if(!act)return "Приручить   ·   "+PetName(kind);
            if(big)w.BigFish--;else w.SmallFish--;
            if(Tamed(w,kind))
            {
                if(big)w.Nursery.Whales++;else w.Nursery.Sparks++;
            }
            else w.Tamed|=(byte)kind;
            p.Ride=kind;
            Announce(w,"Новый спутник   ·   "+PetName(kind)+"   "+CountPets(w,kind)+" / "+PetCapacity(w,kind));
            return "";
        }

        static bool PenSquare(Vector3 a,Vector3 b,float half)=>Abs(a.x-b.x)<half&&Abs(a.z-b.z)<half;
        public static bool PenBlocked(WorldState w,Vector3 at)
        {
            if(w.Nursery==null)return false;
            foreach(var pen in w.Nursery.Pens)if(PenSquare(pen.Pos,at,PenHalf+.91f))return true;
            return false;
        }
        public static FishPen ClosestPen(WorldState w,Worker p)
        {
            FishPen nearest=null;
            float best=PenReach*PenReach;
            foreach(var pen in w.Nursery.Pens)
            {
                float d=DistanceSq(pen.Pos,p.Pos);
                if(d>best)continue;
                nearest=pen;best=d;
            }
            return nearest;
        }
        public static bool PenAffordable(WorldState w)=>w.Money>=PenPrice&&w.Wood>=PenWood&&w.Iron>=PenIron;
        static string PenSite(WorldState w,Worker p,Vector3 center)
        {
            int island=IslandAt(center);
            if(!Owned(w,island))return "Нужна своя земля";
            if(!Near(p.Pos,center,PenReach))return "Подойдите ближе";
            Vector3 pad=IslandPad(island);
            if(PenSquare(center,pad,PenHalf+2.65f))return "Оставьте свободной площадку H";
            if(island>0)for(int n=0;n<2;n++)
                if(PenSquare(center,IslandParking(island,n),PenHalf+2.65f))return "Здесь стоянка машин";
            if(PenSquare(center,w.Tractor.Pos,PenHalf+2.2f))return "Уберите трактор";
            foreach(var car in w.Cars)
                if(PenSquare(center,car.Pos,PenHalf+2.45f))return "Уберите машину";
            foreach(var worker in w.Workers)
                if(worker.Pos.y<3.4f&&PenSquare(center,worker.Pos,PenHalf+.59f))
                    return worker==p?"Отойдите на пару шагов":"На участке стоит работник";
            // The pen occupies a whole 5x5 footprint on the shared 1.5 m grid.
            // Check every tile so wells, plots, machine pads and trees stay accessible.
            for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++)
                if(!CanPlace(w,center+new Vector3(x*Grid,0,z*Grid)))return "Нужен свободный участок 6 × 6 м";
            return null;
        }
        public static string HatcheryAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            var h=w.Nursery;
            if(p==null||p.Hp<=0||p.Flying||p.Tractor||p.Seat!=0||p.RailSeat!=0||p.WellId!=0)
                return "Сначала вернитесь на землю";
            switch(cmd.Action)
            {
                case Verb.Stock:
                    if(cmd.Target!=1&&cmd.Target!=2)return "Выберите вид рыбы";
                    return StockFish(w,p,(MountKind)cmd.Target,act,out ok);
                case Verb.BuildPen:
                    if(cmd.Target!=1&&cmd.Target!=2)return "Выберите вид рыбы";
                    if(!Grounded(p)||!Finite(cmd.Point.x)||!Finite(cmd.Point.z))return "Выберите участок на земле";
                    if(h.Pens.Count>=PenLimit)return "Все загоны построены";
                    if(!PenAffordable(w))return "Нужно 100 руб., 6 дерева и 3 железа";
                    var at=Snap(cmd.Point);
                    var issue=PenSite(w,p,at);
                    if(issue!=null)return issue;
                    ok=true;
                    if(!act)return "Поставить загон   ·   "+PetName((MountKind)cmd.Target);
                    w.Wood-=PenWood;w.Iron-=PenIron;w.Money-=PenPrice;
                    h.Pens.Add(new FishPen{Id=++w.NextId,Kind=(MountKind)cmd.Target,Pos=at});
                    Announce(w,"Новый загон   ·   "+PetName((MountKind)cmd.Target)+"   +2 места");
                    return "";
                case Verb.DismantlePen:
                    var pen=ClosestPen(w,p);
                    if(pen==null||pen.Id!=cmd.Target)return "Подойдите к своему загону";
                    if(PetCapacity(w,pen.Kind)-PenPlaces<CountPets(w,pen.Kind))
                        return "Загон занят. Рыбам нужно другое место";
                    ok=true;
                    if(!act)return "Разобрать загон   ·   +50 руб.";
                    h.Pens.Remove(pen);w.Money+=PenPrice/2;
                    return "Загон разобран   ·   +50 руб.";
                case Verb.SellRoe:
                    if(h.Roe<1)return "Пока нет икры";
                    int earned=h.Roe*RoePrice;
                    ok=true;
                    if(act){w.Money+=earned;h.Roe=0;}
                    return (act?"Икра продана":"Продать икру")+"   ·   +"+earned+" руб.";
                case Verb.FeedRoe:
                    if(h.Rank>=BroodRanks)return "Питомник полностью улучшен";
                    int cost=FeedCost(w);
                    if(h.Roe<cost)return "Нужно икры   ·   "+cost;
                    ok=true;
                    if(!act)return "Улучшить питомник   ·   "+cost+" икры";
                    h.Roe-=cost;h.Rank++;
                    Announce(w,"Питомник   ·   уровень "+h.Rank+"   ·   +15% к выходу икры");
                    return "";
                default:return "Нет действия";
            }
        }
    }
}
