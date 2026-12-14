using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class TrainController
    {
        readonly FarmClient client;

        readonly StationView station;
        Backrooms backrooms;
        float railYaw=100,railPitch=10,railLock,seenFall;

        internal TrainController(FarmClient client,StationView station)
        {
            this.client=client;
            this.station=station;
            railLock=Time.unscaledTime+.28f;
            client.art.HideHands=false;
            client.sound.Grab();
        }
        internal void Exit(Worker player)
        {
            backrooms?.Dispose();
            if(player!=null&&seenFall>0)client.visual.Wake();
        }

        internal void RailInput(Worker p,bool play)
        {
            if(!play)return;
            if(p.FallTime>0&&p.FallTime<9.4f)return;
            var look=client.LookDelta(240,Time.deltaTime);
            if(p.FallTime>0){
                railYaw=Repeat(railYaw+look.x,360);
                railPitch=Clamp(railPitch-look.y,-80,78);
                return;
            }
            railYaw=Clamp(railYaw+look.x,5,220);
            railPitch=Clamp(railPitch-look.y,-56,77);
            if(Time.unscaledTime<railLock)return;
            if(client.Inputs.Pressed(Control.Secondary)&&station.Frame.Local(p.Pos).x<=15){
                railLock=Time.unscaledTime+.28f;
                client.session.Do(FarmObject.Input(p));
            }else if(client.session.World.Dispatch<=0&&client.Inputs.Pressed(Control.Interact)){
                client.session.Do(FarmObject.Input(p,RailwayStation.Send));
            }
        }
        internal string RailHint(WorldState w,Worker p)
        {
            if(station.Frame.Local(p.Pos).x>15||p.FallTime>0)return "";
            string exit=client.Binding(Control.Secondary)+Loc.Get("Train.GetOff");
            if(w.Dispatch>0)return exit;
            var cmd=FarmObject.Input(p,RailwayStation.Send);
            return exit+"     "+(FarmCommands.Ready(w,p.Pack)?client.Binding(Control.Interact)+"   ":"")+FarmCommands.Hint(w,p.Id,cmd);
        }
        internal void RailView(Worker p)
        {
            if(p.RailSeat==0)return;
            if(p.FallTime>=3.5f){
                backrooms??=new Backrooms(client.scenery);
                backrooms.Tick(p.FallTime);
                if(seenFall<3.5f){railYaw=0;railPitch=4;}
            }
            if(p.FallTime>0&&seenFall==0)client.art.HideHands=false;
            seenFall=p.FallTime;
            client.visual.Rail(p,railYaw,railPitch,station.Motion.Speed,station.Frame.Rotation);
        }
    }
}
