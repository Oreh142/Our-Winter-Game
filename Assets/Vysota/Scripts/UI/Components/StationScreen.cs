using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public abstract class StationScreen : MonoBehaviour
    {
        public Image Panel;
        public TMP_Text Heading;
        public Button Close;
        public virtual Selectable InitialSelection => Close;
    }
}
