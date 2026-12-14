using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class TitleView : StationScreen
    {
        public RectTransform TitlePanel;
        public Button Begin;
        public override Selectable InitialSelection => Begin;
        public Button Multiplayer;
        public Button NewFarm;
        public Button Settings;
        public Button Quit;
        public Button Help;
        public RectTransform StationPlaque;
    }
}
