using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    [System.Serializable]
    public class OfficeBody
    {
        public RectTransform Panel;
        public Button[] Rows,Tasks;
        public TMP_Text[] Names,Metrics;
        public Image[] Stamps,Selection;
        public TMP_Text Tip;
    }

    [System.Serializable]
    public sealed class TractorBayView : OfficeBody
    {
        public RawImage Photo;
        public TMP_Text Mode,Detail,Heading;
        public Button Left,Right,Rotate,Compare,Upgrades;
    }

    public sealed class OfficeView : StationScreen
    {
        public TMP_Text Materials,Status,Category,Columns,PageNumber;
        public Button[] Tabs,Steps;
        public RectTransform Quantity;
        public TMP_Text Amount,Kind,Title,Detail,Footer,Scale;
        public Image Progress,GaugeBack,Medal;
        public Button Previous,Next,Planner;
        public OfficeBody Desk;
        public TractorBayView Bay;
        public OfficeBody Body=>Bay.Panel.gameObject.activeSelf?Bay:Desk;
        public Button[] Rows=>Body.Rows;
        public Button[] Tasks=>Body.Tasks;
        public TMP_Text Tip=>Body.Tip;
    }
}
