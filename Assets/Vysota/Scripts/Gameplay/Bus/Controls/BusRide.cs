using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    internal sealed class BusRide : IInteractionMode
    {
        public ControlContext Context => ControlContext.Character;
        public bool Inventory => false;
        public void Enter(FarmClient client,Worker p) {}
        public void Sync(FarmClient client,Worker p) {}
        public void Exit(FarmClient client,Worker p) {}
        public string Hint(FarmClient client,Worker p) => "";

        public void Input(FarmClient client,Worker p,float dt,bool play)
        {
            if(!play)return;
            var look=client.LookDelta(315,dt);
            p.Yaw=Repeat(p.Yaw+look.x,360);
            p.Pitch=Clamp(p.Pitch-look.y,-78,80);
        }

        public void Draw(FarmClient client,Worker p)
        {
            var run=BusTrip.Active(client.Play.World);
            float time=client.level.One<BusMotion>().Clock;
            var ride=run.Rider(p,time);
            var cabin=run.Vehicle(time).rotation;
            float bob=client.Motion*(.008f*Sin(time*8)+.029f*ride.Walk*Sin(time*20));
            var eye=ride.Position+cabin*Vector3.up*(1.64f-.36f*ride.Sit+bob);
            var aim=cabin*Quaternion.Euler(p.Pitch,p.Yaw-run.Yaw,0);
            client.cam.transform.SetPositionAndRotation(eye,aim);
            client.cam.fieldOfView=GameConfig.Active.Camera.OnFoot+6*ride.Sit;
        }
    }
}
