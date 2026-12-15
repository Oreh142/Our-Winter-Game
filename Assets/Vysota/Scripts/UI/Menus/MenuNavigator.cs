using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    // Only the top screen receives events. Keep its parent alive for Back (including text input).
    internal sealed class MenuNavigator
    {
        readonly Stack<MenuScreen> stack = new();
        readonly MenuTransition transition = new();
        internal MenuScreen Current => stack.Count == 0 ? null : stack.Peek();
        internal bool Busy => transition.Busy;

        internal void Push(MenuScreen next, PolaroidButton origin = null)
        {
            if (Busy || Current?.Page == next.Page) return;
            var parent = Current;
            parent?.Suspend(origin);
            stack.Push(next);
            next.Open();
            if (origin && next.Screen is DeckView)
                transition.Deal(parent, next, true, next.Focus);
            else if (origin)
                transition.Flip(origin, parent.Group, next, true, next.Focus);
            else
            {
                parent?.Show(false);
                transition.Fade(next, next.Focus);
            }
        }

        // System transitions (session ready, join failure, shutdown) can interrupt a tween.
        internal void Replace(MenuScreen next)
        {
            transition.Stop();
            if (stack.Count > 0) stack.Pop().Dispose();
            Push(next);
        }

        internal void Pop(bool immediate = false)
        {
            if (stack.Count < 2 || Busy && !immediate) return;
            transition.Stop();
            var child = stack.Pop();
            var parent = Current;
            child.Suspend(null);
            parent.Show(true);
            if (parent.Origin && child.Screen is DeckView && !immediate)
                transition.Deal(parent, child, false, parent.Focus);
            else if (parent.Origin && !immediate)
                transition.Flip(parent.Origin, parent.Group, child, false, parent.Focus);
            else
            {
                child.Dispose();
                if (immediate) parent.Focus();
                else transition.Fade(parent, parent.Focus);
            }
        }

        internal void Launch(PolaroidButton card, System.Action start)
        {
            if (Busy) return;
            Current.Suspend(card);
            transition.Launch(card, Current, start);
        }

        internal void Reset()
        {
            transition.Stop();
            while (stack.Count > 0) stack.Pop().Dispose();
        }
    }

    internal abstract class MenuScreen
    {
        protected readonly StationUI UI;
        protected IStationActions Game => UI.game;
        protected MenuNavigator Menus => UI.Menus;
        internal readonly Page Page;
        internal StationScreen Screen { get; private set; }
        internal CanvasGroup Group { get; private set; }
        internal PolaroidButton Origin { get; private set; }
        Selectable selection;

        protected MenuScreen(StationUI ui, Page page) { UI = ui; Page = page; }
        protected abstract void Bind();
        protected virtual void Refresh() { }
        protected virtual void Release() { }

        internal void Open()
        {
            Screen = UI.CreateMenu(Page);
            Group = Screen.GetComponent<CanvasGroup>();
            Group.blocksRaycasts = Group.interactable = false;
            if (Screen is DeckView deck) deck.Arrange();
            if (Screen.Close) Button(Screen.Close, Screen is DeckView ? Loc.Get("Menu.Back") : "X", UI.Back);
            Bind();
        }

        protected void Button(Button button, string label, System.Action clicked)
        {
            button.gameObject.SetActive(true);
            button.GetComponentInChildren<TMPro.TMP_Text>(true).text = label;
            Listen(button,clicked);
        }

        protected void Listen(Button button, System.Action clicked)
        {
            button.onClick.AddListener(() =>
            {
                if (Menus.Current != this || Menus.Busy || !Group.interactable) return;
                Game.Click();
                clicked();
            });
        }

        internal void Suspend(PolaroidButton origin)
        {
            Origin = origin;
            var events = EventSystem.current;
            var focused = events ? events.currentSelectedGameObject : null;
            selection = origin ? origin.Click : focused && focused.transform.IsChildOf(Screen.transform)
                ? focused.GetComponent<Selectable>() : null;
            Group.blocksRaycasts = Group.interactable = false;
            if (events) events.SetSelectedGameObject(null);
        }

        internal void Show(bool visible) => Screen.gameObject.SetActive(visible);

        internal void Focus()
        {
            Origin = null;
            Refresh();
            Group.alpha = 1;
            Group.blocksRaycasts = Group.interactable = true;
            var target = selection && selection.isActiveAndEnabled && selection.IsInteractable()
                ? selection : Screen.InitialSelection;
            if (target && EventSystem.current) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        // Listeners belong to this view instance. No rebinding when a covered screen resumes.
        internal void Dispose()
        {
            Release();
            if (!Screen) return;
            Show(false);
            Object.Destroy(Screen.gameObject);
        }
    }

    internal abstract class MenuScreen<TView> : MenuScreen where TView : StationScreen
    {
        protected TView View => (TView)Screen;
        protected MenuScreen(StationUI ui, Page page) : base(ui, page) { }
    }
}
