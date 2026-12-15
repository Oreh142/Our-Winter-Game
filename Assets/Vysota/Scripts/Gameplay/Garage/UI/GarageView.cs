using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class GarageView : StationScreen
    {
        public TMP_Text Identity,Tip;
        public Button Farm;
        public RectTransform[] Lines;
        public RectTransform Shadow;
        public TMP_Text Count;
        public TMP_Text LocationName;
        public TMP_Text[] Numbers;
        public TMP_Text[] Parking;
        public Button[] TuneCar;
        public Button[] SendHome;
        public Button Purchase;
        public TMP_Text Price;
        public Button Hood;
        public Button Fan;
        public TMP_Text Account;
        public Button VoiceToggle;
    }
}
