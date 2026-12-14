using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class PauseView : StationScreen
    {
        public TMP_Text SessionLabel;
        public Button CopySteamId;
        public Button Resume;
        public Button Inventory;
        public override Selectable InitialSelection => Resume;
        public Button Garage;
        public Button Photos;
        public Button Atlas;
        public Button Ledger;
        public Button Settings;
        public Button Leave;
        public TMP_Text TimeStatus;
    }
}
