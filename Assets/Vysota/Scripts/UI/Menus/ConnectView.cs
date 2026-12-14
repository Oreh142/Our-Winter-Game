using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class ConnectView : StationScreen
    {
        public Button Cancel;
        public override Selectable InitialSelection => Cancel;
    }
}
