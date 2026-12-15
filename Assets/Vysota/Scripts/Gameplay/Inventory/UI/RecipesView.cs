using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class RecipesView : StationScreen
    {
        public TMP_Text Capacity;
        public Image Used;
        public Button Garage;
        public Button Hatchery;
        public TMP_Text Balance;
        public RectTransform PackGrid;
        public PackCellView[] Cells;
        public TMP_Text[] Shortcuts;
        public TMP_Text PackLine;
        public RectTransform PackGhost;
        public TMP_Text PackCost;
        public Button Improve;
        public Button Trade;
        public Button Workshop,Office;
        public Image[] Pictures,Companions;
        public TMP_Text[] ItemNames;
        public TMP_Text[] Descriptions;
        public TMP_Text[] Need;
        public Button[] Recipes;
        public Button[] Choice;
        public TMP_Text Order;
        public TMP_Text Goal;
    }
}
