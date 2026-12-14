using UnityEngine;

namespace Vysota
{
    [RequireComponent(typeof(StationView))]
    public sealed class TrainMode : InteractionMode
    {
        TrainController controls;
        public override ControlContext Context => ControlContext.Vehicle;
        public override void Enter(FarmClient client,Worker p) => controls=new TrainController(client,GetComponent<StationView>());
        public override void Input(FarmClient client,Worker p,float dt,bool play) => controls.RailInput(p,play);
        public override void Draw(FarmClient client,Worker p) => controls.RailView(p);
        public override string Hint(FarmClient client,Worker p) => controls.RailHint(client.Play.World,p);
        public override void Exit(FarmClient client,Worker p)
        {
            controls.Exit(p);
            controls=null;
        }
    }
}
