using System.Collections.Generic;
using UnityEngine;
using Cell=UnityEngine.Vector2Int;

namespace Vysota
{
    public sealed partial class FarmArt
    {
        // Grid neighbours are visual only. Sowing, watering, picking and levelling
        // keep the same individual sites, colliders and ids, including on guests.
        const int LeftBank=1,RightBank=2,BackBank=4,FrontBank=8,Turned=16;
        readonly Dictionary<Cell,int> occupiedBeds=new();
        readonly Dictionary<int,int> connections=new();
        int bedSiteCount=-1,bedSequence=-1;

        void LinkBeds(WorldState w)
        {
            // Sites may be removed, but new sites always advance NextId. A crop
            // changing between Plot and Tilled does not change any connections.
            if(bedSiteCount==w.Sites.Count&&bedSequence==w.NextId)return;
            bedSiteCount=w.Sites.Count;bedSequence=w.NextId;
            occupiedBeds.Clear();
            connections.Clear();
            float step=WorldQuery.Grid;
            foreach(var s in w.Sites)
            {
                if(s.Kind is not (SiteKind.Plot or SiteKind.Tilled))continue;
                var p=WorldQuery.Snap(s.Pos);
                if((p-s.Pos).sqrMagnitude>.001f)continue;
                occupiedBeds[new Cell(Mathf.RoundToInt(p.x/step),Mathf.RoundToInt(p.z/step))]=s.Id;
            }
            foreach(var pair in occupiedBeds)
            {
                var cell=pair.Key;
                int west=Span(cell,Cell.left),east=Span(cell,Cell.right);
                int south=Span(cell,Cell.down),north=Span(cell,Cell.up);
                bool across=west+east>north+south;
                connections[pair.Value]=across
                    ?Turned|Links(north,south,west,east)
                    :Links(west,east,south,north);
            }
        }

        int Span(Cell cell,Cell direction)
        {
            int count=0;
            while(count<4&&occupiedBeds.ContainsKey(cell+direction*(count+1)))count++;
            return count;
        }

        static int Links(int left,int right,int back,int front)=>
            (left>0?LeftBank:0)|(right>0?RightBank:0)|(back>0?BackBank:0)|(front>0?FrontBank:0);

        void MatchSoil(Puppet v,Site s)
        {
            connections.TryGetValue(s.Id,out int mask);
            int code=v.status*32+mask;
            if(v.soilCode==code)return;
            v.soilCode=code;
            v.body.localRotation=(mask&Turned)!=0?Quaternion.Euler(0,90,0):Quaternion.identity;
            v.skin.sharedMesh=BedMesh(v.status,s,mask&15);
        }

        Mesh BedMesh(int status,Site s,int links)
        {
            var crop=status==6?Tool.Empty:s.Crop;
            return Shape(3100+status*16+links,"Furrows",m=>Soil(m,s.Watered,crop,links));
        }
    }
}
