#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using VContainer;
using Vysota.Net;
using Page = Vysota.StationUI.Page;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ReviewMenus()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-reviewMenu");
            if (index < 0 || index + 1 == args.Length) return;
            var game = FindAnyObjectByType<FarmGame>();
            game.StartCoroutine(game.RunReview("MENU", game.client.CheckMenus(args[index + 1])));
        }
    }

    public sealed partial class FarmClient
    {
        internal IEnumerator CheckMenus(string path)
        {
            Directory.CreateDirectory(path);
            saveDirectory = Directory.CreateDirectory(Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"))).FullName;
            string FileFor(int slot) => FarmSave.SlotPath(slot, saveDirectory);
            bool AnySave() => Directory.EnumerateFiles(saveDirectory).Any();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            ui.Home();
            var mouse = InputSystem.AddDevice<Mouse>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            Inputs.UseReviewDevices(keyboard, pad, mouse);
            var events = EventSystem.current;
            var camera = ui.Canvas.GetComponent<Canvas>().worldCamera;
            var menus = ui.Menus;
            var wait = new WaitForSecondsRealtime(.24f);
            var rendered = new WaitForEndOfFrame();
            var deal = new WaitForSecondsRealtime(GameConfig.Active.Menu.Deal + .12f);
            var flip = new WaitForSecondsRealtime(GameConfig.Active.Menu.Open + .12f);

            void Check(bool result, string what)
            {
                if (!result) throw new InvalidOperationException("Menu review: " + what + ", page " + ui.page);
            }
            void Shot(string name)
            {
                visual.SavePhoto(Path.Combine(path, name + ".png"));
            }
            Vector2 Point(Component target)
            {
                var rect = (RectTransform)target.transform;
                return RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            }
            void MouseAt(Vector2 position, bool down = false) =>
                InputSystem.QueueStateEvent(mouse,new MouseState {position=position, delta=position-mouse.position.ReadValue()}.WithButton(MouseButton.Left, down));
            void Click(Button button)
            {
                Check(button && button.IsInteractable() && button.gameObject.activeInHierarchy, "button");
                ExecuteEvents.Execute(button.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            }
            void At(Page page)
            {
                Check(ui.page == page && !menus.Busy, "expected " + page);
                if (menus.Current == null) return;
                var screen = menus.Current.Screen;
                Check(menus.Current.Group.interactable && menus.Current.Group.blocksRaycasts, "input");
                foreach (var label in screen.GetComponentsInChildren<TMP_Text>())
                    Check(!label.isTextOverflowing, "overflow " + label.name + " " + label.text);
                if (screen is DeckView deck && deck.Heading)
                {
                    var top = deck.Heading.rectTransform;
                    float baseline = top.TransformPoint(new Vector3(0, top.rect.yMin)).y;
                    foreach (var card in deck.Cards)
                    {
                        var corners = new Vector3[4];
                        card.Face.GetWorldCorners(corners);
                        Check(corners.All(c => c.y < baseline), "card covers heading " + page);
                    }
                }
                if (screen.Panel)
                {
                    Check(!string.IsNullOrWhiteSpace(screen.Heading.text), "empty heading " + page);
                    var corners = new Vector3[4];
                    screen.Panel.rectTransform.GetWorldCorners(corners);
                    foreach(var corner in corners)
                    {
                        var p = RectTransformUtility.WorldToScreenPoint(camera, corner);
                        Check(p.x>=0 && p.x<=Screen.width && p.y>=0 && p.y<=Screen.height, "clip " + page);
                    }
                }
            }

            MouseAt(new Vector2(3,3));
            for (int i=0; i<10; i++) yield return null;
            yield return wait;
            yield return rendered;
            At(Page.Title);
            Check(!AnySave(), "isolated slots");
            var title = (TitleView)menus.Current.Screen;
            Check(title.Cards.Length==4, "main deck");
            Shot("01-first");
            yield return null;
            var target = Point(title.Play);
            MouseAt(target);
            yield return null;
            yield return wait;
            if (title.Play.Face.localScale.x < 1.1f)
            {
                var results = new System.Collections.Generic.List<RaycastResult>();
                events.RaycastAll(new PointerEventData(events){position=target},results);
                throw new InvalidOperationException($"Hover target {target}, input {mouse.position.ReadValue()}, enabled {mouse.enabled}, action {Inputs.PointerPosition}, hits {string.Join(",",results.Select(r=>r.gameObject.name))}, focus {events.currentSelectedGameObject}");
            }
            MouseAt(Point(title.Settings));
            yield return null;
            MouseAt(Point(title.Credits));
            yield return null;
            MouseAt(Point(title.Settings));
            yield return wait;
            yield return rendered;
            Check(title.Settings.Face.localScale.x>1.1f && title.Play.Face.localScale.x==1, "hover reuse");
            Shot("02-hover");
            yield return null;
            MouseAt(Point(title.Settings),true);
            yield return null;
            MouseAt(Point(title.Settings));
            yield return null;
            yield return new WaitForSecondsRealtime(.13f);
            yield return rendered;
            Check(menus.Busy && !title.Settings.Click.IsInteractable(), "modal transition");
            ui.Back();
            Shot("03-turn");
            yield return new WaitForSecondsRealtime(.55f);
            yield return rendered;
            At(Page.Options);
            Shot("04-options");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitForSecondsRealtime(.46f);
            At(Page.Title);
            Check(events.currentSelectedGameObject == title.Settings.gameObject,"focus after return");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return wait;
            Check(events.currentSelectedGameObject == title.Credits.gameObject,"gamepad move");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return new WaitForSecondsRealtime(.55f);
            yield return rendered;
            At(Page.Credits);
            var authors = ((CreditsView)menus.Current.Screen).Cards;
            Check(authors.Length==2 && authors[0].Caption.text==Loc.Get("Credits.Oleg") &&
                authors[1].Caption.text==Loc.Get("Credits.Maxim"),"author names");
            Shot("05-credits");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return new WaitForSecondsRealtime(.46f);
            At(Page.Title);
            Click(title.Quit.Click);
            yield return flip;
            At(Page.Reset);
            Click(((ResetView)menus.Current.Screen).Cancel);
            yield return flip;
            At(Page.Title);
            MouseAt(new Vector2(3,3));
            yield return null;
            Click(title.Play.Click);
            yield return deal;
            At(Page.Play);
            var play = (PlayView)menus.Current.Screen;
            yield return rendered;
            Shot("05-play");
            MouseAt(Point(play.Host));
            yield return wait;
            At(Page.Play);
            MouseAt(new Vector2(3,3));
            yield return null;
            Click(play.Join.Click);
            yield return flip;
            yield return rendered;
            At(Page.Link);
            Shot("06-link");
            var link = (LinkView)menus.Current.Screen;
            var input = link.AddressFrame.GetComponent<TMP_InputField>();
            Click(link.JoinTcp);
            Check(session==null && ui.toast.gameObject.activeSelf, "empty address");
            input.text="localhost:bad";
            Click(link.JoinTcp);
            Check(ui.page==Page.Link && session==null && input.text=="localhost:bad","invalid port");
            var listener = new TcpListener(IPAddress.Loopback,0);
            listener.Start();
            string address = listener.LocalEndpoint.ToString();
            try
            {
                input.text=address;
                Click(link.JoinTcp);
                yield return wait;
                yield return rendered;
                At(Page.Connect);
                Shot("07-wait");
                Click(((ConnectView)menus.Current.Screen).Cancel);
                yield return wait;
                At(Page.Link);
                Check(session==null && root==null && input.text==address && link.isActiveAndEnabled,"guest cancel");
            }
            finally { listener.Stop(); }
            Click(link.JoinTcp);
            float deadline=Time.unscaledTime+6;
            while (session!=null && Time.unscaledTime<deadline) yield return null;
            yield return wait;
            At(Page.Link);
            Check(input.text==address && link.isActiveAndEnabled && root==null && ui.toast.gameObject.activeSelf,"failed retry");

            // Reuse the untouched field once a real host is available on the same port.
            using (var server = Session.Build(Mode.Socket, Identity))
            {
                var host = server.Resolve<Session>();
                host.Start(true,address,CreateFarm(941));
                Click(link.JoinTcp);
                deadline=Time.unscaledTime+6;
                while (loaded==null && Time.unscaledTime<deadline)
                {
                    host.Tick(Time.unscaledDeltaTime);
                    yield return null;
                }
                At(Page.None);
                Check(session?.Me!=null && !session.Host && menus.Current==null, "guest entered");
            }
            deadline=Time.unscaledTime+6;
            while (session!=null && Time.unscaledTime<deadline) yield return null;
            yield return wait;
            At(Page.Title);
            Check(!AnySave() && ui.toast.gameObject.activeSelf && root==null, "disconnect after snapshot");
            Click(((TitleView)menus.Current.Screen).Play.Click);
            yield return deal;
            At(Page.Play);
            play=(PlayView)menus.Current.Screen;
            Click(play.Join.Click);
            yield return flip;
            At(Page.Link);
            Click(menus.Current.Screen.Close);
            yield return flip;
            At(Page.Play);
            Check(events.currentSelectedGameObject==play.Join.gameObject,"focus after join");
            Click(play.Solo.Click);
            yield return deal;
            yield return rendered;
            At(Page.Slots);
            var slots = (SlotsView)menus.Current.Screen;
            Check(slots.Cards.Length==3 && slots.Cards.All(c=>c.Caption.text.Contains(Loc.Get("Menu.EmptySlot"))), "empty slots");
            Shot("07-solo");
            Click(slots.Close);
            yield return deal;
            At(Page.Play);
            Check(events.currentSelectedGameObject==play.Solo.gameObject && !AnySave(),"cancel slot");
            Click(play.Solo.Click);
            yield return deal;
            At(Page.Slots);
            Click(((SlotsView)menus.Current.Screen).Cards[0].Click);
            yield return flip;
            At(Page.None);
            Check(session?.Me!=null && !ui.Blocked && saveFile==FileFor(1),"first start");
            int firstSeed=loaded.Seed;
            ui.Back();
            yield return wait;
            yield return rendered;
            At(Page.Pause);
            Shot("08-pause");
            var pause=(PauseView)menus.Current.Screen;
            Click(pause.Settings);
            yield return wait;
            At(Page.Options);
            Click(((OptionsView)menus.Current.Screen).Done);
            yield return wait;
            At(Page.Pause);
            Click(pause.Inventory);
            yield return wait;
            At(Page.Recipes);
            var recipes = (RecipesView)ui.view;
            Click(recipes.Garage);
            yield return wait;
            At(Page.Garage);
            ui.Back();
            yield return wait;
            At(Page.None);
            ui.Back();
            yield return wait;
            Click(((PauseView)menus.Current.Screen).Inventory);
            yield return wait;
            Click(((RecipesView)ui.view).Workshop);
            yield return wait;
            At(Page.Workshop);
            ui.Back();
            yield return wait;
            At(Page.None);
            ui.Back();
            yield return wait;
            Click(((PauseView)menus.Current.Screen).Leave);
            yield return wait;
            yield return rendered;
            At(Page.Title);
            Check(SlotDate(1).HasValue && !SlotDate(2).HasValue && !SlotDate(3).HasValue,"save on leave");
            var first=File.ReadAllBytes(FileFor(1));
            // Create a second and third farm through different routes, then resume
            // each from the other route. The first file is also the legacy slot.
            var seeds = new int[] { firstSeed, 0, 0 };
            foreach (var (slot,host) in new[] { (2,true),(3,false),(1,true),(2,false),(3,true),(1,false) })
            {
                title=(TitleView)menus.Current.Screen;
                Check(title.Cards.Length==4 && ui.Canvas.GetComponentsInChildren<TitleView>(true).Length==1,"main reuse");
                Click(title.Play.Click);
                yield return deal;
                At(Page.Play);
                play=(PlayView)menus.Current.Screen;
                Click(host ? play.Host.Click : play.Solo.Click);
                yield return deal;
                yield return rendered;
                At(Page.Slots);
                slots=(SlotsView)menus.Current.Screen;
                for(int i=0;i<3;i++)
                    Check(slots.Cards[i].Caption.text.Contains(Loc.Get("Menu.EmptySlot")) == !File.Exists(FileFor(i+1)), "slot state");
                bool resume=File.Exists(FileFor(slot));
                if(slot==2 && host) Shot("09-slots");
                if(slot==1 && !host) Shot("10-occupied");
                Click(slots.Cards[slot-1].Click);
                yield return flip;
                if(host)
                {
                    At(Page.Room);
                    if(!resume)
                    {
                        yield return rendered;
                        Shot("09-room");
                        ui.Back();
                        yield return flip;
                        At(Page.Slots);
                        Check(!File.Exists(FileFor(slot)) && events.currentSelectedGameObject==slots.Cards[slot-1].gameObject, "cancel room");
                        Click(slots.Cards[slot-1].Click);
                        yield return flip;
                        At(Page.Room);
                    }
                    Click(((RoomView)menus.Current.Screen).Tcp);
                    yield return wait;
                }
                At(Page.None);
                Check(session?.Me!=null && session.Host && Mode==(host ? Mode.Socket : Mode.Solo) && saveFile==FileFor(slot), "selected mode and file");
                Check(!ui.Canvas.GetComponentInChildren<DeckView>(true),"deck cleanup");
                if(resume) Check(loaded.Seed==seeds[slot-1],"resumed farm");
                else seeds[slot-1]=loaded.Seed;
                if(slot==2 && !host)
                {
                    autoSave=0;
                    yield return null;
                    yield return wait;
                    Check(File.Exists(FileFor(2)+".bak"),"autosave backup");
                }
                End(!resume);
                yield return wait;
                At(Page.Title);
                Check(File.ReadAllBytes(FileFor(1)).SequenceEqual(first),"first slot modified");
            }
            // An unreadable slot must never fall back to a new farm or overwrite a neighbour.
            File.WriteAllBytes(FileFor(3), new byte[] { 1, 2, 3 });
            Click(((TitleView)menus.Current.Screen).Play.Click);
            yield return deal;
            Click(((PlayView)menus.Current.Screen).Solo.Click);
            yield return deal;
            Click(((SlotsView)menus.Current.Screen).Cards[2].Click);
            yield return flip;
            At(Page.Title);
            Check(session==null && ui.toast.gameObject.activeSelf && File.ReadAllBytes(FileFor(3)).Length==3 &&
                File.ReadAllBytes(FileFor(1)).SequenceEqual(first), "corrupt slot");
            for(int i=1;i<=FarmSave.SlotCount;i++)
            {
                File.Delete(FileFor(i));
                File.Delete(FileFor(i)+".bak");
            }
            Directory.Delete(saveDirectory);
            Click(((TitleView)menus.Current.Screen).Quit.Click);
            yield return new WaitForSecondsRealtime(.55f);
            At(Page.Reset);
            Click(((ResetView)menus.Current.Screen).Create);
            Check(closing, "confirmed quit");
            Debug.Log($"Menu checked {Screen.width}x{Screen.height} with mouse, keyboard, gamepad, decks, credits, guest retry, disconnect, pause, three solo and TCP slots, autosave, reload and quit");
        }
    }
}
#endif
