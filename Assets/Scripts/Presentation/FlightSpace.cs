using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    // Keep the camera and aircraft outside the same seven convex terrain hulls.
    // Every deck lies on y=0, including plots the crew has yet to purchase.
    public static class FlightSpace
    {
        static readonly Collider[] close=new Collider[48];
        static float Underside(int id,float distance)
        {
            float radius=IslandPlots.IslandRadius(id);
            if(id==0)return -18+Min(distance,32)*.525f;
            float fraction=Clamp01(distance/radius);
            // The lower contour encloses both the stratified rock and its hanging roots.
            return -2.6f-radius*.63f*(1-Pow(fraction,1.8f));
        }

        static int Hull(Vector3 at,float margin,out float radial)
        {
            for(int id=0;id<=IslandPlots.IslandCount;id++)
            {
                Vector3 d=at-IslandPlots.IslandCenter(id);
                float reach=IslandPlots.IslandRadius(id)+margin;
                float rr=d.x*d.x+d.z*d.z;
                if(rr>=reach*reach)continue;
                radial=Sqrt(rr);
                return id;
            }
            radial=0;
            return -1;
        }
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
            return CrewActions.FlatGround(position)&&
                !Obstacle(position+Vector3.up*.84f,new Vector3(.89f,.69f,1.98f),Quaternion.Euler(0,heading,0),own);
        }

        public static void Move(WorldState w,Worker p,Transform car,ref Vector3 velocity,float dt)
        {
            if(dt<=.00001f)return;
            var start=p.Pos;
            bool whale=p.Ride==MountKind.Whale;
            var size=SkyFishing.Riding(p)?new Vector3(.68f,.57f,.9f):new Vector3(.87f,.69f,1.86f);
            var rotation=Quaternion.Euler(0,p.Yaw,0);
            bool Block(Vector3 test)=>Obstacle(test+Vector3.up*(size.y+.13f),size,rotation,car);
            float clearance=whale?5.8f:2.8f;
            var travel=velocity*dt;
            int count=Clamp(CeilToInt(travel.magnitude/.65f),1,96);
            for(int step=0;step<count;step++)
            {
                var pos=p.Pos;
                var to=pos+travel/count;
                var xz=Vector2.ClampMagnitude(new Vector2(to.x,to.z),IslandPlots.FlightLimit);
                to.x=xz.x;to.z=xz.y;
                to.y=Clamp(to.y,-34,whale?45:34);
                int id=Hull(to,clearance,out float r);
                if(id>=0)
                {
                    float rim=IslandPlots.IslandRadius(id)+clearance;
                    if(pos.y>=0)
                    {
                        // Unpurchased land permits overflight. Approach the minimum
                        // clearance gradually instead of teleporting at the rim.
                        float height=IslandPlots.Owned(w,id)?0:Min(3.8f,(rim-r)*.63f);
                        to.y=Max(height,to.y);
                        if(to.y<18&&Block(to))
                        {
                            if(!Block(new Vector3(pos.x,to.y,to.z)))to.x=pos.x;
                            else if(!Block(new Vector3(to.x,to.y,pos.z)))to.z=pos.z;
                            else {to.x=pos.x;to.z=pos.z;to.y=Max(pos.y,to.y);}
                        }
                    }
                    else
                    {
                        float roof=Underside(id,Max(0,r-clearance))-(whale?5.4f:2.65f);
                        if(pos.y>roof+.02f)
                        {
                            // A shallow side impact should slide around the perimeter.
                            // Under the slope, stop horizontal travel but allow descent.
                            var c=IslandPlots.IslandCenter(id);
                            float dx=pos.x-c.x,dz=pos.z-c.z;
                            if(r>.01f&&dx*dx+dz*dz>=rim*rim-.02f)
                            {
                                to.x=c.x+(to.x-c.x)*(rim+.006f)/r;
                                to.z=c.z+(to.z-c.z)*(rim+.006f)/r;
                            }
                            else {to.x=pos.x;to.z=pos.z;to.y=Min(pos.y,to.y);}
                        }
                        else to.y=Min(roof,to.y);
                    }
                }
                p.Pos=to;
            }
            var actual=(p.Pos-start)/dt;
            // A parcel's minimum overflight height must not impart lift to an
            // aircraft after it has crossed the approach ramp.
            actual.y=Clamp(actual.y,Min(0,velocity.y),Max(0,velocity.y));
            velocity=actual;
        }
        public static Vector3 CameraOutside(Vector3 anchor,Vector3 goal)
        {
            for(int i=1;i<=16;i++){
                var at=Vector3.Lerp(anchor,goal,i/16f);
                int id=Hull(at,.52f,out float r);
                if(id>=0&&at.y>Underside(id,r)-.55f&&at.y<.5f)
                    return Vector3.Lerp(anchor,goal,(i-1)/16f);
            }
            return goal;
        }
        // A cut line or a jump can put the worker above a fence, tree or parked car.
        // Resolve the landing against the local scene before enabling the controller.
        public static Vector3 Landing(Vector3 origin){
            int island=IslandPlots.IslandAt(origin);
            for(int ring=0;ring<=6;ring++){
                int count=ring==0?1:ring*6;
                for(int i=0;i<count;i++){
                    float a=i*2*PI/count;
                    Vector3 at=origin+new Vector3(Cos(a),0,Sin(a))*(ring*.65f);
                    if(IslandPlots.IslandAt(at)!=island||!CrewActions.FlatGround(at))continue;
                    if(!Obstacle(at+Vector3.up*.97f,new Vector3(.35f,.86f,.35f),Quaternion.identity,null))return at;
                }
            }
            return island>0?IslandPlots.IslandCenter(island):new Vector3(0,0,-4);
        }
        public static bool Dismount(Worker p,float yaw,out Vector3 at)
        {
            var origin=p.Pos;origin.y=0;
            float start=yaw+(p.Passenger?90:-90);
            for(int i=0;i<16;i++){
                float angle=start+(i%2==0?i:-i)*11.25f;
                var dir=Quaternion.Euler(0,angle,0)*Vector3.forward;
                at=origin+dir*(i<3?1.88f:2.95f);
                if(CrewActions.FlatGround(at)&&!Obstacle(at+Vector3.up*.97f,new Vector3(.39f,.86f,.39f),Quaternion.identity,null))return true;
            }
            at=origin;
            return SkyFishing.Riding(p);
        }
    }
}
