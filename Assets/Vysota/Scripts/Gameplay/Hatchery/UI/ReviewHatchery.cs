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
        internal Button PenControl(IServerCall action,int index)
        {
            if(page!=Page.Hatchery)return null;
            return action switch
            {
                BuildPenRequest =>HatcheryScreen.fishCards[index].Build,
                StockRequest =>HatcheryScreen.fishCards[index].Tame,
                FeedRoeRequest =>HatcheryScreen.roeFeed,
                SellRoeRequest =>HatcheryScreen.roeSale,
                _=>HatcheryScreen.yardRemove
            };
        }
    }
}
#endif
