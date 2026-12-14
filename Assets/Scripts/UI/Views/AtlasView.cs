using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class AtlasView : StationScreen
    {
        public TMP_Text Registry;
        public Button Ledger;
        public Image Map;
        public RectTransform[] Islets;
        public Button[] Destinations;
        public Image[] Markers;
        public Image ChartCursor;
        public TMP_Text AtlasHome;
        public Image[] Rows;
        public TMP_Text[] IslandNames;
        public TMP_Text[] Perks;
        public TMP_Text[] IslandStatus;
        public Button[] BuyPlots;
        public TMP_Text SeasonNote;
    }
}
