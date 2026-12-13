using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // Altitudes in the flight model are clearance above the farm plane. Outside
    // the rim the underside is a cone ending 18 m below the fields (FarmLevel).
    static class FlightSpace
    {
        static readonly Collider[] close=new Collider[48];
        static float Radius(Vector3 pos)=>Sqrt(pos.x*pos.x+pos.z*pos.z);
        static float Underside(float r)=>-19.8f+Min(r,32)*.525f;
        static bool Obstacle(Vector3 center,Vector3 half,Quaternion rotation,Transform ignore)
        {
            int n=Physics.OverlapBoxNonAlloc(center,half,close,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++){
                var c=close[i];
                if(c.transform==ignore||c is MeshCollider&&c.name=="Ground")continue;
                return true;
            }
            return false;
        }

        public static bool Road(Vector3 position,float heading,Transform own)
        {
            return Farm.FlatGround(position)&&
                !Obstacle(position+Vector3.up*.84f,new Vector3(.89f,.69f,1.98f),Quaternion.Euler(0,heading,0),own);
        }

        public static void Move(Worker p,Transform car,ref Vector3 velocity,float dt)
        {
            float range=Farm.Riding(p)?50:45;
            float top=p.Ride==MountKind.Whale?45:34;
            var pos=p.Pos;
            var to=pos+velocity*dt;
            var xz=Vector2.ClampMagnitude(new Vector2(to.x,to.z),range);
            to.x=xz.x;to.z=xz.y;
            float edge=p.Ride==MountKind.Whale?38:35;
            float r=xz.magnitude;
            if(pos.y>=0){
                if(r<edge)to.y=Max(0,to.y);
                if(to.y<10&&r<33){
                    var size=Farm.Riding(p)?new Vector3(.68f,.57f,.9f):new Vector3(.87f,.69f,1.86f);
                    var rot=Quaternion.Euler(0,p.Yaw,0);
                    bool Block(Vector3 test)=>Obstacle(test+Vector3.up*(size.y+.13f),size,rot,car);
                    if(Block(to)){
                        // Slide along buildings. Climbing must always be possible,
                        // even when a mount was called right beside a fence.
                        if(!Block(new Vector3(pos.x,to.y,to.z)))to.x=pos.x;
                        else if(!Block(new Vector3(to.x,to.y,pos.z)))to.z=pos.z;
                        else {to.x=pos.x;to.z=pos.z;to.y=Max(pos.y,to.y);}
                    }
                }
            }else if(r<edge){
                float roof=Underside(r)-(edge-32);
                if(pos.y>roof+.01f){
                    if(r>.01f){to.x*=edge/r;to.z*=edge/r;}
                    else {to.x=pos.x;to.z=pos.z;}
                }else to.y=Min(roof,to.y);
            }
            to.y=Clamp(to.y,-29,top);
            // Drop residual speed at a hard limit so reversing feels immediate.
            if(dt>.00001f)velocity=(to-pos)/dt;
            p.Pos=to;
        }
        public static Vector3 CameraOutside(Vector3 anchor,Vector3 goal)
        {
            for(int i=1;i<=16;i++){
                var at=Vector3.Lerp(anchor,goal,i/16f);
                float r=Radius(at);
                if(r<32.5f&&at.y>Underside(r)&&at.y<.5f)
                    return Vector3.Lerp(anchor,goal,(i-1)/16f);
            }
            return goal;
        }
        public static bool Dismount(Worker p,float yaw,out Vector3 at)
        {
            var origin=p.Pos;origin.y=0;
            float start=yaw+(p.Passenger?90:-90);
            for(int i=0;i<16;i++){
                float angle=start+(i%2==0?i:-i)*11.25f;
                var dir=Quaternion.Euler(0,angle,0)*Vector3.forward;
                at=origin+dir*(i<3?1.88f:2.95f);
                if(Farm.FlatGround(at)&&!Obstacle(at+Vector3.up*.97f,new Vector3(.39f,.86f,.39f),Quaternion.identity,null))return true;
            }
            at=origin;
            return Farm.Riding(p);
        }
    }
}
