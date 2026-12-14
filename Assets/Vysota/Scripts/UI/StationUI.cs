using TMPro;
using Text = TMPro.TMP_Text;
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using LitMotion;
using Vysota.Net;
using Object=UnityEngine.Object;

namespace Vysota
{
    // The canvas remains native resolution. Only the 3D camera is reduced to a 360-line image.
    public sealed partial class StationUI
    {
        internal readonly IStationActions game;
        internal static Color Ink => GameConfig.Active.Theme.Ink;
        internal static Color Paper => GameConfig.Active.Theme.Paper;
        internal static Color Rust => GameConfig.Active.Theme.Rust;
        internal static Color Amber => GameConfig.Active.Theme.Amber;
        internal static Color Sky => GameConfig.Active.Theme.Sky;
        internal static Color Muted => GameConfig.Active.Theme.Muted;
        internal static readonly Color Soot=C(0x121c20,.89f);
        internal RawImage WorldSurface => rootView.WorldSurface;
        internal static Color C(int hex,float a=1)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f,a);
        internal static readonly Vector2 TL=new(0,1),TR=new(1,1),Mid=new(.5f,.5f),BL=new(0,0),BC=new(.5f,0),BR=new(1,0),TC=new(.5f,1);
        public RectTransform Canvas{get;}
        internal RectTransform home,sheet,hud,toast;
        Text message;
        readonly Image padPointer;
        internal string Key(Control control) => game.Inputs.Label(control);

        int motion;
        internal enum Page{Workshop,Tuning,Hatchery,Atlas,Ledger,Garage,None,Title,Link,Options,Help,Pause,Recipes,Connect,Reset}
        internal Page page;
        public bool Blocked=>page!=Page.None;

        public readonly CombatHudPresenter CombatHudScreen;
        public readonly GaragePresenter GarageScreen;
        public readonly HatcheryPresenter HatcheryScreen;
        public readonly HudPresenter HudScreen;
        public readonly NavigationPresenter NavigationScreen;
        public readonly PackPresenter PackScreen;
        public readonly TuningPresenter TuningScreen;
        public readonly WellPresenter WellScreen;
        public readonly WorkshopPresenter WorkshopScreen;
        readonly UIRootView rootView;
        internal StationScreen view;

        public StationUI(IStationActions owner, UIRootView prefab)
        {
            game = owner;
            CombatHudScreen = new CombatHudPresenter(this);
            GarageScreen = new GaragePresenter(this);
            HatcheryScreen = new HatcheryPresenter(this);
            HudScreen = new HudPresenter(this);
            NavigationScreen = new NavigationPresenter(this);
            PackScreen = new PackPresenter(this);
            TuningScreen = new TuningPresenter(this);
            WellScreen = new WellPresenter(this);
            WorkshopScreen = new WorkshopPresenter(this);
            rootView = Object.Instantiate(prefab);
            game.Inputs.AttachUI(rootView.GetComponentInChildren<InputSystemUIInputModule>(true));
            Canvas = rootView.Canvas;
            padPointer = new GameObject("Gamepad Cursor", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            padPointer.transform.SetParent(Canvas, false);
            padPointer.rectTransform.sizeDelta = new Vector2(13,13);
            padPointer.rectTransform.localRotation = Quaternion.Euler(0,0,45);
            padPointer.color = Amber;
            padPointer.raycastTarget = false;
            var outline = padPointer.gameObject.AddComponent<Outline>();
            outline.effectColor = Ink;
            outline.effectDistance = new Vector2(2,2);
            padPointer.gameObject.SetActive(false);
        }

        public void UpdatePointer()
        {
            bool show=Blocked&&game.Inputs.CursorActive;
            HudPresenter.Active(padPointer,show);
            if(Blocked)Cursor.visible=!show;
            if(!show)return;
            var canvas=Canvas.GetComponent<Canvas>();
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(Canvas,game.Inputs.PointerPosition,canvas.worldCamera,out var position))
                padPointer.rectTransform.anchoredPosition=position;
            padPointer.transform.SetAsLastSibling();
        }

        internal RectTransform Open(string id)
        {
            view = rootView.Open(id);
            return (RectTransform)view.transform;
        }

