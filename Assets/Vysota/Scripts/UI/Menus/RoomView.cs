using TMPro;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class RoomView : StationScreen
    {
        public TMP_Text Summary;
        public RawImage Photo;
        public Button Steam, Tcp;
        public override Selectable InitialSelection => Steam;
    }
}
