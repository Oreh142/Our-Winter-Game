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
                if(pilot!=null&&!Grounded(w,pilot))continue;
                var pos=pilot?.Pos??w.Cars[i-1].Pos;
                var d=(p.Pos-pos).sqrMagnitude;
                if(d>distance)continue;
                distance=d;closest=i;
            }
            return closest;
        }
        public static int CarPrice => GameRules.Current.Transport.CarPrice;
        public const int FleetLimit = 8;
        public static float BoardReach => GameRules.Current.Transport.BoardReach;

        public static Vector3 Parking(int slot) => slot==1?SkyFishing.AirPad:new Vector3(-12+4*(slot-2),0,-20);
        public static Vector3 Bench(int bench) => bench==1?new Vector3(22.11f,0,10.78f):new Vector3(-6.85f,0,17.19f);

        static Worker Occupant(WorldState w,int slot,bool passenger)
        {
            if(slot<1||slot>w.Cars.Count) return null;
            foreach(var p in w.Workers)
                if(p.Flying && p.Car==slot && p.Passenger==passenger) return p;
            return null;
        }
        public static Worker Driver(WorldState w,int slot) => Occupant(w,slot,false);
        public static Worker Passenger(WorldState w,int slot) => Occupant(w,slot,true);

        public static bool FlatGround(WorldState w,Vector3 at)
        {
            if(!Farm.Finite(at.x)||!Farm.Finite(at.z))return false;
            if(!Farm.Near(at,Vector3.zero,IslandPlots.Radius-1.5f))return false;
            foreach(var station in w.Layout.Stations)
            {
                var local=station.Local(at);
                if(Mathf.Abs(local.z-RailTrajectory.TrackOffset)<2.1f&&Mathf.Abs(local.x)<25.5f)return false;
            }
            if(at.x>=5.5f && at.x<=11.5f && at.z>=1 && at.z<=7) return false;
            if(at.x>=7.3f && at.x<=9.7f && at.z>=-.41f && at.z<1) return false;
            return true;
        }
        public static bool Grounded(WorldState w,Worker p) => p!=null && Mathf.Abs(p.Pos.y)<=.08f && FlatGround(w,p.Pos);

        internal static Vector3 GroundPoint(Vector3 point) => new Vector3(point.x,0,point.z);

        // Reserve an airborne car's previous landing too: it must stay usable if
        // the driver disconnects.
        internal static bool CarConflict(WorldState w,int slot,Vector3 at,float radius=3.4f)
        {
            for(int i=0;i<w.Cars.Count;i++)
            {
                if(i+1==slot) continue;
                if(Farm.Near(at,w.Cars[i].Pos,radius)||w.Cars[i].Auto&&Farm.Near(at,w.Cars[i].Goal,radius)) return true;
                var pilot=Driver(w,i+1);
                if(Grounded(w,pilot) && Farm.Near(at,pilot.Pos,radius)) return true;
            }
            return false;
        }

        internal static bool FreeBay(WorldState w,int slot,out FarmAnchor bay)
        {
            var preferred=w.Layout.Bays[slot-1];
            bay=preferred;
            if(!CarConflict(w,slot,preferred.Pos))return true;
            float closest=float.MaxValue;
            foreach(var candidate in w.Layout.Bays)
            {
                float distance=Farm.DistanceSq(preferred.Pos,candidate.Pos);
                if(distance>=closest || CarConflict(w,slot,candidate.Pos)) continue;
                closest=distance;
                bay=candidate;
            }
            return closest<float.MaxValue;
        }

        static void RememberCar(WorldState w,Worker driver)
        {
            if(!Grounded(w,driver) || driver.Car<1 || driver.Car>w.Cars.Count || driver.Passenger) return;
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
                if(p.Seat>0) p.Pos=BenchSeats.SeatPosition(w,p,p.SlideLeft);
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
            if(!Grounded(w,p))
            {
                other.Passenger=false;
                other.Enter(p.Car,1,1,Access.Flying);
                other.Yaw=p.Yaw;
                other.Pitch=p.Pitch;
                Farm.Announce(w,other.Name+Loc.Get("Car.TakesControl")+p.Car);
            }
        }

        internal static void Release(Worker p,Vector3 pos)
        {
            SkyFishing.ClearLine(p);
            p.Exit();
            p.Passenger=false;
            p.Car=0;
            p.SlideFrom=0;p.SlideLeft=0;p.Bumped=0;
            p.Pos=GroundPoint(pos);
            p.HurtCd=Mathf.Max(p.HurtCd,2);
        }

        internal static Vector3 SideExit(WorldState w,Vector3 center,float yaw,bool passenger)
        {
            float angle=yaw*Mathf.Deg2Rad;
            var right=new Vector3(Mathf.Cos(angle),0,-Mathf.Sin(angle));
            if(!passenger) right=-right;
            var front=new Vector3(-right.z,0,right.x);
            if(FlatGround(w,center+right*1.85f)) return center+right*1.85f;
            if(FlatGround(w,center-right*1.85f)) return center-right*1.85f;
            if(FlatGround(w,center+front*2.9f)) return center+front*2.9f;
            if(FlatGround(w,center-front*2.9f)) return center-front*2.9f;
            return center;
        }

        // Called before the session replaces saved peer ids. Clear stale occupancy,
        // retain bought vehicles and the last valid landing of each driver.
        public static void ResetCrew(WorldState w)
        {
            w.BusRuns.Clear();
            Hauling.Park(w);
            SchoolFlight.Restore(w);
            w.Works.Lowered=false;
            w.Works.LastDriver=0;
            for(int i=0;i<w.Cars.Count;i++)
            {
                var c=w.Cars[i];
                if(c!=null&&c.Auto){RescueLines.FinishAuto(w,i+1);continue;}
                if(c==null || !FlatGround(w,c.Pos) || !Farm.Finite(c.Yaw))
                    w.Cars[i]=new ParkedCar { Pos=w.Layout.Bays[i].Pos,Yaw=w.Layout.Bays[i].Yaw };
                else c.Pos=new UnityEngine.Vector3(c.Pos.x,0,c.Pos.z);
            }
            SyncCars(w);
            foreach(var p in w.Workers)
            {
                if(p.Tractor)TractorActions.ParkTractor(w,p);
                var pos=p.OnBus||p.RailSeat>0||p.DropSpeed>0||p.HookedBy!=0?Farm.Spawn:p.Pos;
                CrewEmotes.Stop(p);
                p.Speaking=false;p.DropSpeed=p.Grace=p.LineTime=0;p.Snag=p.HookedBy=0;p.Struggles=0;
                p.FallTime=0;
                if(p.Seat>0) pos=w.Layout.Seat(p.Seat).Exit(p.Seat);
                else if(p.Flying && p.Car>0 && p.Car<=w.Cars.Count)
                {
                    var car=w.Cars[p.Car-1];
                    pos=SideExit(w,car.Pos,car.Yaw,p.Passenger);
                }
                else if(p.Flying && !Grounded(w,p)) pos=Farm.Spawn;
                if(!FlatGround(w,pos)&&!BusPier.Walkable(pos)) pos=Farm.Spawn;
                FarmObject.Release(w,p);
                float grace=p.HurtCd;
                Release(p,pos);
                p.HurtCd=grace;
            }
        }

        internal static void Stand(WorldState w,Worker p)
        {
            if(p.Seat<=0) return;
            var neighbour=BenchSeats.BumpingNeighbour(w,p);
            if(neighbour!=null)neighbour.Bumped=0;
            p.Pos=w.Layout.Seat(p.Seat).Exit(p.Seat);
            p.Exit();
            p.SlideFrom=0;p.SlideLeft=0;p.Bumped=0;
        }

        internal static string Sit(WorldState w,Worker p,int seat,bool act,out bool ok)
        {
            ok=false;
            if(p.Flying) return Loc.Get("Worker.GetOnGround");
            if(seat<1 || seat>w.Layout.Benches.Count*2) return Loc.Get("Bench.SelectSeat");
            if(!Farm.Near(p.Pos,w.Layout.Seat(seat).Point(seat),WorldQuery.Reach)) return Loc.Get("Bench.Approach");
            foreach(var other in w.Workers) if(other.Seat==seat||other.SlideLeft>0&&other.SlideFrom==seat) return Loc.Get("Action.Occupied");
            ok=true;
            if(act)
            {
                foreach(var q in w.Workers)if(q.Bumped==p.Id)q.Bumped=0;
                p.Enter(w.Objects[w.Layout.Slots<Bench>()[(seat-1)/2]].Id,Vysota.Bench.Sit,seat,Access.Bench);
                p.Pos=w.Layout.Seat(seat).Point(seat);
                p.Yaw=w.Layout.Seat(seat).Yaw;
                p.Pitch=0;
            }
            return act?"":Loc.Get("Bench.Sit");
        }

        static string Board(WorldState w,Worker p,bool passenger,int vehicle,Vector3 exit,bool act,out bool ok)
        {
            ok=false;
            if(p.Seat>0) return Loc.Get("Worker.LeaveBench");
            if(!passenger && p.Flying)
            {
                var driver=p.Passenger?Driver(w,p.Car):null;
                var source=driver??p;
                if(!Grounded(w,source)||IslandPlots.IslandAt(source.Pos)<0) return Loc.Get("Car.LandFlat");
                var at=GroundPoint(source.Pos);
                if(p.Car>0 && CarConflict(w,p.Car,at)) return Loc.Get("Car.TakenSpot");
                var point=exit;
                float yaw=driver?.Yaw??(p.Passenger && p.Car>0 && p.Car<=w.Cars.Count?w.Cars[p.Car-1].Yaw:p.Yaw);
                if(point==Vector3.zero) point=SkyFishing.Riding(p)?at:SideExit(w,at,yaw,p.Passenger);
                else if(!Farm.Finite(point.y) || !FlatGround(w,point) || (point-at).sqrMagnitude>16f)
                    return Loc.Get("Car.FindExit");
                if(CarConflict(w,p.Car,point,1.25f)) return Loc.Get("Car.ExitBlocked");
                ok=true;
                if(!act) return SkyFishing.Riding(p)?Loc.Get("Fish.Dismount"):Loc.Get("Car.Exit");
                if(!p.Passenger) RememberCar(w,p);
                Release(p,point);
                return "";
            }
            if(p.Flying) return Loc.Get("Car.AlreadyAboard");
            int number=vehicle==0?1:vehicle;
            if(number<1 || number>w.Cars.Count) return Loc.Get("Car.NotFound");
            if(w.Cars[number-1].Auto)return Loc.Get("Car.WaitAutopilot");
            var pilot=Driver(w,number);
            bool second=passenger;
            if(second?Passenger(w,number)!=null:pilot!=null) return Loc.Get("Action.Occupied");
            if(pilot!=null && !Grounded(w,pilot)) return Loc.Get("Car.WaitLanding");
            var car=w.Cars[number-1];
            var pos=pilot?.Pos??car.Pos;
            if(w.Visibility?.Invoke(p,typeof(ParkedCar),number,0,pos+Vector3.up*.81f)==false)return Loc.Get("Action.Obstructed");
            if((p.Pos-pos).sqrMagnitude>BoardReach*BoardReach) return Loc.Get("Car.Approach");
            ok=true;
            if(!act) return second?Loc.Get("Car.Passenger"):Loc.Get("Car.Driver");
            SkyFishing.ClearLine(p);
            p.Enter(number,1,second?2:1,Access.Flying);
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
            if(w.Cars.Count>=w.Layout.Bays.Count)return Loc.Get("Car.ParkingFull");
            if(w.Cars.Count>=Mathf.Min(FleetLimit,w.Workers.Count)) return Loc.Get("Car.CrewLimit");
            if(w.Money<CarPrice) return Loc.Get("Money.Need")+CarPrice+Loc.Get("Units.Rubles");
            int next=w.Cars.Count+1;
            if(!FreeBay(w,next,out var bay)) return Loc.Get("Car.ParkingFull");
            ok=true;
            if(!act) return Loc.Get("Car.Buy")+CarPrice+Loc.Get("Units.Rubles");
            w.Money-=CarPrice;
            w.Cars.Add(new ParkedCar { Pos=bay.Pos,Yaw=bay.Yaw });
            Farm.Announce(w,Loc.Get("Car.Number")+next+Loc.Get("Car.Parked"));
            return w.Notice;
        }

        static string ReturnCar(WorldState w,int vehicle,byte island,bool act,out bool ok)
        {
            ok=false;
            int slot=vehicle;
            if(slot<1 || slot>w.Cars.Count) return Loc.Get("Car.Select");
            if(w.Cars[slot-1].Auto)return Loc.Get("Car.Returning");
            if(w.Tractor.TowCar==slot)return Loc.Get("Car.UnhookTractor");
            if(Driver(w,slot)!=null || Passenger(w,slot)!=null) return Loc.Get("Car.Occupied");
            if(island!=0)return Loc.Get("Car.OnlyHomestead");
            if(!FreeBay(w,slot,out var bay))return Loc.Get("Car.ParkingFull");
            ok=true;
            if(!act) return Loc.Get("Car.Relocate");
            w.Cars[slot-1].Pos=bay.Pos;
            w.Cars[slot-1].Yaw=bay.Yaw;
            return Loc.Get("Car.Number")+slot+"    "+IslandPlots.Home;
        }

        [ServerRpc(Access = Access.Crew | Access.Bus)]
        internal static RpcResult Skin(RpcContext ctx, int skin)
        {
            if (skin is < 0 or > 1) return RpcResult.Reject(Loc.Get("Crew.SelectLook"));
            if (ctx.IsPreview) return RpcResult.Allow(skin == 1 ? Loc.Get("Crew.WearFan") : Loc.Get("Crew.RemoveFan"));
            ctx.Player.Fan = skin == 1;
            if (!ctx.Player.Fan) ctx.Player.Speaking = false;
            return RpcResult.Success();
        }

        [ServerRpc(Access = Access.Alive | Access.Bus)]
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

    }
}
