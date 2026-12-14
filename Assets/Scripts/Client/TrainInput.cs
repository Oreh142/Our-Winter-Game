using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class TrainController
    {
        readonly FarmClient client;
        internal TrainController(FarmClient client) => this.client = client;

        internal Backrooms backrooms;
        internal int railSeat;
        internal float railYaw,railPitch,railLock,seenFall;

        internal void RailState(Worker p)
        {
            if(railSeat==p.RailSeat)return;
            railSeat=p.RailSeat;
            railLock=Time.unscaledTime+.28f;
            client.walk=client.swing=client.uiRefresh=0;
            client.art.HidePreview();client.art.HideHands=false;
            if(railSeat>0){
                client.body.enabled=false;
                railYaw=100;railPitch=10;
                client.sound.Grab();
            }else{
                if(seenFall>0)client.visual.Wake();
                client.Teleport(p);
            }
            seenFall=0;
        }
        internal void RailInput(Worker p,bool play)
        {
            if(!play)return;
            if(p.FallTime>0&&p.FallTime<9.4f)return;
            var look=Application.isFocused?Vector2.ClampMagnitude(client.Inputs.Vector(Control.Look),240)*client.Sensitivity:Vector2.zero;
            if(p.FallTime>0){
                railYaw=Repeat(railYaw+look.x,360);
                railPitch=Clamp(railPitch-look.y,-80,78);
                return;
            }
            railYaw=Clamp(railYaw+look.x,5,220);
            railPitch=Clamp(railPitch-look.y,-56,77);
            if(Time.unscaledTime<railLock)return;
            if(client.Inputs.Pressed(Control.Board)&&p.Pos.x<=15){
                railLock=Time.unscaledTime+.28f;
                client.session.Do(new FarmCommand{Action=Verb.Rail});
            }else if(client.session.World.Dispatch<=0&&client.Inputs.Pressed(Control.Interact)){
                client.session.Do(new FarmCommand{Action=Verb.Use});
            }
        }
        internal static string RailHint(WorldState w,Worker p)
        {
            if(p.Pos.x>15||p.FallTime>0)return "";
            const string exit="F   Сойти";
            if(w.Dispatch>0)return exit;
            var cmd=new FarmCommand{Action=Verb.Use};
            return exit+"     "+(FarmCommands.Ready(w,p.Pack)?"E   ":"")+FarmCommands.Hint(w,p.Id,cmd);
        }
        internal void RailView(WorldState w,Worker p)
        {
            // Both the rendered handrail and the hanging player follow the client's
            // railway clock, including frames between two snapshots.
            if(!client.session.Host)foreach(var q in w.Workers){
                if(q.RailSeat==0)continue;
                if(q.FallTime==0)q.Pos=TrainRiders.Footboard(client.level.TrainPosition.x,q.RailSeat);
                else{
                    float t=client.level.Rail.Elapsed-TrainRiders.ReleaseAt(q.RailSeat);
                    q.FallTime=Max(.001f,t);
                    q.Pos=TrainRiders.FallingBody(Min(q.FallTime,3.2f),q.RailSeat);
                }
            }
            if(p.RailSeat==0)return;
            if(p.FallTime>=3.5f){
                backrooms??=new Backrooms(client.scenery);
                backrooms.Tick(p.FallTime);
                if(seenFall<3.5f){railYaw=0;railPitch=4;}
            }
            if(p.FallTime>0&&seenFall==0)client.art.HideHands=false;
            seenFall=p.FallTime;
            client.visual.Rail(p,railYaw,railPitch,client.level.Rail.Speed);
        }
    }
}
