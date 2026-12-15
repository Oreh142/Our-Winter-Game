using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class RescueLines
    {
        public static int EscapeTaps => GameRules.Current.Workers.EscapeTaps;
        public static bool Guided(Worker p)=>p.WellId>0||p.HookedBy!=0||p.DropSpeed>0;
        static bool Unoccupied(Worker p)=>p!=null&&p.Hp>0&&!p.OnBus&&p.Activity!=Access.Interacting&&!p.Tractor&&p.RailSeat==0&&p.WellId==0&&
            p.Seat==0&&p.HookedBy==0&&p.Snag==0&&p.Hook==0;

        public static bool Catchable(Worker q)=>Unoccupied(q)&&!q.Flying&&q.Grace<=0;

        static void LetGo(Worker p){
            p.Snag=0;p.LineTime=0;p.Reeling=false;
        }
        static void LooseWorker(Worker q){
            q.HookedBy=0;q.Struggles=0;q.Grace=GameRules.Current.Workers.RescueGrace;
            q.DropSpeed=.1f;
        }
        internal static void CutLines(WorldState w,Worker p){
            if(p.Snag!=0){
                var q=WorldQuery.Player(w,p.Snag);
                if(q!=null&&q.HookedBy==p.Id)LooseWorker(q);
                LetGo(p);
            }
            if(p.HookedBy!=0){
                var q=WorldQuery.Player(w,p.HookedBy);
                if(q!=null&&q.Snag==p.Id)LetGo(q);
                LooseWorker(p);
            }
        }
        internal enum LineInput { Struggle, Jump, Cancel, Reel, Snag }
        internal static string LineAction(WorldState w,Worker p,LineInput input,ulong peer,bool reel,bool act,out bool ok){
            ok=false;
            if(p.HookedBy!=0){
                if(input!=LineInput.Struggle)return Loc.Get("Worker.BreakFree");
                ok=true;
                if(act&&++p.Struggles>=EscapeTaps){CutLines(w,p);return Loc.Get("Rescue.Snapped");}
                return "";
            }
            if(p.DropSpeed>0)return Loc.Get("Worker.WaitLanding");
            if(input==LineInput.Jump){
                if(p.Car<1||!p.Flying||p.Car>w.Cars.Count)return Loc.Get("Rescue.NeedCar");
                if(CrewActions.Grounded(w,p))return Loc.Get("Rescue.ExitOnGround");
                ok=true;
                if(!act)return Loc.Get("Rescue.Jump");
                CutLines(w,p);
                JumpCar(w,p);
                return "";
            }
            if(p.Snag!=0){
                if(input!=LineInput.Cancel&&input!=LineInput.Reel)return Loc.Get("Worker.ReelFirst");
                ok=true;
                if(act){
                    if(input==LineInput.Cancel)CutLines(w,p);
                    else p.Reeling=reel;
                }
                return "";
            }
            if(!p.Flying)return Loc.Get("Rescue.CastFromCar");
            if(input!=LineInput.Snag||!Unoccupied(p))return Loc.Get("Rescue.FreeHands");
            var victim=WorldQuery.Player(w,peer);
            if(!Catchable(victim)||victim==p||(victim.Pos-p.Pos).sqrMagnitude>GameRules.Current.Workers.RescueReach*GameRules.Current.Workers.RescueReach)return Loc.Get("Rescue.TooFar");
            ok=true;
            if(act){
                p.Snag=victim.Id;victim.HookedBy=p.Id;victim.Struggles=0;
                p.Reeling=false;p.LineTime=0;
                victim.DropSpeed=0;
            }
            return act?"":Loc.Get("Rescue.Hook");
        }
        internal static void LineTick(WorldState w,float dt){
            foreach(var p in w.Workers){
                p.Grace=Max(0,p.Grace-dt);
                if(p.Snag!=0){
                    var q=WorldQuery.Player(w,p.Snag);
                    p.LineTime+=dt;
                    if(q==null||q.Hp<=0||p.Hp<=0||p.LineTime>GameRules.Current.Workers.RescueWindow||q.HookedBy!=p.Id||(p.Pos-q.Pos).sqrMagnitude>GameRules.Current.Workers.BreakDistance*GameRules.Current.Workers.BreakDistance){
                        CutLines(w,p);
                    }else if(p.Reeling){
                        Vector3 delta=q.Pos-p.Pos;
                        Vector3 end=p.Pos+delta.normalized*(p.Flying?3.3f:1.46f);
                        if(delta.magnitude<=(p.Flying?3.55f:1.72f)){CutLines(w,p);continue;}
                        float arc=Clamp01((delta.magnitude-2)/6);
                        end.y+=arc*1.8f;
                        q.Pos=Vector3.MoveTowards(q.Pos,end,dt*GameRules.Current.Workers.HaulSpeed);
                        q.Yaw=Atan2(-delta.x,-delta.z)*Rad2Deg;
                    }
                }
                if(p.DropSpeed<=0||p.HookedBy!=0)continue;
                if(p.Hp<=0){p.DropSpeed=0;continue;}
                p.DropSpeed=Min(GameRules.Current.Workers.RescueFallCap,p.DropSpeed+GameRules.Current.Workers.RescueGravity*dt);
                bool land=p.Pos.y>=-.08f&&IslandPlots.IslandAt(p.Pos)==0;
                p.Pos=new UnityEngine.Vector3(p.Pos.x,p.Pos.y-(p.DropSpeed*dt),p.Pos.z);
                if(p.Pos.y<=0&&land||p.Pos.y< -32){
                    if(!land)p.Pos=Farm.Spawn;
                    else if(!CrewActions.FlatGround(w,p.Pos)){
                        // Move clear of the station, house or rim before handing back control.
                        for(int n=0;n<10&&!CrewActions.FlatGround(w,p.Pos);n++)
                            p.Pos=Vector3.MoveTowards(p.Pos,Vector3.zero,1);
                    }
                    p.Pos=new UnityEngine.Vector3(p.Pos.x,0,p.Pos.z);p.DropSpeed=0;p.HurtCd=GameRules.Current.Workers.LandingProtection;
                }
            }
        }

        static void JumpCar(WorldState w,Worker p){
            int slot=p.Car;
            var c=w.Cars[slot-1];
            bool pilot=!p.Passenger;
            float heading=pilot?p.Yaw:CrewActions.Driver(w,slot)?.Yaw??c.Yaw;
            Vector3 here=p.Pos;
            if(pilot){
                c.Auto=true;c.Yaw=heading;
                c.Goal=IslandGarages.ReturnBay(w,slot).Pos;
                c.Pos=here;
                c.Phase=here.y<0?0:1;
            }
            var leap=Quaternion.Euler(0,heading,0)*new Vector3(pilot?-1.92f:1.92f,.65f,0);
            CrewActions.Release(p,here);
            p.Pos=here+leap;p.DropSpeed=.12f;
        }
        internal static void FinishAuto(WorldState w,int slot){
            var c=w.Cars[slot-1];
            var pad=IslandGarages.ReturnBay(w,slot);
            c.Pos=pad.Pos;c.Yaw=pad.Yaw;c.Auto=false;c.Phase=0;c.Goal=Vector3.zero;
            if(w.Tractor.TowCar==slot)TractorActions.UnloadTractor(w,slot);
        }
        // Rise clear of roofs before crossing, then descend vertically into the bay.
        // If launched from below a field, first fly out beneath its rim.
        internal static void AutoTick(WorldState w,float dt){
            for(int i=0;i<w.Cars.Count;i++){
                var c=w.Cars[i];if(!c.Auto)continue;
                var dest=c.Pos;
                float yaw=c.Yaw;
                float speed=GameRules.Current.Transport.ReturnDepartureSpeed;
                switch(c.Phase){
                    case 0:
                        var radial=dest;radial.y=0;
                        if(radial.magnitude>=IslandPlots.Radius+6){c.Phase=1;continue;}
                        if(radial.sqrMagnitude<.01f)radial=Vector3.back;
                        dest=radial.normalized*(IslandPlots.Radius+7);
                        dest.y=c.Pos.y;
                        break;
                    case 1:dest.y=Max(GameRules.Current.Transport.ReturnAltitude,c.Pos.y);speed=GameRules.Current.Transport.ReturnClimb;break;
                    case 2:dest=c.Goal+Vector3.up*GameRules.Current.Transport.ReturnAltitude;speed=GameRules.Current.Transport.ReturnCruise;break;
                    default:
                        var bay=IslandGarages.ReturnBay(w,i+1);
                        c.Goal=bay.Pos;yaw=bay.Yaw;
                        dest=c.Goal;speed=Max(GameRules.Current.Transport.ReturnApproachMin,Min(GameRules.Current.Transport.ReturnApproachMax,c.Pos.y*GameRules.Current.Transport.ReturnDescentFactor));break;
                }
                var to=dest-c.Pos;
                if(to.x*to.x+to.z*to.z>.02f)yaw=Atan2(to.x,to.z)*Rad2Deg;
                c.Yaw=MoveTowardsAngle(c.Yaw,yaw,dt*GameRules.Current.Transport.ReturnTurnRate);
                c.Pos=Vector3.MoveTowards(c.Pos,dest,dt*speed);
                if((c.Pos-dest).sqrMagnitude<.0001f&&++c.Phase>3)FinishAuto(w,i+1);
            }
        }

        [ServerRpc(Access = Access.Mobile)]
        internal static RpcResult Snag(RpcContext ctx, ulong partnerId)
        {
            string message = LineAction(ctx.World, ctx.Player, LineInput.Snag, partnerId, false, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Flying | Access.Line)]
        internal static RpcResult Jump(RpcContext ctx)
        {
            string message = LineAction(ctx.World, ctx.Player, LineInput.Jump, 0, false, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Hooked)]
        internal static RpcResult Struggle(RpcContext ctx)
        {
            string message = LineAction(ctx.World, ctx.Player, LineInput.Struggle, 0, false, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }
    }
}
