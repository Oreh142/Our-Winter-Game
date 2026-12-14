using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class GarageView : StationScreen
    {
        public TMP_Text Identity;
        public TMP_Text Count;
        public Button PreviousLot;
        public TMP_Text LocationName;
        public Button NextLot;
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
