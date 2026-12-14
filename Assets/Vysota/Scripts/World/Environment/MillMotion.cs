using UnityEngine;

namespace Vysota
{
    public sealed class MillMotion : SceneryMotion
    {
        public Transform Sails;
        internal override void Collect(FarmLayout layout) => Local(Sails,nameof(Sails));
        public override void Sample(float seconds) => Sails.localRotation=Quaternion.Euler(0,0,-seconds*6);
    }
}
