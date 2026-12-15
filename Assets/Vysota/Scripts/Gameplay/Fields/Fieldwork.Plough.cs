using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public static partial class Fieldwork
    {
        public static int FreeBeds(WorldState w)
        {
            int free=IslandPlan.Rules.MaxBeds;
            foreach(var site in w.Sites)
                if((site.Kind is SiteKind.Plot or SiteKind.Tilled)&&--free<=0)return 0;
            return free;
        }
        public static bool BedsFull(WorldState w)=>FreeBeds(w)==0;

        internal static void Till(WorldState w,V at)
        {
            Meadow.Clear(w,at,Vector2.one*(RowWidth*.5f));
            Farm.Add(w,SiteKind.Tilled,at);
        }

        // The plough works behind the wheels. Ignore its own tractor when projecting
        // future cells, but keep the same protection as the hoe for every other object.
        public static bool OpenForPlough(WorldState w,V at)=>Farm.CanPlace(w,at,true);

        // Grid axes are exact even at 180/270 degrees. A double pass straddles a
        // cell boundary. The wheels, ground markers and shares use the same lane.
        public readonly struct Furrow
        {
            readonly V forward,right;
            readonly int width;
            public Furrow(float yaw,int width)
            {
                this.width=width;
                forward=(RoundToInt(yaw/90)&3) switch
                {
                    0=>V.forward,1=>V.right,2=>V.back,_=>V.left
                };
                right=new V(forward.z,0,-forward.x);
            }
            public float Along(V point)=>V.Dot(point,forward)/RowWidth;
            float Lane(V point)
            {
                float side=V.Dot(point,right)/RowWidth;
                if(width!=2)return Round(side);
                // On a tie, pick the same two cells even on the return trip.
                return right.x+right.z>0?Floor(side)+.5f:Ceil(side)-.5f;
            }
            public bool HasRoomAhead(WorldState w,V point)
            {
                int start=CeilToInt(Along(point));
                for(int j=0;j<3;j++)
                for(int i=0;i<width;i++)
                    if(OpenForPlough(w,Cell(point,start+j,i)))return true;
                return false;
            }
            public float Error(V point)=>Lane(point)*RowWidth-V.Dot(point,right);
            public V Cell(V point,int row,int blade)
            {
                float across=Lane(point)+blade-(width-1)*.5f;
                return WorldQuery.Snap((forward*row+right*across)*RowWidth);
            }
        }

        static void Plough(WorldState w,Worker p,V start,V end)
        {
            var a=w.Works;
            var line=new Furrow(p.Yaw,a.Width);
            float from=line.Along(start),to=line.Along(end);
            if(to<=from)return;
            // Intersect every crossed grid centre once, including packet-sized
            // steps. While steering onto the line the hitch swings to the other
            // side of the wheels, so use the guided lane instead of digging a spur.
            bool guided=a.Assist&&Guide(w,p.Pos,p.Yaw,out _,out _);
            for(int row=CeilToInt(from);row<=FloorToInt(to);row++)
            {
                var pivot=guided?p.Pos:V.Lerp(start,end,(row-from)/(to-from));
                for(int i=0;i<a.Width;i++)
                {
                    var at=line.Cell(pivot,row,i);
                    if(!OpenForPlough(w,at))continue;
                    if(BedsFull(w))return;
                    Till(w,at);
                }
            }
        }
    }
}
