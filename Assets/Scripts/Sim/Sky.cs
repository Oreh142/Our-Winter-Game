using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public static partial class Farm
    {
        public static readonly Vector3 AirPad=new(-5.5f,0,-5f);
        public const int SchoolSize=23;
        public static bool Giant(int id)=>id>=1&&id<=3;
        public static string Species(int id)=>Giant(id)?"Китолёт":"Искра";

        // Orbits are evaluated on all peers from the same clock. Only catches and
        // the active lines need to be replicated, never a stream of fish transforms.
        public static Vector3 FishAt(WorldState w,int id,float advance=0)
        {
            float t=w.Time-NightAt+advance;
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
        public static bool Rising(Worker p)=>p.Flying&&p.Pos.y<11.98f;
        static void ClearLine(Worker p)
        {
            p.Hook=0;p.Bite=p.Tension=p.Pull=0;p.Reeling=false;
        }
        public static void Dock(Worker p)
        {
            ClearLine(p);p.Flying=false;p.Pos=AirPad+Vector3.right*2.55f;
            p.Yaw=0;p.Pitch=12;p.HurtCd=Max(p.HurtCd,2);
        }
        static string AirAction(WorldState w,Worker p,FarmCommand cmd,bool act,out bool ok)
        {
            ok=false;
            if(cmd.Action==Verb.Flight)
            {
                if(!p.Flying&&!Near(p.Pos,AirPad,4.35f))return "Подойдите к машине";
                ok=true;
                if(p.Flying){if(act)Dock(p);return act?"":"Вернуться к полю";}
                if(act){p.Flying=true;p.Pos=AirPad+Vector3.up*.14f;p.Yaw=0;p.Pitch=7;}
                return act?"":"Взлететь на «Жигулях»";
            }
            if(!p.Flying||Rising(p))return "Дождитесь взлёта";
            if(cmd.Action==Verb.Cancel){
                ok=p.Hook!=0;if(ok&&act)ClearLine(p);
                return "Смотать леску";
            }
            if(w.Phase!=Phase.Night)return "Рыба выходит ночью";
            if(cmd.Action==Verb.Cast){
                int id=cmd.Target;
                if(p.Hook!=0||!InSky(w,id)||Angler(w,id)!=null)return "Рыба ушла";
                if((FishAt(w,id)-p.Pos).sqrMagnitude>42*42)return "Подлетите ближе";
                ok=true;
                if(act){p.Hook=id;p.Bite=1.12f+id%4*.23f;p.Reeling=false;p.Tension=p.Pull=0;}
                return act?"":Species(id);
            }
            if(cmd.Action!=Verb.Reel||p.Hook==0)return "Нет поклёвки";
            ok=true;
            if(act)p.Reeling=cmd.Target!=0;
            return "";
        }
        static void AirTick(WorldState w,float dt)
        {
            if(w.Phase!=Phase.Night)w.Caught=0;
            foreach(var p in w.Workers)
            {
                if(p.Hook==0)continue;
                int id=p.Hook;
                if(!p.Flying||!InSky(w,id)||p.Hp<=0){ClearLine(p);continue;}
                p.Bite-=dt;
                if(p.Bite>0)continue;
                bool giant=Giant(id);
                if(p.Bite< -13 || (FishAt(w,id)-p.Pos).sqrMagnitude>55*55){
                    ClearLine(p);continue;
                }
                if(p.Reeling){
                    p.Pull+=dt*(giant?.268f:.62f);
                    p.Tension+=dt*(giant?.59f:.41f);
                }else{
                    p.Tension=Max(0,p.Tension-dt*1.04f);
                    p.Pull=Max(0,p.Pull-dt*.053f);
                }
                if(p.Tension>=1){ClearLine(p);continue;}
                if(p.Pull>=1){
                    w.Caught|=1UL<<id;
                    ++p.Landed;
                    ClearLine(p);
                    Announce(w,p.Name+"  ·  "+AddCatch(w,giant));
                }
            }
        }
    }
}
