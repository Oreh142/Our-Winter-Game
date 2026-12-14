#if VYSOTA_QA
using System.Collections.Generic;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class StationUI
    {
        public void PressTuning(string id)
        {
            if (id.StartsWith("Group")) TuningScreen.styleGroups[int.Parse(id.Substring(5))].onClick.Invoke();
            else if (id.StartsWith("Fitting")) TuningScreen.styleOptions[int.Parse(id.Substring(7))].onClick.Invoke();
            else if (id == "Fit") TuningScreen.fitButton.onClick.Invoke();
            else if (id == "BackGarage") GarageScreen.Garage();
            else throw new System.InvalidOperationException(id);
        }

        public void PressControl(string id, int index = 0)
        {
            var screen = sheet ? sheet.GetComponent<StationScreen>() : home.GetComponent<StationScreen>();
            Button button = id switch
            {
                nameof(GarageView.NextLot) => ((GarageView)screen).NextLot,
                nameof(GarageView.Purchase) => ((GarageView)screen).Purchase,
                nameof(GarageView.SendHome) => ((GarageView)screen).SendHome[index],
                nameof(GarageView.TuneCar) => ((GarageView)screen).TuneCar[index],
                nameof(TitleView.Multiplayer) => ((TitleView)screen).Multiplayer,
                nameof(TitleView.Settings) => ((TitleView)screen).Settings,
                nameof(TitleView.Help) => ((TitleView)screen).Help,
                nameof(LedgerView.Upgrades) => ((LedgerView)screen).Upgrades[index],
                nameof(RecipesView.Choice) => ((RecipesView)screen).Choice[index],
                nameof(RecipesView.Improve) => ((RecipesView)screen).Improve,
                nameof(StationScreen.Close) => screen.Close,
                _ => throw new System.InvalidOperationException(id)
            };
            if (!button || !button.interactable || !button.gameObject.activeInHierarchy)
                throw new System.InvalidOperationException(id);
            button.onClick.Invoke();
        }
    }
}
#endif
