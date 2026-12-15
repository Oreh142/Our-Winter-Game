using TMPro;
using Text = TMPro.TMP_Text;
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using LitMotion;
using Object=UnityEngine.Object;

namespace Vysota
{
    // The canvas remains native resolution. Only the 3D camera is reduced to a 360-line image.
    public sealed partial class StationUI
    {
        internal readonly IStationActions game;
        internal static readonly Color Ink = C(0x172120);
        internal static readonly Color Paper = C(0xffebc3);
        internal static readonly Color Rust = C(0xc45430);
        internal static readonly Color Amber = C(0xf6c069);
        internal static readonly Color Sky = C(0x79dec7);
        internal static readonly Color Muted = C(0xc4c6ad);
        internal static readonly Color Soot=C(0x121c20,.89f);
        internal RawImage WorldSurface => rootView.WorldSurface;
        internal static Color C(int hex,float a=1)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f,a);
        internal static readonly Vector2 TL=new(0,1),TR=new(1,1),Mid=new(.5f,.5f),BL=new(0,0),BC=new(.5f,0),BR=new(1,0),TC=new(.5f,1);
        public RectTransform Canvas{get;}
        internal RectTransform sheet,hud,toast;
        Text message;
        readonly Image padPointer;
        readonly InputSystemUIInputModule inputModule;
        internal string Key(Control control) => game.Inputs.Label(control);

        int motion;
        internal enum Page{Workshop,Tuning,Hatchery,Atlas,Ledger,Garage,None,Title,Link,Options,Pause=11,Recipes,Connect,Reset,Play,Slots,Room,Credits,Office}
        Page gameplayPage;
        internal Page page => Menus.Current?.Page ?? gameplayPage;
        public bool Blocked=>page!=Page.None;
        public bool InWorkshop=>page==Page.Workshop;
        public bool Managing=>page==Page.Office;
        public bool PausesSolo=>Blocked&&!Managing;
        public readonly OfficePresenter Office;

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
            Office=new OfficePresenter(this);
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
            inputModule = rootView.GetComponentInChildren<InputSystemUIInputModule>(true);
            game.Inputs.AttachUI(inputModule);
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
            // A pointer leaving the fan can clear selection. Resume directional
            // navigation on the next key/stick input without moving the mouse.
            if (Menus.Current != null && !Menus.Busy && EventSystem.current && !EventSystem.current.currentSelectedGameObject &&
                (inputModule.move.action.WasPerformedThisFrame() || inputModule.submit.action.WasPressedThisFrame()))
                Menus.Current.Focus();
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

        void ResetTools()
        {
            game.ResetPlacement();game.ResetSproutTool();
        }
        internal void Sheet(Page next,string title)
        {
            ResetTools();
            Menus.Reset();
            if(page==Page.Tuning)TuningScreen.DisposeTuning();
            if(page==Page.Office)Office.CloseBay();
            Remove(ref sheet);gameplayPage=next;
            if(toast)toast.gameObject.SetActive(false);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            sheet=Open(next.ToString());
            var veil=sheet.GetComponent<Image>();veil.color=C(0x0d151a,.58f);

            BindText(view.Heading,title);
            BindButton(view.Close,"X",next==Page.Office?game.Resume:Back);

            Fade(sheet);
        }
        public void CloseSheet()
        {
            if(page==Page.Tuning)TuningScreen.DisposeTuning();
            if(page==Page.Office)Office.CloseBay();
            Menus.Reset();
            Remove(ref sheet);gameplayPage=Page.None;
            if(hud)hud.gameObject.SetActive(true);
        }
        public void Toast(string text,float seconds=2.7f)
        {
            if(string.IsNullOrEmpty(text))return;
            if(!toast){
                var notification = (ToastView)rootView.Create("Toast");
                toast=(RectTransform)notification.transform;
                message=notification.Message;
                message.textWrappingMode=TextWrappingModes.Normal;
                message.enableAutoSizing=true;message.fontSizeMin=12;message.fontSizeMax=17;
            }
            toast.SetAsLastSibling();toast.gameObject.SetActive(true);
            bool inMenu=Managing||page==Page.Workshop||page==Page.Recipes||page==Page.Garage||page==Page.Atlas||page==Page.Ledger||page==Page.Tuning||page==Page.Hatchery;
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
            float top=inMenu?3f:Menus.Current!=null?12f:side?19f:fight?137f:93f;
            LMotion.Create(-9f,0f,.18f).WithEase(Ease.OutCubic).Bind(y=>{
                if(toast&&token==motion)toast.anchoredPosition=new Vector2(x,-top+y);
            });
            LMotion.Create(0f,1f,seconds).Bind(t=>{
                if(toast&&token==motion&&t>=.9999f)toast.gameObject.SetActive(false);
            });
        }
    }
}
