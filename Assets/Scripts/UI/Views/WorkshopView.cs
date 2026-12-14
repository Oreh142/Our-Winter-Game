using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class WorkshopView : StationScreen
    {
        public TMP_Text WorkStatus;
        public TMP_Text WorkWallet;
        public TMP_Text[] Supplies;
        public TMP_Text[] WorkTotals;
        public Image[] Stations;
        public TMP_Text[] StationNumbers;
        public TMP_Text[] StationNames;
        public RectTransform[] RecipeLists;
        public GameObject RecipeRow;
        public Button[] BuildBenches;
        public TMP_Text WorkFee;
        public TMP_Text WorkHint;
        public TMP_Text WorkLevel;
        public Button[] Deploy;
    }
}
