using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class TuningView : StationScreen
    {
        public Button[] Actions;
        public TMP_Text StyleCar;
        public TMP_Text StyleCash;
        public Image[] GroupTick;
        public Image[] OptionTick;
        public Image[] FittingSwatch;
        public TMP_Text[] FittingNames;
        public TMP_Text[] FittingStates;
        public RectTransform TuningImage;
        public TMP_Text Fitting;
    }
}
