using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    [Serializable]
    public sealed class TractorState
    {
        public Vector3 Pos=Farm.TractorHome;
        public float Yaw=180, ComboTime;
        public int TowCar, Score, Combo, Best, Multiplier=1, Links, Progress;
        public string Trick="";
    }

    public enum TractorTrick : byte { None, Drift, DriftSwitch, Hop, Spin, Flip, Corkscrew, DoubleSpin, Bump }

    public static partial class Farm
    {
        public static readonly Vector3 TractorHome=new(5.5f,0,-5);
        public const float TractorReach=3.45f, ComboWindow=3.5f;

        public static Worker TractorDriver(WorldState w)
        {
            foreach(var p in w.Workers) if(p.Tractor) return p;
            return null;
        }

        // At takeoff the machine trails behind the car. Above roof height the
        // strop shortens horizontally until the load hangs beneath the chassis.
        public static Vector3 TractorLoad(Vector3 car,float yaw)
        {
            float angle=yaw*Deg2Rad;
            float trail=Lerp(4.78f,.53f,SmoothStep(0,1,InverseLerp(2.45f,5.35f,car.y)));
            return new Vector3(car.x-trail*Sin(angle),Max(0,car.y-5.48f),car.z-trail*Cos(angle));
        }

        static bool ClearLanding(WorldState w,Vector3 at,int island,int car)
        {
            if(IslandAt(at)!=island || !FlatGround(at) || PenBlocked(w,at) || InParking(at)) return false;
            foreach(var site in w.Sites)
            {
                if(site.Kind==SiteKind.Plot) continue;
                if(Near(at,site.Pos,site.Kind==SiteKind.Depot?3.75f:2.15f)) return false;
            }
            for(int i=0;i<w.Cars.Count;i++)
            {
                var live=Driver(w,i+1);
                var here=live?.Pos??w.Cars[i].Pos;
                if(i+1==car && here.y>3.7f) continue;
                if(Abs(here.y)<3.7f && Near(at,here,4.23f)) return false;
            }
            if(island==0)
            {
                if(Abs(at.x+20)<5.8f&&Abs(at.z)<5.8f || Abs(at.x-22)<7.8f&&Abs(at.z+2)<7.8f) return false;
                if(Near(at,Bench(1),2.9f)||Near(at,Bench(2),2.9f)) return false;
            }
            return true;
        }

        // The pilot supplies a collision-tested landing point. Host simulation
        // and autopilot can also choose a clear place without any loaded scene.
        public static bool TractorLanding(WorldState w,int slot,Vector3 car,float yaw,out Vector3 at)
        {
            at=GroundPoint(TractorLoad(car,yaw));
            int island=IslandAt(car);
            if(island<0 || !Owned(w,island)) return false;
            if(ClearLanding(w,at,island,slot)) return true;
            for(int i=0;i<12;i++)
            {
                float angle=(yaw+(i%2==0?i:-i)*15f)*Deg2Rad;
                at=new Vector3(car.x-Sin(angle)*4.78f,0,car.z-Cos(angle)*4.78f);
                if(ClearLanding(w,at,island,slot)) return true;
            }
            return false;
        }

        public static void UnloadTractor(WorldState w,int slot)
        {
            var t=w.Tractor;
            if(t==null || t.TowCar==0 || t.TowCar!=slot) return;
            var car=slot>0&&slot<=w.Cars.Count?w.Cars[slot-1]:null;
            int island=car==null?-1:IslandAt(car.Pos);
            if(car!=null && TractorLanding(w,slot,car.Pos,car.Yaw,out var at)) t.Pos=at;
            else t.Pos=island>0&&Owned(w,island)?IslandBay(island):TractorHome;
            t.Yaw=car?.Yaw??180;
            t.TowCar=0;
        }

        static void FinishTricks(WorldState w)
        {
            var t=w.Tractor;
            if(t.Combo>0)
            {
                t.Best=Max(t.Combo,t.Best);
                t.Score=(int)Math.Min(2000000000L,(long)t.Score+t.Combo);
                Earn(w,Discipline.Stunts,Clamp((t.Progress+5)/10,1,20));
            }
            t.Progress=t.Combo=t.Links=0;
            t.Trick="";
            t.Multiplier=1;
            t.ComboTime=0;
        }

        static void AddTrick(WorldState w,TractorTrick stunt)
        {
            var t=w.Tractor;
            if(stunt==TractorTrick.Bump){FinishTricks(w);return;}
            var (label,points,weight)=stunt switch {
                TractorTrick.Drift=>("Дрифт",55,4),
                TractorTrick.DriftSwitch=>("Перекладка",135,7),
                TractorTrick.Hop=>("Прыжок",120,10),
                TractorTrick.Spin=>("Винт 360°",350,18),
                TractorTrick.Flip=>("Сальто",460,21),
                TractorTrick.Corkscrew=>("Сальто + 360°",830,29),
                _=>("Двойной винт 720°",980,34)
            };
            // Long unbroken runs pay progression in sections without breaking
            // the score multiplier. Short combos cash out on exit or timeout.
            if(t.Progress>=196)
            {
                Earn(w,Discipline.Stunts,20);
                t.Progress-=196;
            }
            t.Progress+=weight;
            t.Trick=label;
            t.Links+=stunt==TractorTrick.Drift?1:2;
            t.Multiplier=Min(5,1+(t.Links-1)/4);
            t.Combo=Min(100000000,t.Combo+RoundToInt(points*t.Multiplier*TractorBoost(w)));
            t.ComboTime=TrickTime(w);
        }

        public static void ParkTractor(WorldState w,Worker p)
        {
            if(p==null || !p.Tractor) return;
            var t=w.Tractor??=new TractorState();
            if(FlatGround(p.Pos) && Owned(w,IslandAt(p.Pos)))
            {
                t.Pos=GroundPoint(p.Pos);
                t.Yaw=p.Yaw;
            }
            else { t.Pos=TractorHome; t.Yaw=180; }
            t.TowCar=0;
            p.Tractor=false;
            p.Pitch=0;
            p.Pos=SideExit(t.Pos,t.Yaw,false);
            p.HurtCd=Max(1.5f,p.HurtCd);
            FinishTricks(w);
        }

        static string TractorTow(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            var t=w.Tractor;
            if(!p.Flying || p.Passenger || p.Car<=0 || p.Car>w.Cars.Count || p.Ride!=MountKind.Car)
                return "Нужен водитель Жигулей";
            if(t.TowCar==0)
            {
                if(TractorDriver(w)!=null) return "Трактор занят";
                if(!Near(t.Pos,p.Pos,7.5f) || p.Pos.y<-.1f || p.Pos.y>10) return "Подлетите ближе к трактору";
                ok=true;
                if(!act) return "T   Подцепить трактор";
                t.TowCar=p.Car;
                t.Pos=TractorLoad(p.Pos,p.Yaw);
                t.Yaw=p.Yaw;
                return "Стропы закреплены";
            }
            if(t.TowCar!=p.Car) return "Трактор уже на стропах";
            int island=IslandAt(p.Pos);
            if(island<0 || !Owned(w,island)) return "Доставьте трактор на свой участок";
            if(p.Pos.y<-.1f || p.Pos.y>8) return "Для разгрузки опуститесь ниже 8 м";
            if(!TractorLanding(w,p.Car,p.Pos,p.Yaw,out var at)) return "Найдите свободную площадку";
            if(cmd.Point!=Vector3.zero && Near(cmd.Point,p.Pos,6.5f) && ClearLanding(w,cmd.Point,island,p.Car))
                at=GroundPoint(cmd.Point);
            ok=true;
            if(!act) return "T   Опустить трактор";
            t.TowCar=0;
            t.Pos=at;t.Yaw=p.Yaw;
            return "Трактор отцеплен";
        }

        public static string TractorAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p==null || p.Hp<=0 || p.RailSeat!=0 || p.Seat!=0) return "Нельзя сесть сейчас";
            if(cmd.Action==Verb.Tow) return TractorTow(w,p,cmd,act,out ok);
            var t=w.Tractor;
            if(cmd.Action==Verb.Trick)
            {
                if(!p.Tractor || cmd.Target<1 || cmd.Target>(int)TractorTrick.Bump) return "";
                ok=true;
                if(act) AddTrick(w,(TractorTrick)cmd.Target);
                return "";
            }
            if(cmd.Action!=Verb.Tractor) return "Сначала выйдите из трактора";
            if(p.Flying) return "Сначала выйдите на землю";
            if(p.Tractor)
            {
                if(!Grounded(p)) return "Дождитесь приземления";
                var point=cmd.Point;
                if(point!=Vector3.zero && (!FlatGround(point) || !Near(point,p.Pos,3.6f) || Near(point,p.Pos,1.2f)))
                    return "Мало места для выхода";
                ok=true;
                if(!act) return "E   Выйти";
                ParkTractor(w,p);
                if(point!=Vector3.zero) p.Pos=GroundPoint(point);
                return "";
            }
            if(t.TowCar!=0) return "Трактор на стропах";
            if(TractorDriver(w)!=null) return "За рулём другой работник";
            if(!Near(t.Pos,p.Pos,TractorReach)||Abs(p.Pos.y-t.Pos.y)>2) return "Подойдите к трактору";
            ok=true;
            if(!act) return "E   За руль трактора";
            p.Pos=t.Pos;
            p.Yaw=t.Yaw;
            p.Pitch=0;
            p.Tractor=true;
            return "";
        }

        public static void TractorTick(WorldState w,float dt)
        {
            var t=w.Tractor??=new TractorState();
            if(t.Combo>0 && (t.ComboTime=Max(0,t.ComboTime-dt))<=0) FinishTricks(w);
            if(t.TowCar!=0)
            {
                int slot=t.TowCar;
                if(slot<1||slot>w.Cars.Count){UnloadTractor(w,slot);return;}
                var car=w.Cars[slot-1];
                var pilot=Driver(w,slot);
                if(pilot==null && !car.Auto){UnloadTractor(w,slot);return;}
                t.Yaw=pilot?.Yaw??car.Yaw;
                t.Pos=TractorLoad(pilot?.Pos??car.Pos,t.Yaw);
                return;
            }
            var p=TractorDriver(w);
            if(p==null) return;
            if(p.Hp<=0){ParkTractor(w,p);return;}
            t.Pos=p.Pos;t.Yaw=p.Yaw;
        }
    }
}
