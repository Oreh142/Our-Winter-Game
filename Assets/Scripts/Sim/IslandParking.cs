using UnityEngine;

namespace Vysota
{
    public static class IslandGarages
    {
        // A pair of bays flank the H. Leave the centre open for an approaching pilot.
        public static Vector3 IslandParking(int id,int index)=>
            IslandPlots.IslandPad(id)+new Vector3(index==0?-3.53f:3.53f,0,1.05f);
        public static bool InParking(Vector3 at){
            int id=IslandPlots.IslandAt(at);
            if(id<=0)return false;
            var delta=at-IslandPlots.IslandPad(id);
            return Mathf.Abs(Mathf.Abs(delta.x)-3.53f)<1.68f&&Mathf.Abs(delta.z-1.05f)<2.84f;
        }
        internal static bool ChooseBay(WorldState w,int slot,int id,out Vector3 point){
            point=default;
            if(!IslandPlots.Owned(w,id))return false;
            if(id==0)return CrewActions.FreeBay(w,slot,out point);
            for(int i=0;i<2;i++){
                point=IslandParking(id,i);
                // Earlier saves can have crops or machines on a new parking space.
                bool blocked=false;
                foreach(var site in w.Sites){
                    Vector3 d=site.Pos-point;
                    if(Mathf.Abs(d.x)<1.68f&&Mathf.Abs(d.z)<2.84f){blocked=true;break;}
                }
                if(!blocked&&!CrewActions.CarConflict(w,slot,point)&&
                    (w.Tractor.TowCar==slot||Mathf.Abs(w.Tractor.Pos.y)>3||!Farm.Near(w.Tractor.Pos,point,2.8f)))
                    return true;
            }
            return false;
        }
        internal static Vector3 ReturnBay(WorldState w,int slot){
            var car=w.Cars[slot-1];
            if(ChooseBay(w,slot,car.BaseIsland,out var dest))return dest;
            return CrewActions.FreeBay(w,slot,out dest)?dest:CrewActions.Parking(slot);
        }
    }
}