        internal Button BindButton(Button button, string caption, Action action)
        {
            button.gameObject.SetActive(true);
            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label) label.text = caption;
            button.onClick.AddListener(() => { game.Click(); action(); });
            return button;
        }

        internal static TMP_Text BindText(TMP_Text label, string value)
        {
            label.text = value;
            return label;
        }

        internal static void Remove(ref RectTransform instance)
        {
            if (instance) { instance.gameObject.SetActive(false); Object.Destroy(instance.gameObject); }
            instance = null;
        }

        internal static void Fade(RectTransform tr)
        {
            var group = tr.GetComponent<CanvasGroup>();
            group.alpha = 0;
            LMotion.Create(0f,1f,.24f).WithEase(Ease.OutCubic).Bind(x => { if (group) group.alpha=x; });
        }

        public void Home()
        {
            if(page==Page.Tuning)TuningScreen.DisposeTuning();
            Remove(ref sheet);Remove(ref hud);Remove(ref home);Remove(ref toast);
            page=Page.Title;
            home=Open("Title");

            bool save=FarmSave.Exists;
            BindButton(((TitleView)view).Begin,save?Loc.Get("Menu.Continue"):Loc.Get("Menu.Start"),()=>game.Begin(Mode.Solo,true,save));
            BindButton(((TitleView)view).Multiplayer,Loc.Get("Menu.Multiplayer"),Link);
            if(save)BindButton(((TitleView)view).NewFarm,Loc.Get("Menu.New"),()=>Confirm(()=>game.Begin(Mode.Solo,true,false)));
            ((TitleView)view).NewFarm.gameObject.SetActive(save);
            BindButton(((TitleView)view).Settings,Loc.Get("Menu.Settings"),Options);
            BindButton(((TitleView)view).Quit,Loc.Get("Menu.Quit"),game.Quit);
            BindButton(((TitleView)view).Help,Loc.Get("Menu.Guide"),Help);

            Fade(home);
        }
        internal void Sheet(Page next,string title)
        {
            game.ResetPenTool();game.ResetTableTool();game.ResetSproutTool();
            if(page==Page.Tuning)TuningScreen.DisposeTuning();
            Remove(ref sheet);page=next;
            if(toast)toast.gameObject.SetActive(false);
            if(home)home.gameObject.SetActive(false);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            sheet=Open(next.ToString());
            var veil=sheet.GetComponent<Image>();veil.color=C(0x0d151a,.58f);

            BindText(view.Heading,title);
            BindButton(view.Close,"X",Back);

            Fade(sheet);
        }
        public void CloseSheet()
        {
            if(page==Page.Tuning)TuningScreen.DisposeTuning();
            Remove(ref sheet);page=Page.None;
            if(hud)hud.gameObject.SetActive(true);
        }
        public void Back()
        {
            if(page==Page.Tuning){GarageScreen.Garage();return;}
            if(page==Page.Connect){game.End(false);return;}
            if(page==Page.Title)return;
            if(page==Page.None){Pause();return;}
            if(game.Play!=null){
                if(page==Page.Options||page==Page.Help)Pause();else game.Resume();
            }else{
                CloseSheet();home.gameObject.SetActive(true);page=Page.Title;
            }
        }
        public void Toast(string text,float seconds=2.7f)
        {
            if(string.IsNullOrEmpty(text))return;
            if(!toast){
                toast=Open("Toast");
                message=((ToastView)view).Message;
                message.textWrappingMode=TextWrappingModes.Normal;
                message.enableAutoSizing=true;message.fontSizeMin=12;message.fontSizeMax=17;
            }
            toast.SetAsLastSibling();toast.gameObject.SetActive(true);
            bool inMenu=page==Page.Workshop||page==Page.Recipes||page==Page.Garage||page==Page.Atlas||page==Page.Ledger||page==Page.Tuning||page==Page.Hatchery;
            float height=inMenu?32f:44f;
            toast.sizeDelta=new Vector2(Mathf.Clamp(text.Length*10.4f+62,234,760),height);
            message.rectTransform.sizeDelta=new Vector2(736,height-2);
            message.text=text;
            int token=++motion;
            // Keep the centre clear for phase telegraphs and the dispatch countdown.
            bool fight=!inMenu&&game.Play?.World?.Incursion>0;
            float edge=Canvas.rect.width*.5f-toast.sizeDelta.x-30f;
            bool side=fight&&edge>219f;
            float x=side?edge+toast.sizeDelta.x*.5f:0;
            float top=inMenu?3f:side?19f:fight?137f:93f;
            LMotion.Create(-9f,0f,.18f).WithEase(Ease.OutCubic).Bind(y=>{
                if(toast&&token==motion)toast.anchoredPosition=new Vector2(x,-top+y);
            });
            LMotion.Create(0f,1f,seconds).Bind(t=>{
                if(toast&&token==motion&&t>=.9999f)toast.gameObject.SetActive(false);
            });
        }
    }
}
