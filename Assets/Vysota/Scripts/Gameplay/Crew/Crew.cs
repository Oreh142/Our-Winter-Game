using UnityEngine;

namespace Vysota
{
    public static class CrewActions
    {
        public static int NearbyCar(WorldState w,Worker p,float range)
        {
            int closest=0;
            float distance=range*range;
            for(int i=1;i<=w.Cars.Count;i++){
                if(w.Cars[i-1].Auto)continue;
                var pilot=Driver(w,i);
                if(pilot!=null&&!Grounded(pilot))continue;
                var pos=pilot?.Pos??w.Cars[i-1].Pos;
                var d=(p.Pos-pos).sqrMagnitude;
                if(d>distance)continue;
                distance=d;closest=i;
            }
            return closest;
        }
        public static int NearbyCar(WorldState w,Worker p) => NearbyCar(w,p,BoardReach);
        public static int CarPrice => GameRules.Current.Transport.CarPrice;
        public const int FleetLimit = 8;
        static float BoardReach => GameRules.Current.Transport.BoardReach;

        public static Vector3 Parking(int slot) => slot==1?SkyFishing.AirPad:new Vector3(-12+4*(slot-2),0,-20);
        public static Vector3 Bench(int bench) => bench==1?new Vector3(22.11f,0,10.78f):new Vector3(-6.85f,0,17.19f);

        internal static Vector3 SeatPoint(int seat)
        {
            bool tower=seat<=2;
            return Bench(tower?1:2)+Vector3.right*((seat%2==1?-1:1)*(tower?.59f:.69f));
        }

        static Worker Occupant(WorldState w,int slot,bool passenger)
        {
            if(slot<1||slot>w.Cars.Count) return null;
            foreach(var p in w.Workers)
                if(p.Flying && p.Car==slot && p.Passenger==passenger) return p;
            return null;
        }
        public static Worker Driver(WorldState w,int slot) => Occupant(w,slot,false);
        public static Worker Passenger(WorldState w,int slot) => Occupant(w,slot,true);

        public static bool FlatGround(Vector3 at)
        {
            if(!Farm.Finite(at.x)||!Farm.Finite(at.z))return false;
            if(at.x*at.x+at.z*at.z>900f)return false;
            if(at.z>=18.7f && at.z<=22.7f) return false;
            if(at.x>=5.5f && at.x<=11.5f && at.z>=1 && at.z<=7) return false;
            if(at.x>=7.3f && at.x<=9.7f && at.z>=-.41f && at.z<1) return false;
            return true;
        }
        public static bool Grounded(Worker p) => p!=null && Mathf.Abs(p.Pos.y)<=.08f && FlatGround(p.Pos);

        internal static Vector3 GroundPoint(Vector3 point) => new Vector3(point.x,0,point.z);

        // Reserve an airborne car's previous landing too: it must stay usable if
        // the driver disconnects. The southern bays are spaced four metres apart.
        internal static bool CarConflict(WorldState w,int slot,Vector3 at,float radius=3.4f)
        {
            for(int i=0;i<w.Cars.Count;i++)
            {
                if(i+1==slot) continue;
                if(Farm.Near(at,w.Cars[i].Pos,radius)||w.Cars[i].Auto&&Farm.Near(at,w.Cars[i].Goal,radius)) return true;
                var pilot=Driver(w,i+1);
                if(Grounded(pilot) && Farm.Near(at,pilot.Pos,radius)) return true;
            }
            return false;
        }

        internal static bool FreeBay(WorldState w,int slot,out Vector3 pos)
        {
            var preferred=Parking(slot);
            pos=preferred;
            if(!CarConflict(w,slot,pos)) return true;
            float closest=float.MaxValue;
            for(int i=2;i<=FleetLimit;i++)
            {
                var bay=Parking(i);
                float distance=Farm.DistanceSq(preferred,bay);
                if(distance>=closest || CarConflict(w,slot,bay)) continue;
                closest=distance;
                pos=bay;
            }
            if(closest<float.MaxValue) return true;
            pos=SkyFishing.AirPad;
            return !CarConflict(w,slot,pos);
        }

