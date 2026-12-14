using TMPro;
using Vysota.Net;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    internal sealed class LinkMenu : MenuScreen<LinkView>
    {
        internal LinkMenu(StationUI ui) : base(ui, Page.Link) { }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Join");
            var field = View.AddressFrame;
            field.raycastTarget = true;
            var input = field.GetComponent<TMP_InputField>();
            input.textComponent = View.AddressText;
            input.targetGraphic = field;
            input.placeholder = View.Placeholder;
            input.characterLimit = 48;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.customCaretColor = true;
            input.caretColor = StationUI.Rust;
            input.selectionColor = StationUI.C(0xcd9d50, .5f);
            Button(View.JoinSteam, Loc.Get("Menu.JoinSteam"), () => Join(Mode.Steam, input.text));
            Button(View.JoinTcp, Loc.Get("Menu.JoinIp"), () => Join(Mode.Socket, input.text));
        }

        void Join(Mode mode, string address)
        {
            if (string.IsNullOrWhiteSpace(address)) { UI.Toast(Loc.Get("Menu.EnterAddress")); return; }
            Game.Join(mode, address);
        }
    }

    internal sealed class ConnectMenu : MenuScreen<ConnectView>
    {
        internal ConnectMenu(StationUI ui) : base(ui, Page.Connect) { }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Connecting");
            Button(View.Cancel, Loc.Get("Menu.Cancel"), UI.Back);
        }
    }
}
