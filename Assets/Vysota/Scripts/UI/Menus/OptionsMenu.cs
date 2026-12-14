using UnityEngine;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    internal sealed class OptionsMenu : MenuScreen<OptionsView>
    {
        internal OptionsMenu(StationUI ui) : base(ui, Page.Options) { }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Settings");
            string[] names = { Loc.Get("Options.Music"), Loc.Get("Options.Effects"), Loc.Get("Options.Sensitivity"), Loc.Get("Options.Motion") };
            for (int i = 0; i < names.Length; i++)
            {
                int n = i;
                View.SettingNames[i].text = names[i];
                float Value() => n == 0 ? Game.Music : n == 1 ? Game.Effects : n == 2 ? Game.Sensitivity : Game.Motion;
                void Adjust(int direction)
                {
                    if (direction != 0) Game.Setting(n, Value() + direction * (n == 2 ? .02f : n == 3 ? .10f : .05f));
                    View.Values[n].text = n == 2 ? Value().ToString("F2") : Mathf.RoundToInt(Value() * 100) + "%";
                }
                Adjust(0);
                Button(View.Decrease[i], "-", () => Adjust(-1));
                Button(View.Increase[i], "+", () => Adjust(1));
            }
            Button(View.Fullscreen, Loc.Get("Options.Window"), () =>
            {
                if (UnityEngine.Screen.fullScreen) UnityEngine.Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
                else UnityEngine.Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            });
            Button(View.Done, Loc.Get("Options.Done"), UI.Back);
        }
    }
}
