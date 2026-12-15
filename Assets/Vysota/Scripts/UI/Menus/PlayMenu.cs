using UnityEngine;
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
        readonly System.DateTime?[] stamps = new System.DateTime?[FarmSave.SlotCount];
        readonly Texture2D[] photos = new Texture2D[FarmSave.SlotCount];
        readonly Texture[] originals = new Texture[FarmSave.SlotCount];
        readonly Rect[] crops = new Rect[FarmSave.SlotCount];
        internal SlotsMenu(StationUI ui, bool room) : base(ui, Page.Slots) => this.room = room;

        protected override void Bind()
        {
            View.Heading.text = room ? Loc.Get("Menu.Host") : Loc.Get("Menu.Solo");
            View.Prompt.text = Loc.Get("Menu.ChooseSlot");
            for (int i = 0; i < FarmSave.SlotCount; i++)
            {
                int slot = i + 1;
                var card = View.Cards[i];
                originals[i] = card.Photo.texture;
                crops[i] = card.Photo.uvRect;
                Listen(View.Delete[i], () =>
                {
                    if (stamps[slot - 1] is System.DateTime stamp)
                        Menus.Push(new DeleteSlotMenu(UI, slot, card, stamp), card);
                });
                Listen(card.Click, () =>
                {
                    if (room) Menus.Push(new RoomMenu(UI, slot, card), card);
                    else Menus.Launch(card, () => Game.OpenSlot(Mode.Solo, slot));
                });
            }
            RefreshCards();
        }

        protected override void Refresh() => RefreshCards();

        protected override void Release()
        {
            foreach (var photo in photos) if (photo) Object.Destroy(photo);
        }

        void RefreshCards()
        {
            for (int i = 0; i < FarmSave.SlotCount; i++)
            {
                var saved = Game.SlotDate(i + 1);
                if (saved != stamps[i])
                {
                    stamps[i] = saved;
                    if (photos[i]) Object.Destroy(photos[i]);
                    var photo = photos[i] = saved.HasValue ? Game.SlotPhoto(i + 1) : null;
                    var image = View.Cards[i].Photo;
                    image.texture = photo ? photo : originals[i];
                    float width = photo ? (float)photo.height / photo.width : 1;
                    image.uvRect = photo ? new Rect((1 - width) * .5f, 0, width, 1) : crops[i];
                }
                string status = saved?.ToLocalTime().ToString("dd.MM.yyyy   HH:mm") ?? Loc.Get("Menu.EmptySlot");
                View.Cards[i].Caption.text = SlotName(i + 1) + "\n<size=70%>" + status + "</size>";
                View.Cards[i].Pin(View.Delete[i], saved.HasValue);
            }
        }

        internal static string SlotName(int slot) => Loc.Get("Menu.Slot") + " " + slot;
    }

    internal sealed class DeleteSlotMenu : MenuScreen<ResetView>
    {
        readonly int slot;
        readonly PolaroidButton card;
        readonly System.DateTime stamp;
        internal DeleteSlotMenu(StationUI ui, int slot, PolaroidButton card, System.DateTime stamp)
            : base(ui, Page.Reset)
        {
            this.slot = slot;
            this.card = card;
            this.stamp = stamp;
        }

        protected override void Bind()
        {
            View.Photo.texture = card.Photo.texture;
            View.Heading.text = Loc.Format("Menu.DeleteSlot", slot);
            View.Warning.text = stamp.ToLocalTime().ToString("dd.MM.yyyy   HH:mm") + "\n" +
                Loc.Get("Menu.DeleteWarning");
            Button(View.Cancel, Loc.Get("Menu.DeleteCancel"), UI.Back);
            Button(View.Create, Loc.Get("Menu.DeleteConfirm"), () =>
            {
                if (Game.DeleteSlot(slot, stamp))
                {
                    UI.Back();
                    return;
                }
                View.Warning.text = Loc.Get("Menu.DeleteFailed");
                View.Create.interactable = false;
                View.Cancel.Select();
            });
            View.Create.image.color = StationUI.C(0xb34231);
        }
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
            View.Heading.text = Loc.Get("Menu.Host") +  "     "  + SlotsMenu.SlotName(slot);
            View.Photo.texture = origin.Photo.texture;
            View.Summary.text = Game.SlotDate(slot).HasValue ? Loc.Get("Menu.ResumeRoom") : Loc.Get("Menu.EmptyRoom");
            Button(View.Steam, Loc.Get("Menu.Steam"), () => Game.OpenSlot(Mode.Steam, slot));
            Button(View.Tcp, Loc.Get("Menu.Tcp"), () => Game.OpenSlot(Mode.Socket, slot));
        }
    }
}
