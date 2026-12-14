using UnityEngine;

namespace Vysota
{
    public static class BenchSeats
    {
        public static float SlideDuration => GameRules.Current.Workers.SlideDuration;
        public static float BumpDuration => GameRules.Current.Workers.BumpDuration;
        public static float ContactAt => GameRules.Current.Workers.ContactAt;
        public static Worker BumpingNeighbour(WorldState w,Worker p){
            if(p.Seat==0)return null;
            foreach(var q in w.Workers)
                if(q!=p&&q.SlideLeft>0&&q.SlideFrom==q.Seat&&q.Seat>0&&
                    (q.Seat+1)/2==(p.Seat+1)/2&&q.Bumped==p.Id)return q;
            return null;
        }
        internal static string Slide(WorldState w,Worker p,int side,bool act,out bool ok){
            ok=false;
            if(p.Seat<=0||p.SlideLeft>0||Mathf.Abs(side)!=1)return "";
            int to=p.Seat+side;
            if(to<1||to>w.Layout.Benches.Count*2||(to+1)/2!=(p.Seat+1)/2)return Loc.Get("Bench.Edge");
            Worker neighbour=null;
            foreach(var q in w.Workers){
                if(q==p)continue;
                if(q.Seat!=to)continue;
                if(q.SlideLeft>0)return Loc.Get("Bench.Wait");
                neighbour=q;break;
            }
            bool occupied=neighbour!=null;
            ok=true;
            if(!act)return occupied?Loc.Get("Bench.Nudge"):Loc.Get("Bench.Slide");
            p.SlideFrom=p.Seat;
            p.Bumped=neighbour?.Id??0;
            p.SlideLeft=occupied?BumpDuration:SlideDuration;
            // Reserve both places during a shuffle. A failed nudge leaves both seat ids untouched.
            if(!occupied)p.ActivitySlot=to;
            return "";
        }
        public static float PushAmount(float t){
            // Plant both feet, shift the torso in, then bounce back without changing seats.
            float windup=Mathf.SmoothStep(0,-.16f,Mathf.InverseLerp(0,.125f,t));
            float lunge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.125f,ContactAt,t));
            float rebound=Mathf.SmoothStep(0,1,Mathf.InverseLerp(ContactAt,.59f,t));
            return Mathf.Lerp(windup,1,lunge)*(1-rebound);
        }
        public static Vector3 SeatPosition(WorldState w,Worker p,float left){
            var bench=w.Layout.Seat(p.Seat);
            var target=bench.Point(p.Seat);
            if(left<=0||p.SlideFrom==0)return target;
            float t=1-left/SlideDuration;
            if(p.SlideFrom==p.Seat)
                return target+bench.Axis*((p.Seat%2==1?1:-1)*(bench.Lookout?.367f:.556f)*PushAmount(1-left/BumpDuration));
            // Two short scoots with a pause for the feet to catch up.
            float s=Mathf.SmoothStep(0,1,t*2)*.5f+Mathf.SmoothStep(0,1,t*2-1)*.5f;
            return Vector3.Lerp(bench.Point(p.SlideFrom),target,s);
        }
        internal static void BenchTick(WorldState w,float dt){
            foreach(var p in w.Workers){
                if(p.SlideLeft<=0)continue;
                p.SlideLeft=p.Seat>0?Mathf.Max(0,p.SlideLeft-dt):0;
                if(p.SlideLeft==0){p.SlideFrom=0;p.Bumped=0;}
            }
        }
    }
}
