using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        Backrooms backrooms;
        int railSeat;
        float railYaw,railPitch,railLock,seenFall;

        void RailState(Worker p)
        {
            if(railSeat==p.RailSeat)return;
            railSeat=p.RailSeat;
            railLock=Time.unscaledTime+.28f;
            walk=swing=uiRefresh=0;
            art.HidePreview();art.HideHands=false;
            if(railSeat>0){
                body.enabled=false;
                railYaw=100;railPitch=10;
                sound.Grab();
            }else{
                if(seenFall>0)visual.Wake();
                Teleport(p);
            }
            seenFall=0;
        }
        void RailInput(Worker p,Keyboard k,Mouse m,bool play)
        {
            if(!play||k==null)return;
            if(p.FallTime>0&&p.FallTime<9.4f)return;
            var look=Application.isFocused&&m!=null?Vector2.ClampMagnitude(m.delta.ReadValue(),240)*Sensitivity:Vector2.zero;
            if(p.FallTime>0){
                railYaw=Repeat(railYaw+look.x,360);
                railPitch=Clamp(railPitch-look.y,-80,78);
                return;
            }
            railYaw=Clamp(railYaw+look.x,5,220);
            railPitch=Clamp(railPitch-look.y,-56,77);
            if(Time.unscaledTime<railLock)return;
            if(k.fKey.wasPressedThisFrame&&p.Pos.x<=15){
                railLock=Time.unscaledTime+.28f;
                session.Do(new FarmCommand{Action=Verb.Rail});
            }else if(session.World.Dispatch<=0&&k.eKey.wasPressedThisFrame){
                session.Do(new FarmCommand{Action=Verb.Use});
            }
        }
        static string RailHint(WorldState w,Worker p)
        {
            if(p.Pos.x>15||p.FallTime>0)return "";
            const string exit="F   Сойти";
            if(w.Dispatch>0)return exit;
            var cmd=new FarmCommand{Action=Verb.Use};
            return exit+"     "+(Farm.Ready(w)?"E   ":"")+Farm.Hint(w,p.Id,cmd);
        }
        void RailView(WorldState w,Worker p)
        {
            // Both the rendered handrail and the hanging player follow the client's
            // railway clock, including frames between two snapshots.
            if(!session.Host)foreach(var q in w.Workers){
                if(q.RailSeat==0)continue;
                if(q.FallTime==0)q.Pos=Farm.Footboard(level.TrainPosition.x,q.RailSeat);
                else{
                    float t=level.Rail.Elapsed-Farm.ReleaseAt(q.RailSeat);
                    q.FallTime=Max(.001f,t);
                    q.Pos=Farm.FallingBody(Min(q.FallTime,3.2f),q.RailSeat);
                }
            }
            if(p.RailSeat==0)return;
            if(p.FallTime>=3.5f){
                backrooms??=new Backrooms(scenery);
                backrooms.Tick(p.FallTime);
                if(seenFall<3.5f){railYaw=0;railPitch=4;}
            }
            if(p.FallTime>0&&seenFall==0)art.HideHands=false;
            seenFall=p.FallTime;
            visual.Rail(p,railYaw,railPitch,level.Rail.Speed);
        }
    }
}
