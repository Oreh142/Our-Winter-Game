#if VYSOTA_QA
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal Vector2 PackPoint(int index)=>RectTransformUtility.WorldToScreenPoint(PackScreen.PackCamera,
            PackScreen.packGrid.TransformPoint(PackPresenter.CellCenter(index)));
        internal bool DraggingStack=>PackScreen.grabbed>=0&&PackScreen.packGhost&&PackScreen.packGhost.gameObject.activeInHierarchy;
    }
}
#endif
