using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class OptionsView : StationScreen
    {
        public TMP_Text[] SettingNames;
        public TMP_Text[] Values;
        public Button[] Decrease;
        public Button[] Increase;
        public Button Fullscreen;
        public Button Done;
        public override Selectable InitialSelection => Decrease[0];
    }
}
