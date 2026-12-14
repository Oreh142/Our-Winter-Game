using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    public sealed class TractorState
    {
        public Vector3 Pos=TractorActions.TractorHome;
        public float Yaw=180, ComboTime;
        public int TowCar, Score, Combo, Best, Multiplier=1, Links, Progress;
        public string Trick="";
    }
}
