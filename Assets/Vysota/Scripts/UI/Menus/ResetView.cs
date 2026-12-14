using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class ResetView : StationScreen
    {
        public Button Create;
        public Button Cancel;
        public TMP_Text Warning;
        public RawImage Photo;
        public override Selectable InitialSelection => Cancel;
    }
}
