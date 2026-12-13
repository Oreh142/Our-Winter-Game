using UnityEngine;

namespace Vysota
{
    public static partial class Farm
    {
        public const float SlideDuration=.91f;
        static string Slide(WorldState w,Worker p,int side,bool act,out bool ok){
            ok=false;
            if(p.Seat<=0||p.SlideLeft>0||Mathf.Abs(side)!=1)return "";
            int to=p.Seat+side;
            if(to<1||to>4||(to+1)/2!=(p.Seat+1)/2)return "Край скамейки";
            bool occupied=false;
            foreach(var q in w.Workers){
                if(q==p)continue;
                if(q.Seat==to||q.SlideLeft>0&&q.SlideFrom==to){occupied=true;break;}
            }
            ok=true;
            if(!act)return occupied?"Потеснить":"Подвинуться";
            p.SlideFrom=p.Seat;
            p.SlideLeft=SlideDuration;
            // Reserve both places during a shuffle. A failed nudge leaves both seat ids untouched.
            if(!occupied)p.Seat=to;
            return "";
        }
        public static float PushAmount(float t){
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.42f,t));
            float fall=Mathf.SmoothStep(1,0,Mathf.InverseLerp(.63f,.97f,t));
            return rise*fall*(.958f+.042f*Mathf.Sin(36*t));
        }
        public static Vector3 SeatPosition(Worker p,float left){
            var target=SeatPoint(p.Seat);
            if(left<=0||p.SlideFrom==0)return target;
            float t=1-left/SlideDuration;
            if(p.SlideFrom==p.Seat)
                return target+Vector3.right*((p.Seat%2==1?1:-1)*(p.Seat<=2?.363f:.55f)*PushAmount(t));
            // Two short scoots with a pause for the feet to catch up.
            float s=Mathf.SmoothStep(0,1,t*2)*.5f+Mathf.SmoothStep(0,1,t*2-1)*.5f;
            return Vector3.Lerp(SeatPoint(p.SlideFrom),target,s);
        }
        static void BenchTick(WorldState w,float dt){
            foreach(var p in w.Workers){
                if(p.SlideLeft<=0)continue;
                p.SlideLeft=p.Seat>0?Mathf.Max(0,p.SlideLeft-dt):0;
                if(p.SlideLeft==0)p.SlideFrom=0;
            }
        }
    }
}
