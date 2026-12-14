using UnityEngine;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Vysota
{
    sealed partial class SkyFleet
    {
        sealed class Tackle
        {
            public LineRenderer Rod, Line;
            public void Remove()
            {
                if(Rod)Object.Destroy(Rod.gameObject);
                if(Line)Object.Destroy(Line.gameObject);
            }
        }

        LineRenderer Thread(string name,int points,float width,float tip,Color color)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            var l=go.AddComponent<LineRenderer>();
            l.useWorldSpace=true;l.positionCount=points;
            l.startColor=l.endColor=color;
            l.startWidth=width;l.endWidth=tip;
            l.numCornerVertices=1;l.sharedMaterial=filament;
            l.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;l.receiveShadows=false;
            return l;
        }
        static Vector3 HookPoint(Worker p,Vector3 source)
        {
            var side=Quaternion.Euler(0,p.Yaw,0)*new Vector3(p.Passenger?2:-2,1.25f,4);
            return Vector3.Lerp(source,p.Pos+side,p.Pull*.86f);
        }
        void Rig(ref Tackle car,Transform t,Worker p,WorldState w,int side)
        {
            bool visible=p!=null&&(p.Hook!=0||p.Snag!=0||p.Flying&&Abs(p.Pos.y)>1&&w.Phase==Phase.Night);
            if(!visible){
                if(car?.Rod!=null){car.Rod.enabled=false;car.Line.enabled=false;}
                return;
            }
            car??=new Tackle{Rod=Thread("Fishing Rod",7,.087f,.031f,new Color(1,.79f,.35f)),Line=Thread("Line",17,.047f,.081f,Color.white)};
            car.Rod.enabled=true;
            bool foot=!p.Flying;
            float saddle=SkyFishing.Riding(p)?(p.Ride==MountKind.Whale?1.1f:.43f):0;
            Vector3 grip=t.TransformPoint(side*(foot?.25f:saddle>0?.39f:1.03f),1.09f+saddle,.23f);
            Vector3 tip=t.TransformPoint(side*(foot?.84f:2.29f),3.1f+saddle-.73f*p.Tension,2.12f);
            if(foot){
                grip=p.Pos+Quaternion.Euler(0,p.Yaw,0)*new Vector3(.28f,1.15f,.4f);
                tip=grip+Quaternion.Euler(p.Pitch,p.Yaw,0)*new Vector3(.06f,.96f,1.65f);
                if(Eyes&&Eyes.transform.position.y>p.Pos.y&&(Eyes.transform.position-p.Pos).sqrMagnitude<3.8f){
                    grip=Eyes.transform.TransformPoint(.25f,-.35f,.38f);
                    tip=Eyes.transform.TransformPoint(.52f,.46f,1.56f);
                }
            }
            car.Rod.startColor=new Color(.65f,.22f,.04f);
            for(int j=0;j<=6;j++){
                float k=j/6f;
                car.Rod.SetPosition(j,Vector3.Lerp(grip,tip,k)+Vector3.up*(k*(1-k)*(.4f+1.44f*p.Tension)));
            }
            var targetWorker=p.Snag==0?null:WorldQuery.Player(w,p.Snag);
            car.Line.enabled=p.Hook!=0||targetWorker!=null;
            if(!car.Line.enabled)return;
            car.Line.startWidth=targetWorker!=null?.022f:.047f;
            car.Line.endWidth=targetWorker!=null?.024f:.081f;
            var target=targetWorker!=null?targetWorker.Pos+Vector3.up*1.23f:HookPoint(p,SkyFishing.FishAt(w,p.Hook));
            float sag=p.Reeling?.12f:.8f;
            Color tint=p.Tension>.71f?new Color(1,.19f,.04f):p.Bite<=0?new Color(.39f,1,.83f):new Color(1,.84f,.45f);
            car.Line.startColor=car.Line.endColor=tint;
            for(int j=0;j<=16;j++){
                float k=j/16f;
                car.Line.SetPosition(j,Vector3.Lerp(tip,target,k)-Vector3.up*(4*k*(1-k)*(sag+.055f*Sin(k*20+clock*22))));
            }
        }
    }
}
