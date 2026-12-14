using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class Site
    {
        public int Id;
        public SiteKind Kind;
        public Vector3 Pos;
        public Tool Crop;
        public int Tank, Cuts, Table;
        public bool Watered;
        public float Growth; // 0..1, ripe at 1
        public float Cooldown; // depleted stump/scrap, or beacon pulse
    }
}