        static void RememberCar(WorldState w,Worker driver)
        {
            if(!Grounded(driver) || driver.Car<1 || driver.Car>w.Cars.Count || driver.Passenger) return;
            if(CarConflict(w,driver.Car,driver.Pos)) return;
            var car=w.Cars[driver.Car-1];
            car.Pos=GroundPoint(driver.Pos);
            car.Yaw=driver.Yaw;
        }

        // An unattended car has one persistent ground position. In flight, owner pose
        // is authoritative. Passengers only inherit its position, never the camera.
        public static void SyncCars(WorldState w, bool remember = true)
        {
            foreach(var p in w.Workers)
            {
                if(p.Seat>0) p.Pos=BenchSeats.SeatPosition(p,p.SlideLeft);
                if(!p.Flying || p.Car<1 || p.Car>w.Cars.Count) continue;
                if(!p.Passenger) { if(remember) RememberCar(w,p); }
                else p.Pos=Driver(w,p.Car)?.Pos ?? w.Cars[p.Car-1].Pos;
            }
        }

        internal static void HandOver(WorldState w,Worker p)
        {
            if(!p.Flying || p.Passenger || p.Car<=0) return;
            RememberCar(w,p);
            var other=Passenger(w,p.Car);
            if(other==null) return;
            other.Pos=p.Pos;
            if(!Grounded(p))
            {
                other.Passenger=false;
                other.Yaw=p.Yaw;
                other.Pitch=p.Pitch;
                Farm.Announce(w,other.Name+" принимает управление машиной №"+p.Car);
            }
        }

        internal static void Release(Worker p,Vector3 pos)
        {
            SkyFishing.ClearLine(p);
            p.Flying=false;
            p.Passenger=false;
            p.Car=0;
            p.Seat=p.SlideFrom=0;p.SlideLeft=0;p.Bumped=0;
            p.Pos=GroundPoint(pos);
            p.HurtCd=Mathf.Max(p.HurtCd,2);
        }

        internal static Vector3 SideExit(Vector3 center,float yaw,bool passenger)
        {
            float angle=yaw*Mathf.Deg2Rad;
            var right=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
            if(!passenger) right=-right;
            var front=new Vector3(-right.z,0,right.x);
            if(FlatGround(center+right*1.85f)) return center+right*1.85f;
            if(FlatGround(center-right*1.85f)) return center-right*1.85f;
            if(FlatGround(center+front*2.9f)) return center+front*2.9f;
            if(FlatGround(center-front*2.9f)) return center-front*2.9f;
            return center;
        }

        // Called before the session replaces saved peer ids. Clear stale occupancy,
        // retain bought vehicles and the last valid landing of each driver.
        public static void ResetCrew(WorldState w)
        {
            for(int i=0;i<w.Cars.Count;i++)
            {
                var c=w.Cars[i];
                if(c!=null&&c.Auto){RescueLines.FinishAuto(w,i+1);continue;}
                if(c==null || !FlatGround(c.Pos) || !Farm.Finite(c.Yaw))
                    w.Cars[i]=new ParkedCar { Pos=Parking(i+1) };
                else c.Pos=new UnityEngine.Vector3(c.Pos.x,0,c.Pos.z);
            }
            SyncCars(w);
            foreach(var p in w.Workers)
            {
                if(p.Tractor)TractorActions.ParkTractor(w,p);
                var pos=p.RailSeat>0||p.DropSpeed>0||p.HookedBy!=0?Farm.Spawn:p.Pos;
                p.Speaking=false;WellWinch.Stow(p);p.DropSpeed=p.Grace=p.LineTime=0;p.Snag=p.HookedBy=0;p.Struggles=0;
                p.RailSeat=0;p.FallTime=0;
                if(p.Seat>0) pos=SeatPoint(p.Seat)+(p.Seat<=2?Vector3.forward:Vector3.back)*1.25f;
                else if(p.Flying && p.Car>0 && p.Car<=w.Cars.Count)
                {
                    var car=w.Cars[p.Car-1];
                    pos=SideExit(car.Pos,car.Yaw,p.Passenger);
                }
                else if(p.Flying && !Grounded(p)) pos=Farm.Spawn;
                if(!FlatGround(pos)) pos=Farm.Spawn;
                float grace=p.HurtCd;
                Release(p,pos);
                p.HurtCd=grace;
            }
        }

