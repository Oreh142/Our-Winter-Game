using UnityEngine;

namespace Vysota
{
    public sealed class WindmillView : MechanicView<Windmill>
    {
        public Transform Sails;
        Quaternion rest;
        float angle;

        protected override void CheckParts()
        {
            Local(Sails,nameof(Sails));
            rest=Sails.localRotation;
        }

        protected override void Bound(WorldState world) => angle=State(world).Angle;
        protected override void Draw(Windmill state,MechanicFrame frame)
        {
            angle=state.Turning ? Mathf.LerpAngle(angle,state.Angle,1-Mathf.Exp(-16*frame.Delta)) : state.Angle;
            Sails.localRotation=rest*Quaternion.AngleAxis(-angle,Vector3.forward);
        }

        protected override void Released()
        {
            if(Sails)Sails.localRotation=rest;
        }
    }
}
