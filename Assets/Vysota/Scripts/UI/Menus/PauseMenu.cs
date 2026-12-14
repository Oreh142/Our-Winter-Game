using Vysota.Net;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    internal sealed class PauseMenu : MenuScreen<PauseView>
    {
        internal PauseMenu(StationUI ui) : base(ui, Page.Pause) { }

        protected override void Bind()
        {
            var play = Game.Play;
            View.Heading.text = Game.Mode == Mode.Solo ? Loc.Get("Menu.Pause") : Loc.Get("Menu.Network");
            View.SessionLabel.text = play.Label;
            View.CopySteamId.gameObject.SetActive(Game.Mode == Mode.Steam);
            if (Game.Mode == Mode.Steam)
                Button(View.CopySteamId, Loc.Get("Menu.Copy"), () =>
                {
                    UnityEngine.GUIUtility.systemCopyBuffer = play.Label.Substring(play.Label.LastIndexOf(' ') + 1);
                    UI.Toast(Loc.Get("Menu.Copied"));
                });
            Button(View.Resume, Loc.Get("Menu.Resume"), Game.Resume);
            Button(View.Inventory, Loc.Get("Hud.Backpack"), UI.HudScreen.Recipes);
            Button(View.Garage, Loc.Get("Menu.Garage"), UI.GarageScreen.Garage);
            Button(View.Photos, Loc.Get("Menu.Photos"), Game.OpenPhotos);
            Button(View.Atlas, Loc.Get("Map.Title"), UI.NavigationScreen.Atlas);
            Button(View.Ledger, Loc.Get("Ledger.Title"), UI.NavigationScreen.Ledger);
            Button(View.Settings, Loc.Get("Menu.Settings"), () => Menus.Push(new OptionsMenu(UI)));
            Button(View.Leave, play.Host ? Loc.Get("Menu.SaveQuit") : Loc.Get("Menu.Leave"), () => Game.End());
        }

        protected override void Refresh() => View.TimeStatus.text = Game.Mode == Mode.Solo
            ? Loc.Get("Menu.Stopped") : Loc.Get("Menu.Running") + Game.Play.World.Workers.Count;
    }
}
