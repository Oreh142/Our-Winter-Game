using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class FishPen
    {
        public int Id;
        public Vector3 Pos;
        public MountKind Kind;
    }
}
