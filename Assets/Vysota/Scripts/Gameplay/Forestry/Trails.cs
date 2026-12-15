using System;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Vysota
{
    // Sparse 16 x 16 patches. Each word holds eight saturating wear counters.
    [Serializable,ReplicatedEntity]
    public sealed partial class TrailTile
    {
        [EntityId] public int Id;
        [Replicated] private TrackedInts _Wear=new(32);
    }

    public static class Trails
    {
        public const int Size=16, Across=8, Side=Size*Across;
        public static float Pitch=>2*IslandPlots.Radius/Side;
        public static int Threshold=>GameRules.Current.Harvest.TrailPasses;
        static int Cell(float point)=>Clamp(FloorToInt((point+IslandPlots.Radius)/Pitch),0,Side-1);
        public static V Point(int x,int z)=>new((x+.5f)*Pitch-IslandPlots.Radius,0,(z+.5f)*Pitch-IslandPlots.Radius);
        static int Number(int x,int z)=>(z/Size)*Across+x/Size+1;
        static int Word(int x,int z)=>(z%Size)*2+(x%Size)/8;

        static TrailTile Tile(WorldState w,int x,int z)
        {
            int id=Number(x,z);
            foreach(var tile in w.Trails)if(tile.Id==id)return tile;
            return null;
        }
        public static int Wear(WorldState w,int x,int z)
        {
            if((uint)x>=Side||(uint)z>=Side)return 0;
            var tile=Tile(w,x,z);
            return tile==null?0:(tile.Wear[Word(x,z)]>>((x&7)*4))&15;
        }
        static void Put(WorldState w,int x,int z,int value)
        {
            var tile=Tile(w,x,z);
            if(tile==null)
            {
                if(value==0)return;
                tile=new TrailTile{Id=Number(x,z)};
                w.Trails.Add(tile);
            }
            int index=Word(x,z),shift=(x&7)*4;
            tile.Wear[index]=(tile.Wear[index]&~(15<<shift))|(value<<shift);
        }
        public static bool Worn(WorldState w,V point)=>Wear(w,Cell(point.x),Cell(point.z))>=Threshold;

        internal static void Clear(WorldState w,V point,Vector2 half)
        {
            if(w.Trails.Count==0)return;
            for(int z=Cell(point.z-half.y-.35f);z<=Cell(point.z+half.y+.35f);z++)
                for(int x=Cell(point.x-half.x-.35f);x<=Cell(point.x+half.x+.35f);x++)Put(w,x,z,0);
        }

        static bool Soil(WorldState w,V at)
        {
            if(!Farm.Near(at,V.zero,IslandPlots.Radius-1.3f)||w.Layout.OnTrack(at,2.8f)||
                IslandPlan.Blocked(w,at,.4f)||IslandPlan.Touch(new V(8.5f,0,3.5f),Vector2.one*3.3f,at,.4f))return false;
            foreach(var s in w.Sites)
                if(s.Kind is SiteKind.Tilled or SiteKind.Plot&&IslandPlan.Touch(s.Pos,Vector2.one*.74f,at,.38f))return false;
            return true;
        }

        static void Pass(WorldState w,V from,V to,float width)
        {
            V line=to-from;
            if(line.sqrMagnitude==0||line.sqrMagnitude>36)return;
            float inv=1/line.sqrMagnitude;
            for(int z=Cell(Min(from.z,to.z)-width);z<=Cell(Max(from.z,to.z)+width);z++)
            for(int x=Cell(Min(from.x,to.x)-width);x<=Cell(Max(from.x,to.x)+width);x++)
            {
                V at=Point(x,z);
                // Count entering a patch once, regardless of frame rate or time stopped.
                if((at-from).sqrMagnitude<=width*width)continue;
                V closest=from+line*Clamp01(V.Dot(at-from,line)*inv);
                if((at-closest).sqrMagnitude>width*width)continue;
                int old=Wear(w,x,z);
                if(old==15||!Soil(w,at))continue;
                Put(w,x,z,old+1);
                if(old+1==Threshold)Meadow.WearDown(w,at);
            }
        }

        internal static void Tick(WorldState w,float previous)
        {
            // Decay on the game calendar, never on the wall clock.
            if(previous>w.Time&&w.Day%GameRules.Current.Harvest.TrailFadeDays==0)
                foreach(var tile in w.Trails)
                    for(int i=0;i<tile.Wear.Count;i++)
                    {
                        int next=0;
                        for(int s=0;s<32;s+=4)next|=Max(0,((tile.Wear[i]>>s)&15)-1)<<s;
                        tile.Wear[i]=next;
                    }
            foreach(var p in w.Workers)
            {
                if(p.Hp<=0||p.Passenger||p.HookedBy!=0||p.DropSpeed>0||p.Pos.y is >.11f or < -.12f||
                    p.Activity!=0&&!p.AtWheel||!Farm.Near(p.Pos,V.zero,IslandPlots.Radius))
                {p.TrackStart=null;continue;}
                var at=new V(p.Pos.x,0,p.Pos.z);
                if(p.TrackStart is V from)Pass(w,from,at,p.AtWheel?1.36f:.79f);
                p.TrackStart=at;
            }
        }
    }
}
