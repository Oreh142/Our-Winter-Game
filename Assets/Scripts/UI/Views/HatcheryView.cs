using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class HatcheryView : StationScreen
    {
        public TMP_Text YardMaterials;
        public Image[] Panels;
        public Image[] FishIcons;
        public TMP_Text[] Species;
        public TMP_Text[] Stocks;
        public TMP_Text[] Capacity;
        public Image[] ResidentDots;
        public Button[] StockFish;
        public Button[] BuildPens;
        public TMP_Text YardCost;
        public Image Tray;
        public TMP_Text RoeCount;
        public Image RoeProgress;
        public TMP_Text RoeCycle;
        public Button RoeSale;
        public Button RoeFeed;
        public TMP_Text YardLevel;
        public TMP_Text YardNearby;
        public Button YardRemove;
    }
}
