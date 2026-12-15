namespace Vysota
{
    // Optional manual control on the example prefab, using the same mode as any new feature.
    public sealed class WindmillMode : InteractionMode
    {
        public override void Input(FarmClient client,Worker p,float dt,bool play)
        {
            if(!play)return;
            var input=client.Inputs;
            if(input.Pressed(Control.Interact))client.Play.Do(FarmObject.Input(p));
            else if(input.Pressed(Control.Primary))client.Play.Do(FarmObject.Input(p,Windmill.Step,1));
            else if(input.Pressed(Control.Secondary))client.Play.Do(FarmObject.Input(p,Windmill.Step,-1));
        }

        public override string Hint(FarmClient client,Worker p) =>
            client.Inputs.Label(Control.Primary)+Loc.Get("Simple.Both")+client.Inputs.Label(Control.Secondary)+Loc.Get("Mill.Controls")+
            client.Inputs.Label(Control.Interact)+Loc.Get("Input.Finish");
    }
}
