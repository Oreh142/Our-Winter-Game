using System;
using UnityEngine;

namespace Vysota
{
    [Serializable]
    [ReplicatedEntity]
    public sealed partial class TractorState
    {
        [NonSerialized] internal Vector3? Wheels;
        [Replicated] private Vector3 _Pos=TractorActions.TractorHome;
        [Replicated] private float _Yaw=180;
        [Replicated] private float _ComboTime;
        [Replicated] private int _TowCar;
        [Replicated] private int _Score;
        [Replicated] private int _Combo;
        [Replicated] private int _Best;
        [Replicated] private int _Multiplier=1;
        [Replicated] private int _Links;
        [Replicated] private int _Progress;
        [Replicated] private string _Trick="";
    }
}