        internal static void Stand(Worker p)
        {
            if(p.Seat<=0) return;
            p.Pos=SeatPoint(p.Seat)+(p.Seat<=2?Vector3.forward:Vector3.back)*1.25f;
            p.Seat=p.SlideFrom=0;p.SlideLeft=0;p.Bumped=0;
        }

        static string Sit(WorldState w,Worker p,int seat,bool act,out bool ok)
        {
            ok=false;
            if(p.Flying) return "Выйдите на землю";
            if(p.Seat>0)
            {
                ok=true;
                if(act) Stand(p);
                return act?"":"Встать";
            }
            if(seat<1 || seat>4) return "Выберите место";
            if(!Farm.Near(p.Pos,SeatPoint(seat),WorldQuery.Reach)) return "Подойдите к скамье";
            foreach(var other in w.Workers) if(other.Seat==seat||other.SlideLeft>0&&other.SlideFrom==seat) return "Место занято";
            ok=true;
            if(act)
            {
                p.Seat=seat;
                p.Pos=SeatPoint(seat);
                p.Yaw=seat<=2?0:180;
                p.Pitch=0;
            }
            return act?"":"Сесть на скамью";
        }

        static string Board(WorldState w,Worker p,bool passenger,int vehicle,Vector3 exit,bool act,out bool ok)
        {
            ok=false;
            if(p.Seat>0) return "Сначала встаньте со скамьи";
            if(!passenger && p.Flying)
            {
                var driver=p.Passenger?Driver(w,p.Car):null;
                var source=driver??p;
                if(!Grounded(source)||IslandPlots.IslandAt(source.Pos)<0) return "Опуститесь на ровную землю";
                var at=GroundPoint(source.Pos);
                if(p.Car>0 && CarConflict(w,p.Car,at)) return "Место занято другой машиной";
                var point=exit;
                float yaw=driver?.Yaw??(p.Passenger && p.Car>0 && p.Car<=w.Cars.Count?w.Cars[p.Car-1].Yaw:p.Yaw);
                if(point==Vector3.zero) point=SkyFishing.Riding(p)?at:SideExit(at,yaw,p.Passenger);
                else if(!Farm.Finite(point.y) || !FlatGround(point) || (point-at).sqrMagnitude>16f)
                    return "Найдите свободное место рядом";
                if(CarConflict(w,p.Car,point,1.25f)) return "Выход перекрыт машиной";
                ok=true;
                if(!act) return SkyFishing.Riding(p)?"Спешиться":"Выйти из машины";
                if(!p.Passenger) RememberCar(w,p);
                Release(p,point);
                return "";
            }
            if(p.Flying) return "Вы уже на борту";
            int number=vehicle==0?1:vehicle;
            if(number<1 || number>w.Cars.Count) return "Машина не найдена";
            if(w.Cars[number-1].Auto)return "Дождитесь посадки автопилота";
            var pilot=Driver(w,number);
            bool second=passenger;
            if(second?Passenger(w,number)!=null:pilot!=null) return "Место занято";
            if(pilot!=null && !Grounded(pilot)) return "Дождитесь посадки машины";
            var car=w.Cars[number-1];
            var pos=pilot?.Pos??car.Pos;
            if((p.Pos-pos).sqrMagnitude>BoardReach*BoardReach) return "Подойдите к машине";
            ok=true;
            if(!act) return second?"Сесть пассажиром":"Сесть за руль";
            SkyFishing.ClearLine(p);
            p.Flying=true;
            p.Ride=MountKind.Car;
            p.Car=number;
            p.Passenger=second;
            p.Pos=GroundPoint(pos);
            if(!second) { p.Yaw=car.Yaw; p.Pitch=7; }
            return "";
        }

