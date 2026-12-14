namespace Vysota
{
    public sealed class WellMode : InteractionMode
    {
        WellController controls;
        public override ControlContext Context => ControlContext.UI;
        public override void Enter(FarmClient client,Worker p) => controls=new WellController(client,p);
        public override void Input(FarmClient client,Worker p,float dt,bool play)
        {
            if(play)controls.Pump(p,dt);
        }
        public override string Hint(FarmClient client,Worker p) => "";
        public override void Exit(FarmClient client,Worker p)
        {
            controls=null;
            client.ui.WellScreen.HideWell();
            if(p==null)return;
            client.Resume();
            client.visual.Impulse(.28f);
            if(p.Water==WorldQuery.WaterCapacity)client.sound.Water();
        }
    }
}
