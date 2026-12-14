using System;
using UnityEngine;

namespace Vysota
{
    // The World assembly validates prefab ownership without depending on the input assembly.
    public interface IZoneMode {}

    public enum InteractionButton { Interact,Primary,Secondary }
    public enum InteractionGesture { Press,Hold,Repeat }

    [Serializable]
    public struct ZoneAction
    {
        public int Key;
        public InteractionButton Button;
        public InteractionGesture Gesture;
        public ZoneAction(int key,InteractionButton button=InteractionButton.Interact,InteractionGesture gesture=InteractionGesture.Press)
        { Key=key; Button=button; Gesture=gesture; }
    }

    [DisallowMultipleComponent]
    public sealed class InteractionZone : MonoBehaviour
    {
        [Min(1)] public int Key=1;
        [Min(0)] public int Slot;
        public Collider[] Hits=Array.Empty<Collider>();
        public ZoneAction[] Actions=Array.Empty<ZoneAction>();
        public bool Nearby;
        [Min(0)] public float Range;
        public int Priority;
        public MechanicView Owner { get; private set; }

        internal void Collect(MechanicView owner,MechanicPlacement place)
        {
            Owner=owner;
            void Check(bool valid,string field)
            {
                if(!valid)throw new InvalidOperationException(owner.name+" / "+name+" · InteractionZone."+field);
            }
            Check(Actions!=null&&Actions.Length>0,nameof(Actions));
            Check(Hits!=null&&(Hits.Length>0||Nearby),nameof(Hits));
            foreach(var hit in Hits)Check(hit&&hit.GetComponentInParent<MechanicView>(true)==owner,nameof(Hits));
            Check(!place.Bindings.Exists(b=>b.Zone==Key),nameof(Key));
            foreach(var action in Actions)
            {
                Check(place.Settings.Supports(action.Key),nameof(Actions));
                foreach(var definition in place.Settings.Actions)
                    if(definition.Key==action.Key&&definition.EntersMode)
                        Check(owner.GetComponent<IZoneMode>()!=null,"InteractionMode");
                var binding=InteractionBinding.At(action.Key,Key,Slot,Range);
                binding.Offset=place.Frame.Local(transform.position);
                place.Bindings.Add(binding);
            }
        }
        public IServerCall Request(int action) => Requests.Interact(Owner.ObjectId,Key,action,Slot);

        void OnDrawGizmosSelected()
        {
            Gizmos.color=new Color(.18f,.85f,.81f);
            if(Range>0)Gizmos.DrawWireSphere(transform.position,Range);
            if(Hits!=null)foreach(var hit in Hits)if(hit)Gizmos.DrawWireCube(hit.bounds.center,hit.bounds.size);
        }
    }

    // Dynamic models use the same target index. Their identities come from simulation, not Unity instance IDs.
    internal readonly struct InteractionTarget
    {
        public readonly Type Source,OwnerType;
        public readonly int Id,Slot;
        public readonly InteractionZone Zone;
        public readonly Collider Hit;
        public InteractionTarget(Type source,int id,int slot,Collider hit,InteractionZone zone=null,Type type=null)
        { Source=source;OwnerType=type??source;Id=id;Slot=slot;Hit=hit;Zone=zone; }
        public bool Active => Zone ? Zone.isActiveAndEnabled : Hit&&Hit.enabled&&Hit.gameObject.activeInHierarchy;
        public Vector3 Center => Hit?Hit.bounds.center:Zone.transform.position;
    }
}
