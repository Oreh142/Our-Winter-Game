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
            Check(slots.Cards.Length==3 && slots.Cards.All(c=>c.Caption.text.Contains(Loc.Get("Menu.EmptySlot")))
                && slots.Delete.All(b=>!b.gameObject.activeSelf), "empty slots");
            var stock=slots.Cards.Select(card=>card.Photo.texture).ToArray();
            var stockCrops=slots.Cards.Select(card=>card.Photo.uvRect).ToArray();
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
            Check(session.Me.OnBus&&Interactions.Mode is BusRide,"new solo flight");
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
            var firstStamp=SlotDate(1);
            string PhotoFile(int slot)=>FarmSave.PhotoPath(FileFor(slot));
            var winter=FarmSave.ReadPhoto(FileFor(1));
            Check(winter!=null,"photo on pause and leave");
            File.WriteAllBytes(Path.Combine(path,"winter.png"),winter);
            // Simulate a pre-album farm without touching the .vys file.
            File.Delete(PhotoFile(1));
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
                for(int i=0;i<3;i++)
                {
                    var image=slots.Cards[i].Photo;
                    if(File.Exists(FileFor(i+1)))
                        Check(image.texture && image.texture!=stock[i] &&
                            Mathf.Abs(image.texture.width*image.uvRect.width-image.texture.height)<1,"square photograph "+i);
                    else Check(image.texture==stock[i]&&image.uvRect==stockCrops[i],"original empty card "+i);
                }
                if(slot==2 && host)
                {
                    Shot("09-slots");
                    Check(!File.Exists(PhotoFile(1))&&SlotDate(1)==firstStamp,"legacy preview is read only");
                    FarmSave.WritePhoto(FileFor(1),first.Skip(4).Take(32).ToArray(),winter);
                }
                if(slot==1 && !host) Shot("10-occupied");
                Click(slots.Cards[slot-1].Click);
                yield return flip;
                if(host)
                {
                    At(Page.Room);
                    Check(((RoomView)menus.Current.Screen).Photo.texture==slots.Cards[slot-1].Photo.texture,"same room photo");
                    if(resume)Shot("room-"+slot);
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
                Check(session.Me.OnBus==!resume&&loaded.BusRuns.Count==(resume?0:1),"flight only for empty slots");
                Check(!ui.Canvas.GetComponentInChildren<DeckView>(true),"deck cleanup");
                if(resume) Check(loaded.Seed==seeds[slot-1],"resumed farm");
                else seeds[slot-1]=loaded.Seed;
                if(!resume)
                {
                    loaded.Day=(slot==2?2:3)*WorldSeasons.DaysPerSeason+1;
                    loaded.Time=slot==2?129:WorldQuery.SunsetAt+3;
                    if(slot==3)loaded.Works.Buildings.Add(new Worksite{Id=++loaded.NextId,Kind=BuildingKind.Shed,Pos=new Vector3(0,0,-24)});
                    for(int z=-8;z<=-3;z++)
                    for(int x=-5;x<=3;x++)
                    {
                        var pos=new Vector3(x,0,z)*WorldQuery.Grid;
                        if(!Farm.CanPlace(loaded,pos))continue;
                        loaded.Sites.Add(new Site{Id=++loaded.NextId,Kind=SiteKind.Plot,Pos=pos,Crop=slot==2?Tool.Rye:Tool.Beet,Watered=true,Growth=1});
                    }
                    yield return wait;
                }
                if(slot==2 && !host)
                {
                    var previous=FarmSave.ReadPhoto(FileFor(2));
                    Check(previous!=null&&!previous.SequenceEqual(winter),"separate summer farm photo");
                    loaded.Time=119;
                    loaded.Works.Equipment|=FarmWorks.TractorKey;
                    loaded.Tractor.Pos=TractorActions.TractorHome;
                    autoSave=0;
                    yield return null;
                    yield return wait;
                    Check(File.Exists(FileFor(2)+".bak"),"autosave backup");
                    deadline=Time.realtimeSinceStartup+3;
                    byte[] updated;
                    while((updated=FarmSave.ReadPhoto(FileFor(2)))==null && Time.realtimeSinceStartup<deadline)
                        yield return null;
                    Check(updated!=null&&!updated.SequenceEqual(previous),"autosave updates photo");
                    File.WriteAllBytes(Path.Combine(path,"summer.png"),updated);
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
            // Delete only isolated review files. A click in the corner must never
            // also launch a game or make the underlying room controls clickable.
            Click(((TitleView)menus.Current.Screen).Play.Click);
            yield return deal;
            Click(((PlayView)menus.Current.Screen).Solo.Click);
            yield return deal;
            yield return rendered;
            At(Page.Slots);
            slots=(SlotsView)menus.Current.Screen;
            Check(slots.Delete.All(b=>b.gameObject.activeInHierarchy),"occupied slot pins");
            var pin=slots.Delete[1];
            var corner=Point(pin);
            var second=File.ReadAllBytes(FileFor(2));
            var third=File.ReadAllBytes(FileFor(3));
            MouseAt(corner);
            yield return wait;
            yield return rendered;
            Check(Vector2.Distance(corner,Point(pin))<.1f && slots.Cards[1].Click.navigation.selectOnUp==pin,
                "pin moved away from pointer");
            Shot("11-slots-pins");
            MouseAt(corner,true);
            yield return null;
            MouseAt(corner);
            yield return flip;
            yield return rendered;
            At(Page.Reset);
            var question=(ResetView)menus.Current.Screen;
            Check(question.Heading.text.Contains("2") && events.currentSelectedGameObject==question.Cancel.gameObject
                && !slots.Cards[1].Click.IsInteractable() && session==null,"delete confirmation focus");
            Check(question.Photo.texture==slots.Cards[1].Photo.texture,"same delete photo");
            Shot("12-confirm");
            Click(question.Cancel);
            MouseAt(new Vector2(3,3));
            yield return flip;
            At(Page.Slots);
            Check(File.ReadAllBytes(FileFor(2)).SequenceEqual(second) &&
                events.currentSelectedGameObject==slots.Cards[1].gameObject,"cancel deletion");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.DpadUp));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return wait;
            Check(events.currentSelectedGameObject==pin.gameObject,"gamepad selects cross");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return flip;
            At(Page.Reset);
            Check(events.currentSelectedGameObject==((ResetView)menus.Current.Screen).Cancel.gameObject,"safe default");
            Click(((ResetView)menus.Current.Screen).Close);
            yield return flip;
            At(Page.Slots);
            Check(File.ReadAllBytes(FileFor(2)).SequenceEqual(second),"close deletion");
            Click(pin);
            yield return flip;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return flip;
            At(Page.Slots);
            Check(File.ReadAllBytes(FileFor(2)).SequenceEqual(second),"escape deletion");
            Click(pin);
            yield return flip;
            question=(ResetView)menus.Current.Screen;
            File.SetLastWriteTimeUtc(FileFor(2),File.GetLastWriteTimeUtc(FileFor(2)).AddMinutes(3));
            Click(question.Create);
            yield return wait;
            At(Page.Reset);
            Check(!question.Create.IsInteractable() && File.ReadAllBytes(FileFor(2)).SequenceEqual(second),
                "a newer save survived");
            Click(question.Cancel);
            yield return flip;
            Click(pin);
            yield return flip;
            Click(((ResetView)menus.Current.Screen).Create);
            yield return flip;
            yield return rendered;
            At(Page.Slots);
            Check(!pin.gameObject.activeSelf && !File.Exists(FileFor(2)) && !File.Exists(FileFor(2)+".bak")
                && slots.Cards[1].Caption.text.Contains(Loc.Get("Menu.EmptySlot")) && slots.Cards[1].Click.IsInteractable()
                && File.ReadAllBytes(FileFor(1)).SequenceEqual(first) && File.ReadAllBytes(FileFor(3)).SequenceEqual(third),
                "just the requested slot became free");
            Check(!File.Exists(PhotoFile(2))&&slots.Cards[1].Photo.texture==stock[1]&&
                slots.Cards[1].Photo.uvRect==stockCrops[1]&&FarmSave.ReadPhoto(FileFor(1)).SequenceEqual(winter),
                "photo removed, stock illustration restored, neighbour photo intact");
            Shot("13-slot-free");
            Click(slots.Cards[1].Click);
            yield return flip;
            Check(session?.Me?.OnBus==true,"empty slot starts a new farm");
            Save(true);
            End(true);
            var latest=FarmSave.ReadPhoto(FileFor(2));
            yield return wait;
            Check(latest!=null&&FarmSave.ReadPhoto(FileFor(2)).SequenceEqual(latest),
                "exit photo written before returning, survives an unfinished autosave");
            At(Page.Title);
            Click(((TitleView)menus.Current.Screen).Play.Click);
            yield return deal;
            Click(((PlayView)menus.Current.Screen).Host.Click);
            yield return deal;
            At(Page.Slots);
            slots=(SlotsView)menus.Current.Screen;
            Check(slots.Delete[1].gameObject.activeSelf,"new save in reused slot");
            var fresh=File.ReadAllBytes(FileFor(2));
            // Move from each tilted print to its corner, then press and release
            // the mouse at that exact screen position, including on slot one.
            foreach(int index in new[]{2,0})
            {
                var cross=slots.Delete[index];
                Vector2 at=Point(cross);
                MouseAt(Point(slots.Cards[index].Click));
                yield return wait;
                MouseAt(at);
                yield return wait;
                Check(Vector2.Distance(at,Point(cross))<.1f,"stationary corner "+index);
                MouseAt(at,true);
                yield return null;
                MouseAt(at);
                yield return flip;
                At(Page.Reset);
                question=(ResetView)menus.Current.Screen;
                Check(question.Heading.text==Loc.Format("Menu.DeleteSlot",index+1)&&session==null,
                    "correct confirmation for tilted card "+index);
                MouseAt(Point(question.Create));
                yield return wait;
                MouseAt(Point(question.Create),true);
                yield return null;
                MouseAt(Point(question.Create));
                yield return flip;
                At(Page.Slots);
                Check(!cross.gameObject.activeSelf&&!File.Exists(FileFor(index+1))&&!File.Exists(FileFor(index+1)+".bak")
                    &&File.ReadAllBytes(FileFor(2)).SequenceEqual(fresh),"host slot deletion "+index);
                if(index==2)Check(File.ReadAllBytes(FileFor(1)).SequenceEqual(first),"first file unchanged");
            }
            Check(!File.Exists(PhotoFile(1))&&!File.Exists(PhotoFile(3))&&FarmSave.ReadPhoto(FileFor(2))!=null,
                "only the reused slot has a picture");
            Shot("14-host-outer-free");
            Debug.Log("Island photos passed | legacy, three farms, host, autosave, confirmation, delete and reuse");
            Click(slots.Close);
            yield return deal;
            Click(((PlayView)menus.Current.Screen).Close);
            yield return deal;
            At(Page.Title);
            Debug.Log("Slot deletion checked on all three cards with mouse, gamepad, cancel, close, escape, changed file, neighbours, fresh start and host");
            for(int i=1;i<=FarmSave.SlotCount;i++)
            {
                File.Delete(FileFor(i));
                File.Delete(FileFor(i)+".bak");
                File.Delete(FarmSave.PhotoPath(FileFor(i)));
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
