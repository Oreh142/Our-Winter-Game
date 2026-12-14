using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class LinkView : StationScreen
    {
        public Image AddressFrame;
        public TMP_Text AddressText;
        public TMP_Text Placeholder;
        public Button JoinSteam;
        public Button JoinTcp;
        public override Selectable InitialSelection => JoinSteam;
    }
}