        static string Purchase(WorldState w,Worker p,bool act,out bool ok)
        {
            ok=false;
            if(w.Cars.Count>=Mathf.Min(FleetLimit,w.Workers.Count)) return "В бригаде уже по машине на каждого";
            if(w.Money<CarPrice) return "Нужно "+CarPrice+" руб.";
            int next=w.Cars.Count+1;
            if(!FreeBay(w,next,out var bay)) return "На стоянке нет свободных мест";
            ok=true;
            if(!act) return "Купить машину  ·  "+CarPrice+" руб.";
            w.Money-=CarPrice;
            w.Cars.Add(new ParkedCar { Pos=bay });
            Farm.Announce(w,"Машина №"+next+(bay==SkyFishing.AirPad?" у поля":" на южной стоянке"));
            return w.Notice;
        }

        static string ReturnCar(WorldState w,int vehicle,byte island,bool act,out bool ok)
        {
            ok=false;
            int slot=vehicle;
            if(slot<1 || slot>w.Cars.Count) return "Выберите машину";
            if(w.Cars[slot-1].Auto)return "Уже летит на стоянку";
            if(w.Tractor.TowCar==slot)return "Сначала отцепите трактор";
            if(Driver(w,slot)!=null || Passenger(w,slot)!=null) return "В машине люди";
            if(island!=0)return "Доступна только усадьба";
            if(!FreeBay(w,slot,out var bay))return "На стоянке нет свободных мест";
            ok=true;
            if(!act) return "Перегнать в усадьбу";
            w.Cars[slot-1].Pos=bay;
            w.Cars[slot-1].Yaw=0;
            return "Машина №"+slot+"   ·   "+IslandPlots.Home;
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult Skin(RpcContext ctx, int skin)
        {
            if (skin is < 0 or > 1) return RpcResult.Reject("Выберите облик");
            if (ctx.IsPreview) return RpcResult.Allow(skin == 1 ? "Надеть вентилятор" : "Снять вентилятор");
            ctx.Player.Fan = skin == 1;
            if (!ctx.Player.Fan) ctx.Player.Speaking = false;
            return RpcResult.Success();
        }

        [ServerRpc(Access = Access.Alive)]
        internal static RpcResult Voice(RpcContext ctx, bool speaking)
        {
            if (!ctx.Player.Fan) return RpcResult.Reject("");
            if (!ctx.IsPreview) ctx.Player.Speaking = speaking;
            return RpcResult.Success();
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult BuyCar(RpcContext ctx)
        {
            string message = Purchase(ctx.World, ctx.Player, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult Recall(RpcContext ctx, int vehicle, byte island)
        {
            string message = ReturnCar(ctx.World, vehicle, island, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult Flight(RpcContext ctx, int vehicle, Vector3 exit)
        {
            string message = Board(ctx.World, ctx.Player, false, vehicle, exit, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult Passenger(RpcContext ctx, int vehicle)
        {
            string message = Board(ctx.World, ctx.Player, true, vehicle, default, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Crew)]
        internal static RpcResult Sit(RpcContext ctx, int seat)
        {
            string message = Sit(ctx.World, ctx.Player, seat, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Free)]
        internal static RpcResult Slide(RpcContext ctx, int direction)
        {
            string message = BenchSeats.Slide(ctx.World, ctx.Player, direction, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
