using TMPro;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class WorkshopView : StationScreen
    {
        public Button[] Stations,Recipes,Ingredients;
        public Image[] Products,Components;
        public TMP_Text[] Labels,Counts,Resources,Amounts;
        public Image Icon;
        public TMP_Text Name,Description,Stock,Hint,Wallet,Page;
        public Button Create,Take,Back,Next;
    }
}
