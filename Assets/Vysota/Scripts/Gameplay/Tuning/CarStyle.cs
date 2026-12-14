using System;

namespace Vysota
{
    // One bit per purchased part and one three-bit selector per fitting.
    // IDs are saved and sent over the wire. Append options within a group,
    // never reorder the existing ones. Option zero is always free to restore.
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class CarStyle
    {
        [Replicated] private ulong _Collection;
        [Replicated] private uint _Installed;
        public bool Owns(int id)=>CarParts.Valid(id)&&((id&7)==0||(Collection&(1UL<<id))!=0);
        public int Current(int group)=>CarParts.Choice(Installed,group);
        public uint TryOn(int id)
        {
            if(!CarParts.Valid(id))return Installed;
            int shift=3*(id>>3);
            return Installed&~(7u<<shift)|(uint)(id&7)<<shift;
        }
    }
}
