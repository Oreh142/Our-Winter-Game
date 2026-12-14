#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal Button JobButton(int code)=>page!=Page.Workshop?null:code switch
        {
            8=>WorkshopScreen.deploy[0],9=>WorkshopScreen.buildBench[1],_=>WorkshopScreen.makePart[code]
        };
        internal bool AtTable(int id)=>page==Page.Workshop&&WorkshopScreen.activeTable==id;
    }
}
#endif
