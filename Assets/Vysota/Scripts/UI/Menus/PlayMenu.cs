using Vysota.Net;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    internal sealed class PlayMenu : MenuScreen<PlayView>
    {
        internal PlayMenu(StationUI ui) : base(ui, Page.Play) { }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Play");
            Button(View.Solo.Click, Loc.Get("Menu.Solo"), () => Menus.Push(new SlotsMenu(UI, false), View.Solo));
            Button(View.Host.Click, Loc.Get("Menu.Host"), () => Menus.Push(new SlotsMenu(UI, true), View.Host));
            Button(View.Join.Click, Loc.Get("Menu.Join"), () => Menus.Push(new LinkMenu(UI), View.Join));
        }
    }

    internal sealed class SlotsMenu : MenuScreen<SlotsView>
    {
        readonly bool room;
        internal SlotsMenu(StationUI ui, bool room) : base(ui, Page.Slots) => this.room = room;

        protected override void Bind()
        {
            View.Heading.text = room ? Loc.Get("Menu.Host") : Loc.Get("Menu.Solo");
            View.Prompt.text = Loc.Get("Menu.ChooseSlot");
            for (int i = 0; i < FarmSave.SlotCount; i++)
            {
                int slot = i + 1;
                var card = View.Cards[i];
                var saved = Game.SlotDate(slot);
                var status = saved?.ToString("dd.MM.yyyy   HH:mm") ?? Loc.Get("Menu.EmptySlot");
                Button(card.Click, SlotName(slot) + "\n<size=70%>" + status + "</size>", () =>
                {
                    if (room) Menus.Push(new RoomMenu(UI, slot, card), card);
                    else Menus.Launch(card, () => Game.OpenSlot(Mode.Solo, slot));
                });
            }
        }

        internal static string SlotName(int slot) => Loc.Get("Menu.Slot") + " " + slot;
    }

    internal sealed class RoomMenu : MenuScreen<RoomView>
    {
        readonly int slot;
        readonly PolaroidButton origin;
        internal RoomMenu(StationUI ui, int slot, PolaroidButton origin) : base(ui, Page.Room)
        {
            this.slot = slot;
            this.origin = origin;
        }

        protected override void Bind()
        {
            View.Heading.text = Loc.Get("Menu.Host") + "   /   " + SlotsMenu.SlotName(slot);
            View.Photo.texture = origin.Photo.texture;
            View.Summary.text = Game.SlotDate(slot).HasValue ? Loc.Get("Menu.ResumeRoom") : Loc.Get("Menu.EmptyRoom");
            Button(View.Steam, Loc.Get("Menu.Steam"), () => Game.OpenSlot(Mode.Steam, slot));
            Button(View.Tcp, Loc.Get("Menu.Tcp"), () => Game.OpenSlot(Mode.Socket, slot));
        }
    }
}
