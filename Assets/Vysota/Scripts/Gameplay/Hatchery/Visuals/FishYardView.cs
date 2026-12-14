using UnityEngine;

namespace Vysota
{
    public sealed class FishYardView : MechanicView<FishYard>
    {
        public MountKind Kind;
        public Transform Lamps;
        public Transform[] Places;

        protected override MechanicPlacement Placement()
        {
            Local(Lamps,nameof(Lamps));
            Require(Kind is MountKind.Spark or MountKind.Whale,nameof(Kind));
            Require(Places!=null && Places.Length>0,nameof(Places));
            var yard=new HomeYard {Kind=Kind,Gate=Anchor};
            foreach(var place in Places)
            {
                Local(place,nameof(Places));
                Require(!yard.Places.Exists(p=>p.Pos.Equals(place.position)),"Duplicate pen slot");
                yard.Places.Add(FarmAnchor.At(place.position,place.eulerAngles.y));
            }
            return FishYard.Place(yard);
        }
    }
}
