using UnityEngine;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal readonly MenuNavigator Menus = new();
        internal StationScreen CreateMenu(Page id)
        {
            if (toast) toast.gameObject.SetActive(false);
            return rootView.Create(id.ToString());
        }

        public void Home()
        {
            CloseSheet();
            Remove(ref hud);
            Remove(ref toast);
            Menus.Push(new TitleMenu(this));
        }

        public void Wait()
        {
            if (page == Page.Link) Menus.Push(new ConnectMenu(this));
            else Menus.Replace(new ConnectMenu(this));
        }

        internal void JoinStopped(string error)
        {
            if (page == Page.Connect) Menus.Pop(true);
            if (page != Page.Link) Home();
            if (!string.IsNullOrEmpty(error)) Toast(error);
        }

        void Pause()
        {
            ResetTools();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Menus.Push(new PauseMenu(this));
        }

        public void Back()
        {
            if (Menus.Busy) return;
            if(Managing&&Office.Back())return;
            switch (page)
            {
                case Page.Title: return;
                case Page.None: Pause(); return;
                case Page.Tuning: TuningScreen.Back(); return;
                case Page.Connect: game.CancelJoin(); return;
                case Page.Pause: game.Resume(); return;
            }
            if (Menus.Current != null) Menus.Pop();
            else game.Resume();
        }
    }
}
