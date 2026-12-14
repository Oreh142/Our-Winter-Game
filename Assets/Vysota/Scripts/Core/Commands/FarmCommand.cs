using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public struct FarmCommand
    {
        public Verb Action;
        public ulong Peer;
        public byte Count;
        public ItemStack Source, Destination; // expected cells for PackMove
        public Tool Tool;
        public Vector3 Point; // world space, ground at y=0
        public int Target; // Site or Beast id. 0 for ground.
    }
}
