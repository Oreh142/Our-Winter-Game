using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static class SkyFishing
    {
        public static readonly Vector3 AirPad=new(-5.5f,0,-5f);
        public static int SchoolSize => GameRules.Current.Fishing.SchoolSize;
        public static bool Giant(int id)=>id>=1&&id<=GameRules.Current.Fishing.WhaleCount;
        public static string Species(int id)=>Giant(id)?"Китолёт":"Искра";

        // Orbits are evaluated on all peers from the same clock. Only catches and
        // the active lines need to be replicated, never a stream of fish transforms.
        public static Vector3 FishAt(WorldState w,int id,float advance=0)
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
        static string Bond(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(p.Flying)return "Сначала вернитесь на землю";
            if(cmd.Target!=1&&cmd.Target!=2)return "Выберите рыбу";
            var kind=(MountKind)cmd.Target;
            if(cmd.Action==Verb.Tame)return FishBreeding.StockFish(w,p,kind,act,out ok);
            if(!Tamed(w,kind))return "Приручите рыбу в рюкзаке";
            if(FishBreeding.AtHome(w,kind)<1)return "Все рыбы этого вида в полёте   ·   B   Загоны";
            ok=true;
            if(act){
                ClearLine(p);p.Flying=true;p.Ride=kind;
                p.Pos.y=0;p.Car=0;p.Passenger=false;p.Pitch=7;
            }
            return act?"":"Оседлать   ·   "+FishBreeding.PetName(kind);
        }
        internal static void ClearLine(Worker p)
        {
            p.Hook=0;p.Bite=p.Tension=p.Pull=0;p.Reeling=false;
        }
        public static void Dock(Worker p)
        {
            CrewActions.Release(p,AirPad+Vector3.right*2.55f);
            p.Yaw=0;p.Pitch=12;p.HurtCd=Max(p.HurtCd,2);
        }
        internal static string AirAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(cmd.Action==Verb.Tame||cmd.Action==Verb.Mount)return Bond(w,p,cmd,act,out ok);
            if(!p.Flying)return "Сначала сядьте в машину или оседлайте рыбу";
            if(cmd.Action==Verb.Cancel){
                ok=p.Hook!=0;if(ok&&act)ClearLine(p);
                return "Смотать леску";
            }
            if(w.Phase!=Phase.Night)return "Рыба выходит ночью";
            if(cmd.Action==Verb.Cast){
                int id=cmd.Target;
                if(p.Hook!=0||!InSky(w,id)||Angler(w,id)!=null)return "Рыба ушла";
                if((FishAt(w,id)-p.Pos).sqrMagnitude>GameRules.Current.Fishing.CastRange*GameRules.Current.Fishing.CastRange)return "Подлетите ближе";
                ok=true;
                if(act){p.Hook=id;p.Bite=Progression.BiteDelay(w,id);p.Reeling=false;p.Tension=p.Pull=0;}
                return act?"":Species(id);
            }
            if(cmd.Action!=Verb.Reel||p.Hook==0)return "Нет поклёвки";
            ok=true;
            if(act)p.Reeling=cmd.Target!=0;
            return "";
        }
        internal static void AirTick(WorldState w,float dt)
        {
            CrewActions.SyncCars(w);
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
                    Farm.Announce(w,p.Name+"  ·  "+PackEconomy.AddCatch(w,p.Pack,giant));
                }
            }
        }
    }
}
