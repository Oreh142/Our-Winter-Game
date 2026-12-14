using Page = Vysota.StationUI.Page;

namespace Vysota
{
    internal sealed class TitleMenu : MenuScreen<TitleView>
    {
        internal TitleMenu(StationUI ui) : base(ui, Page.Title) { }

        protected override void Bind()
        {
            Button(View.Play.Click, Loc.Get("Menu.Play"), () => Menus.Push(new PlayMenu(UI), View.Play));
            Button(View.Settings.Click, Loc.Get("Menu.Settings"), () => Menus.Push(new OptionsMenu(UI), View.Settings));
            Button(View.Credits.Click, Loc.Get("Menu.Credits"), () => Menus.Push(new CreditsMenu(UI), View.Credits));
            Button(View.Quit.Click, Loc.Get("Menu.Quit"), () => Menus.Push(new QuitMenu(UI, View.Quit), View.Quit));
        }
    }

    internal sealed class CreditsMenu : MenuScreen<CreditsView>
    {
        internal CreditsMenu(StationUI ui) : base(ui, Page.Credits) { }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Credits");
            View.Cards[0].Caption.text = Loc.Get("Credits.Oleg");
            View.Cards[1].Caption.text = Loc.Get("Credits.Maxim");
        }
    }

    internal sealed class QuitMenu : MenuScreen<ResetView>
    {
        readonly PolaroidButton origin;
        internal QuitMenu(StationUI ui, PolaroidButton origin) : base(ui, Page.Reset) => this.origin = origin;

        protected override void Bind()
        {
            View.Photo.texture = origin.Photo.texture;
            View.Heading.text = Loc.Get("Menu.Quit");
            View.Warning.text = Loc.Get("Menu.QuitPrompt");
            Button(View.Create, Loc.Get("Menu.ExitGame"), Game.Quit);
            Button(View.Cancel, Loc.Get("Menu.Back"), UI.Back);
        }
    }
}
