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
        internal Button PenControl(Verb action,int index)
        {
            if(page!=Page.Hatchery)return null;
            return action switch
            {
                Verb.BuildPen=>HatcheryScreen.fishCards[index].Build,
                Verb.Stock=>HatcheryScreen.fishCards[index].Tame,
                Verb.FeedRoe=>HatcheryScreen.roeFeed,
                Verb.SellRoe=>HatcheryScreen.roeSale,
                _=>HatcheryScreen.yardRemove
            };
        }
    }
}
#endif
