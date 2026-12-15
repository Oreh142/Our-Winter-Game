using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public enum Cover : byte { Bare, Grass, Flowers, Bush }

    // Each of 32 x 32 patches has one reproducible anchor and two bits of persistent
    // cover. A wheel track dirties just the affected words in the existing delta.
    public static class Meadow
    {
        public const int Side=32,Count=Side*Side;
        public const float Spread=1.26f;
        static float Pitch=>2*IslandPlots.Radius/Side;
        static uint Mix(uint n)
        {
            unchecked
            {
                n=(n^(n>>16))*0x7feb352dU;
                n=(n^(n>>15))*0x846ca68bU;
                return n^(n>>16);
            }
        }
        public static uint Hash(int seed,int index)=>Mix(unchecked((uint)seed*0x9e3779b1u+(uint)index+17));
        // Neighbouring 4 by 4 cells share a word and a renderer.
        static int Patch(int x,int z)=>((z>>2)*8+(x>>2))*16+(z&3)*4+(x&3);
        public static Vector3 Point(int seed,int index)
        {
            uint n=Hash(seed,index);
            float x=(((index>>4)&7)*4+(index&3)+.17f+.66f*(n&255)/255f)*Pitch-IslandPlots.Radius;
            float z=((index>>7)*4+((index>>2)&3)+.17f+.66f*((n>>8)&255)/255f)*Pitch-IslandPlots.Radius;
            return new Vector3(x,0,z);
        }
        public static Cover At(WorldState w,int i)=>(Cover)((w.Works.Meadow[i>>4]>>((i&15)*2))&3);
        static void Set(WorldState w,int i,Cover cover)
        {
            var words=w.Works.Meadow;
            int shift=(i&15)*2;
            words[i>>4]=(words[i>>4]&~(3<<shift))|((int)cover<<shift);
        }

        public static bool ClearGround(WorldState w,Vector3 at,float laneMargin=0)
        {
            if(Trails.Worn(w,at)||!Farm.Near(at,Vector3.zero,IslandPlots.Radius-1.78f)||w.Layout.OnTrack(at,2.7f)||
                w.Layout.Reserved(at,Spread)||Farm.Near(at,IslandPlan.HomeMill,4.2f)||
                Farm.Near(at,TractorActions.TractorHome,4.2f)||Farm.Near(at,IslandPlan.CartHome,2.65f)||
                IslandPlan.Touch(new Vector3(8.5f,0,3.55f),new Vector2(4,4),at,Spread)||
                BusPier.Reserved(at,Vector2.one*Spread)||
                IslandPlan.Blocked(w,at,Spread)||FishBreeding.PenBlocked(w,at))return false;
            // Keep the well approach, the platform road and the vehicle lanes readable.
            if(Abs(at.x)<2.4f+laneMargin&&at.z is >-18 and <14||Abs(at.z+24.7f)<1.9f+laneMargin&&Abs(at.x)<14)return false;
            foreach(var s in w.Sites)
            {
                float size=s.Kind==SiteKind.Workbench?1.05f:.75f;
                if(IslandPlan.Touch(at,Vector2.one*size,s.Pos,Spread))return false;
            }
            foreach(var pen in w.Nursery.Pens)if(IslandPlan.Touch(at,Vector2.one*FishBreeding.PenHalf,pen.Pos,Spread))return false;
            if(w.Works.HasTractor&&Farm.Near(at,w.Tractor.Pos,2.66f)||w.Works.HasCart&&Farm.Near(at,w.Works.CartAt,2.4f))return false;
            foreach(var car in w.Cars)if(car.Pos.y<2&&Farm.Near(at,car.Pos,3.1f))return false;
            foreach(var p in w.Workers)if(p.Pos.y<2&&Farm.Near(at,p.Pos,p.Flying?3.1f:1.6f))return false;
            return true;
        }
        internal static void Seed(WorldState w)
        {
            for(int i=0;i<Count;i++)
            {
                Vector3 at=Point(w.Seed,i);
                if(!ClearGround(w,at))continue;
                uint n=Hash(w.Seed,i)>>16;
                Set(w,i,(n%12) switch {0=>Cover.Bush,1 or 2 or 3 or 4=>Cover.Flowers,_=>Cover.Grass});
            }
        }
        static int Index(float v)=>Clamp(FloorToInt((v+IslandPlots.Radius)/Pitch),0,Side-1);
        internal static bool HasTallCover(WorldState w,Vector3 at)
        {
            for(int z=Index(at.z-Spread);z<=Index(at.z+Spread);z++)
                for(int x=Index(at.x-Spread);x<=Index(at.x+Spread);x++)
                {
                    int i=Patch(x,z);
                    if(At(w,i) is Cover.Flowers or Cover.Bush&&Farm.Near(Point(w.Seed,i),at,Spread))return true;
                }
            return false;
        }
        internal static void WearDown(WorldState w,Vector3 at)
        {
            int i=Patch(Index(at.x),Index(at.z));
            if(Trails.Worn(w,Point(w.Seed,i)))Set(w,i,Cover.Bare);
        }

        public static void Clear(WorldState w,Vector3 at,Vector2 half)
        {
            Trails.Clear(w,at,half);
            for(int z=Index(at.z-half.y-Spread);z<=Index(at.z+half.y+Spread);z++)
                for(int x=Index(at.x-half.x-Spread);x<=Index(at.x+half.x+Spread);x++)
                {
                    int i=Patch(x,z);
                    if(IslandPlan.Touch(at,half,Point(w.Seed,i),Spread))Set(w,i,Cover.Bare);
                }
        }

        // Test a swept contact patch. Never join disjoint landings, teleports or
        // the path of a car flying overhead.
        static void Wheels(WorldState w,Vector3 at,ref Vector3? last,float radius)
        {
            if(at.y is >.62f or < -.48f){last=null;return;}
            at.y=0;
            var from=last??at;
            last=at;
            if((from-at).sqrMagnitude>64)from=at;
            var line=at-from;
            float inv=1/Max(.0001f,line.sqrMagnitude);
            for(int z=Index(Min(at.z,from.z)-radius);z<=Index(Max(at.z,from.z)+radius);z++)
                for(int x=Index(Min(at.x,from.x)-radius);x<=Index(Max(at.x,from.x)+radius);x++)
                {
                    int i=Patch(x,z);
                    if(At(w,i)!=Cover.Flowers)continue;
                    var pos=Point(w.Seed,i);
                    float t=Clamp01(Vector3.Dot(pos-from,line)*inv);
                    if(Farm.Near(pos,from+line*t,radius))Set(w,i,Cover.Grass);
                }
        }

        internal static void Tick(WorldState w,float previousTime)
        {
            for(int i=0;i<w.Cars.Count;i++)
            {
                var car=w.Cars[i];
                var driver=CrewActions.Driver(w,i+1);
                if(driver!=null||car.Auto)Wheels(w,driver?.Pos??car.Pos,ref car.Wheels,1.57f);
                else car.Wheels=null;
            }
            if(w.Works.HasTractor&&TractorActions.TractorDriver(w)!=null)
                Wheels(w,w.Tractor.Pos,ref w.Tractor.Wheels,1.4f);
            else if(w.Tractor!=null)w.Tractor.Wheels=null;

            int period=IslandPlan.Rules.BloomSeconds;
            int cycle=FloorToInt(w.Time/period);
            // Compare actual clock values. Undoing a step by subtraction can
            // round both samples onto the same boundary and skip germination.
            if(w.Time>=previousTime&&previousTime>=cycle*period)return;
            int tick=unchecked(w.Day*CeilToInt(WorldQuery.DayLength/period)+cycle);
            // Stagger germination across eight groups. Bare patches restore grass first.
            // Grass may bloom again or grow into a bush when the site is still free.
            for(int i=tick&7;i<Count;i+=8)
            {
                var cover=At(w,i);
                uint roll=Hash(unchecked(w.Seed+tick),i)%40;
                if(cover is Cover.Flowers or Cover.Bush)
                {
                    if(roll<(cover==Cover.Bush?4:13))Set(w,i,Cover.Grass);
                    continue;
                }
                if(cover==Cover.Grass&&roll>=8)continue;
                if(!ClearGround(w,Point(w.Seed,i)))continue;
                Set(w,i,cover==Cover.Bare?Cover.Grass:roll<1?Cover.Bush:Cover.Flowers);
            }
        }
    }
}
