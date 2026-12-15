using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class SkyFishing
    {
        public static readonly Vector3 AirPad=new(-5.5f,0,-5f);
        public static int SchoolSize => GameRules.Current.Fishing.SchoolSize;
        public static bool Giant(int id)=>id>=1&&id<=GameRules.Current.Fishing.WhaleCount;
        public static string Species(int id)=>Giant(id)?Loc.Get("Item.Whale"):Loc.Get("Item.Spark");

        // Orbits are evaluated on all peers from the same clock. Only catches and
        // the active lines need to be replicated, never a stream of fish transforms.
        public static Vector3 FishAt(WorldState w,int id,float advance=0)=>
            Orbit(w,id,advance)+CarHorn.Scatter(w,id,advance);
        internal static Vector3 Orbit(WorldState w,int id,float advance)
        {
            float t=w.Time-WorldQuery.NightAt+advance;
            bool big=Giant(id);
            int index=id-4,school=big?id-1:index/4;
            float a=big?school*2.0944f+.32f+t*.092f:
                school*1.25664f-.14f+t*(school%2==0?.157f:-.131f)+index%4*.095f;
            float r=big?21+7*school+3*Sin(.18f*t):14+school*3.9f+Sin(id*3.9f+t*.48f)*2.7f;
            float h=big?19+school*3+2.2f*Sin(.36f*t+school):
                14+school*1.8f+1.6f*Cos(t*.61f+id*2.4f)+(index%4)*.67f;
            return new Vector3(r*Sin(a),h,r*Cos(a));
        }
        public static Worker Angler(WorldState w,int id)
        {
            foreach(var p in w.Workers)if(p.Hook==id)return p;
            return null;
        }
        public static bool InSky(WorldState w,int id)=>id>=1&&id<=SchoolSize&&w.Phase==Phase.Night&&(w.Caught&(1UL<<id))==0;
        public static bool Riding(Worker p)=>p.Flying&&p.Ride!=MountKind.Car;
        public static bool Tamed(WorldState w,MountKind kind)=>
            (kind==MountKind.Spark||kind==MountKind.Whale)&&(w.Tamed&(byte)kind)!=0;
        public static MountKind Favourite(WorldState w,Worker p)
        {
            if(Riding(p)||FishBreeding.AtHome(w,p.Ride)>0)return p.Ride;
            if(FishBreeding.AtHome(w,MountKind.Spark)>0)return MountKind.Spark;
            if(FishBreeding.AtHome(w,MountKind.Whale)>0)return MountKind.Whale;
            return Tamed(w,MountKind.Spark)?MountKind.Spark:Tamed(w,MountKind.Whale)?MountKind.Whale:MountKind.Car;
        }
        static string Bond(WorldState w,Worker p,bool tame,int species,bool act,out bool ok)
        {
            ok=false;
            if(p.Flying)return Loc.Get("Fish.ReturnToGround");
            if(species!=1&&species!=2)return Loc.Get("Fish.Select");
            var kind=(MountKind)species;
            if(tame)return FishBreeding.StockFish(w,p,kind,act,out ok);
            if(!Tamed(w,kind))return Loc.Get("Fish.TameFirst");
            if(FishBreeding.AtHome(w,kind)<1)return Loc.Get("Fish.AllFlying");
            ok=true;
            if(act){
                ClearLine(p);p.Enter(species,2,1,Access.Flying);p.Ride=kind;
                p.Pos=new UnityEngine.Vector3(p.Pos.x,0,p.Pos.z);p.Car=0;p.Passenger=false;p.Pitch=7;
            }
            return act?"":Loc.Get("Fish.Mount")+FishBreeding.PetName(kind);
        }
        internal static void ClearLine(Worker p)
        {
            p.Hook=0;p.Bite=p.Tension=p.Pull=0;p.Reeling=false;
        }
        enum FishingInput { Cast, Cancel, Reel }
        static string AirAction(WorldState w,Worker p,FishingInput input,int fish,bool reel,bool act,out bool ok)
        {
            ok=false;
            if(!p.Flying)return Loc.Get("Fishing.BoardFirst");
            if(input==FishingInput.Cancel){
                ok=p.Hook!=0;if(ok&&act)ClearLine(p);
                return Loc.Get("Fishing.Reel");
            }
            if(w.Phase!=Phase.Night)return Loc.Get("Fishing.AtNight");
            if(input==FishingInput.Cast){
                int id=fish;
                if(p.Hook!=0||!InSky(w,id)||CarHorn.Fleeing(w,id)||Angler(w,id)!=null)return Loc.Get("Fishing.Escaped");
                if((FishAt(w,id)-p.Pos).sqrMagnitude>GameRules.Current.Fishing.CastRange*GameRules.Current.Fishing.CastRange)return Loc.Get("Fishing.Closer");
                ok=true;
                if(act){p.Hook=id;p.Bite=Progression.BiteDelay(w,id);p.Reeling=false;p.Tension=p.Pull=0;}
                return act?"":Species(id);
            }
            if(input!=FishingInput.Reel||p.Hook==0)return Loc.Get("Fishing.NoBite");
            ok=true;
            if(act)p.Reeling=reel;
            return "";
        }
        internal static void AirTick(WorldState w,float dt)
        {
            CrewActions.SyncCars(w);
            CarHorn.Tick(w);
            if(w.Phase!=Phase.Night)w.Caught=0;
            foreach(var p in w.Workers)
            {
                if(p.Hook==0)continue;
                int id=p.Hook;
                if(!p.Flying||!InSky(w,id)||p.Hp<=0){ClearLine(p);continue;}
                p.Bite-=dt;
                if(p.Bite>0)continue;
                bool giant=Giant(id);
                if(p.Bite< -GameRules.Current.Fishing.BiteWindow || (FishAt(w,id)-p.Pos).sqrMagnitude>GameRules.Current.Fishing.BreakRange*GameRules.Current.Fishing.BreakRange){
                    ClearLine(p);continue;
                }
                if(p.Reeling){
                    p.Pull+=dt*(giant?GameRules.Current.Fishing.WhalePull:GameRules.Current.Fishing.SparkPull)*(1+GameRules.Current.Progression.ReelBonus*Progression.Mastery(w,Discipline.Fishing));
                    p.Tension+=dt*(giant?GameRules.Current.Fishing.WhaleTension:GameRules.Current.Fishing.SparkTension);
                }else{
                    p.Tension=Max(0,p.Tension-dt*GameRules.Current.Fishing.RelaxPerSecond);
                    p.Pull=Max(0,p.Pull-dt*GameRules.Current.Fishing.PullDecay);
                }
                if(p.Tension>=1){ClearLine(p);continue;}
                if(p.Pull>=1){
                    w.Caught|=1UL<<id;
                    ++p.Landed;
                    Progression.Earn(w,Discipline.Fishing,giant?GameRules.Current.Fishing.WhaleXP:GameRules.Current.Fishing.SparkXP,p);
                    ClearLine(p);
                    Farm.Announce(w,p.Name+"    "+PackEconomy.AddCatch(w,p.Pack,giant));
                }
            }
        }

        [ServerRpc(Access = Access.Mobile)]
        internal static RpcResult Tame(RpcContext ctx, int species)
        {
            string message = Bond(ctx.World, ctx.Player, true, species, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Mobile)]
        internal static RpcResult Mount(RpcContext ctx, int species)
        {
            string message = Bond(ctx.World, ctx.Player, false, species, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Mobile)]
        internal static RpcResult Cast(RpcContext ctx, int fish)
        {
            string message = AirAction(ctx.World, ctx.Player, FishingInput.Cast, fish, false, !ctx.IsPreview, out bool ok);
            return new RpcResult(ok, message);
        }


        [ServerRpc(Access = Access.Mobile | Access.Line)]
        internal static RpcResult Cancel(RpcContext ctx)
        {
            var w = ctx.World;
            var p = ctx.Player;
            bool apply = !ctx.IsPreview, ok;
            string message = p.Snag != 0 ? RescueLines.LineAction(w,p,RescueLines.LineInput.Cancel,0,false,apply,out ok) :
                AirAction(w,p,FishingInput.Cancel,0,false,apply,out ok);
            return new RpcResult(ok, message);
        }

        [ServerRpc(Access = Access.Mobile | Access.Line)]
        internal static RpcResult Reel(RpcContext ctx, bool winding)
        {
            bool ok;
            string message = ctx.Player.Snag != 0
                ? RescueLines.LineAction(ctx.World,ctx.Player,RescueLines.LineInput.Reel,0,winding,!ctx.IsPreview,out ok)
                : AirAction(ctx.World,ctx.Player,FishingInput.Reel,0,winding,!ctx.IsPreview,out ok);
            return new RpcResult(ok, message);
        }
    }
}
