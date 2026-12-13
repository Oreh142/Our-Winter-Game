using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using LitMotion;
using Vysota.Net;
using Object=UnityEngine.Object;

namespace Vysota
{
    // The canvas remains native resolution. Only the 3D camera is reduced to a 360-line image.
    public sealed partial class StationUI
    {
        readonly FarmGame game;
        readonly Font block=Resources.Load<Font>("RussoOne-Regular");
        readonly Font type=Resources.Load<Font>("PTMono-Regular");
        static readonly Color Ink=C(0x161e20), Paper=C(0xffedc3), Rust=C(0xc74024),
            Amber=C(0xffbd52), Sky=C(0x82ced2), Muted=C(0xc6c5ac), Soot=C(0x121c20,.89f);
        static Color C(int hex,float a=1)=>new Color((hex>>16)/255f,((hex>>8)&255)/255f,(hex&255)/255f,a);
        static readonly Vector2 TL=new(0,1),TR=new(1,1),Mid=new(.5f,.5f),BL=new(0,0),BC=new(.5f,0),BR=new(1,0),TC=new(.5f,1);
        public RectTransform Canvas{get;}
        RectTransform home,sheet,hud,toast;
        Text message;

        int motion;
        enum Page{Workshop,Tuning,Hatchery,Atlas,Ledger,Garage,None,Title,Link,Options,Help,Pause,Recipes,Connect,Reset}
        Page page;
        public bool Blocked=>page!=Page.None;

        public StationUI(FarmGame owner)
        {
            game=owner;
            var canvas=new GameObject("Пульт",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            canvas.layer=5;
            Canvas=canvas.GetComponent<RectTransform>();
            canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var scale=canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution=new Vector2(1280,720);scale.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var events=new GameObject("Ввод",typeof(EventSystem),typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h,Vector2? anchor=null)
        {
            var tr=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            tr.gameObject.layer=5;
            tr.SetParent(parent,false);
            var a=anchor??TL;tr.pivot=a;tr.anchorMin=tr.anchorMax=a;
            tr.anchoredPosition=new Vector2(x,-y);tr.sizeDelta=new Vector2(w,h);return tr;
        }
        static RectTransform Fill(Transform parent,string name)
        {
            var t=Rect(parent,name,0,0,0,0);t.anchorMin=BL;t.anchorMax=TR;t.offsetMin=t.offsetMax=Vector2.zero;return t;
        }
        static void Remove(ref RectTransform t)
        {
            if(t){t.gameObject.SetActive(false);Object.Destroy(t.gameObject);}
            t=null;
        }
        static Image Box(Transform parent,float x,float y,float w,float h,Color color,Vector2? anchor=null)
        {
            var b=Rect(parent,"Плашка",x,y,w,h,anchor).gameObject.AddComponent<Image>();
            b.color=color;b.raycastTarget=false;return b;
        }
        Text Label(Transform parent,string s,float x,float y,float w,float h,int size,Color color,
            bool bold=false,TextAnchor align=TextAnchor.MiddleLeft,Vector2? anchor=null)
        {
            var tr=Rect(parent,s.Length>0?s:"Текст",x,y,w,h,anchor);
            var l=tr.gameObject.AddComponent<Text>();
            l.font=bold?block:type;l.fontSize=size;l.text=s;l.color=color;l.alignment=align;
            l.horizontalOverflow=HorizontalWrapMode.Overflow;l.verticalOverflow=VerticalWrapMode.Overflow;
            l.supportRichText=false;l.raycastTarget=false;return l;
        }
        Text Center(Transform tr,string s,int size,Color color,bool bold=false)
            =>Label(tr,s,0,0,1,1,size,color,bold,TextAnchor.MiddleCenter,Mid);
        static void Fade(RectTransform tr)
        {
            var cg=tr.gameObject.AddComponent<CanvasGroup>();cg.alpha=0;
            LMotion.Create(0f,1f,.24f).WithEase(Ease.OutCubic).Bind(x=>{if(cg)cg.alpha=x;});
        }
        RectTransform ButtonAt(Transform parent,string s,float x,float y,float w,float h,Action action,bool primary=false,int font=17)
        {
            Image bg=Box(parent,x,y,w,h,Color.white);bg.raycastTarget=true;
            var b=bg.gameObject.AddComponent<Button>();b.targetGraphic=bg;
            var c=b.colors;c.normalColor=primary?Rust:C(0x1f3032,.96f);
            c.highlightedColor=primary?C(0xe7562f):C(0x405853);c.selectedColor=c.highlightedColor;
            c.disabledColor=C(0x334244);c.pressedColor=C(0x9c331e);c.fadeDuration=.07f;b.colors=c;
            b.navigation=new Navigation{mode=Navigation.Mode.None};
            Bevel(bg.transform,w,h);
            Center(bg.transform,s,font,Paper,true);
            b.onClick.AddListener(()=>{game.Click();action();});
            return bg.rectTransform;
        }
        void Brand(Transform tr)
        {
            // A small enamel sunrise over three receding furrows.
            var mark=Box(tr,0,0,57,57,Rust).rectTransform;
            for(int i=-11;i<=11;i++){
                float y=Mathf.Sqrt(121-i*i);
                Box(mark,28+i,25-y,1.25f,y+1,Paper);
            }
            Box(mark,7,27,43,2,Paper);
            for(int i=-2;i<=2;i++)
                Box(mark,27+i*4,31,2,18,Paper).rectTransform.localRotation=Quaternion.Euler(0,0,i*17f);
            Label(tr,"ГЛАВНОЕ УПРАВЛЕНИЕ",76,3,320,25,15,Muted);
            Label(tr,"ОБЛАЧНЫХ ХОЗЯЙСТВ",76,25,320,25,16,Paper,true);
        }
        public void Home()
        {
            if(page==Page.Tuning)DisposeTuning();
            Remove(ref sheet);Remove(ref hud);Remove(ref home);Remove(ref toast);
            page=Page.Title;
            home=Fill(Canvas,"Титульный экран");
            var tr=Rect(home,"Совхоз",70,0,490,590,new Vector2(0,.5f));
            Brand(tr);
            Box(tr,0,87,73,5,Amber);
            Label(tr,"Our Winter",0,103,556,83,73,C(0x213143),true);
            Label(tr,"Our Winter",0,98,556,83,73,Paper,true);
            Label(tr,"Game",0,172,493,107,95,C(0x213143),true);
            Label(tr,"Game",0,166,493,107,95,Sky,true);
            bool save=FarmSave.Exists;
            ButtonAt(tr,save?"ПРОДОЛЖИТЬ":"НАЧАТЬ СМЕНУ",0,321,308,54,()=>game.Begin(Mode.Solo,true,save),true,20);
            ButtonAt(tr,"СЕТЕВАЯ ИГРА",0,383,308,51,Link);
            if(save)ButtonAt(tr,"НОВАЯ СМЕНА",0,442,308,46,()=>Confirm(()=>game.Begin(Mode.Solo,true,false)));
            int shift=save?54:0;
            ButtonAt(tr,"НАСТРОЙКИ",0,442+shift,181,44,Options,false,15);
            ButtonAt(tr,"ВЫХОД",189,442+shift,119,44,game.Quit,false,15);
            ButtonAt(tr,"ПАМЯТКА РАБОТНИКА",0,494+shift,308,42,Help,false,15);
            var tag=Rect(home,"Остров", -42,-36,269,55,BR);
            Box(tag,0,0,269,55,C(0x172326,.75f));
            Box(tag,0,0,4,55,Amber);
            Label(tag,"СТАНЦИЯ ВЫСОТА",18,6,245,23,16,Paper,true);
            Label(tag,"1 948 м над уровнем моря",18,27,240,21,14,Muted);
            Fade(home);
        }
        RectTransform Sheet(Page next,string title,float height=480,float width=680)
        {
            game.ResetPenTool();game.ResetTableTool();game.ResetSproutTool();
            if(page==Page.Tuning)DisposeTuning();
            Remove(ref sheet);page=next;
            if(toast)toast.gameObject.SetActive(false);
            if(home)home.gameObject.SetActive(false);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            sheet=Fill(Canvas,title);
            var veil=sheet.gameObject.AddComponent<Image>();veil.color=C(0x0d151a,.58f);
            var tr=Box(sheet,0,0,width,height,C(0x182427,.985f),Mid).rectTransform;
            Bevel(tr,width,height);
            Box(tr,0,0,width,5,Rust);
            Label(tr,title,34,25,width-100,40,29,Paper,true);
            ButtonAt(tr,"X",width-72,26,40,38,Back);
            Box(tr,34,81,width-68,1,C(0x607067));
            Fade(sheet);
            return tr;
        }
        public void CloseSheet()
        {
            if(page==Page.Tuning)DisposeTuning();
            Remove(ref sheet);page=Page.None;
            if(hud)hud.gameObject.SetActive(true);
        }
        public void Back()
        {
            if(page==Page.Tuning){Garage();return;}
            if(page==Page.Connect){game.End(false);return;}
            if(page==Page.Title)return;
            if(page==Page.None){Pause();return;}
            if(game.Play!=null){
                if(page==Page.Options||page==Page.Help)Pause();else game.Resume();
            }else{
                CloseSheet();home.gameObject.SetActive(true);page=Page.Title;
            }
        }
        public void Wait()
        {
            var tr=Sheet(Page.Connect,"ВЫЗОВ СТАНЦИИ",245);
            Label(tr,"Ожидаем ответ хозяина и снимок фермы…",34,98,586,37,18,Paper);
            ButtonAt(tr,"ОТМЕНА",34,158,180,49,Back);
        }
        void Confirm(Action start)
        {
            if(!FarmSave.Exists){start();return;}
            var tr=Sheet(Page.Reset,"НОВАЯ СМЕНА",274);
            Label(tr,"Новая ферма займёт место текущей при сохранении.",34,101,610,38,19,Paper);
            ButtonAt(tr,"СОЗДАТЬ ФЕРМУ",34,175,288,55,start,true);
            ButtonAt(tr,"НАЗАД",334,175,310,55,Back);
        }
        void Link()
        {
            var tr=Sheet(Page.Link,"СЕТЕВАЯ ИГРА",520,744);
            Label(tr,"СОЗДАТЬ СМЕНУ",34,98,650,28,17,Amber,true);
            Label(tr,FarmSave.Exists?"Будет открыта сохранённая ферма.":"Будет создана ваша первая ферма.",34,129,660,27,17,Muted);
            ButtonAt(tr,"STEAM   /   ДРУЗЬЯ",34,169,330,51,()=>game.Begin(Mode.Steam,true,FarmSave.Exists),true);
            ButtonAt(tr,"TCP   /   ПОРТ 27480",376,169,334,51,()=>game.Begin(Mode.Socket,true,FarmSave.Exists));
            Label(tr,"ПРИСОЕДИНИТЬСЯ",34,249,650,28,17,Amber,true);
            var field=Box(tr,34,290,676,52,Paper);field.raycastTarget=true;
            var input=field.gameObject.AddComponent<InputField>();
            var body=Label(field.transform,"",14,0,640,52,20,Ink);
            input.textComponent=body;input.targetGraphic=field;
            input.placeholder=Label(field.transform,"SteamID64 друга или IP-адрес",14,0,640,52,18,C(0x716f5b));
            input.characterLimit=48;input.lineType=InputField.LineType.SingleLine;
            input.customCaretColor=true;input.caretColor=Rust;input.selectionColor=C(0xcd9d50,.5f);
            ButtonAt(tr,"ВОЙТИ ЧЕРЕЗ STEAM",34,357,330,50,()=>Join(Mode.Steam,input.text),true);
            ButtonAt(tr,"ВОЙТИ ПО IP",376,357,334,50,()=>Join(Mode.Socket,input.text));
            Label(tr,"SteamID хозяина виден в меню Esc.  Для Steam нужен Spacewar (480).\nДо 8 работников. Играйте с теми, кому доверяете.",34,428,684,60,16,Muted);
        }
        void Join(Mode mode,string text)
        {
            if(string.IsNullOrWhiteSpace(text)){Toast("Введите адрес хозяина");return;}
            game.Begin(mode,false,false,text);
        }
        void Pause()
        {
            var tr=Sheet(Page.Pause,game.Mode==Mode.Solo?"ПЕРЕРЫВ":"СЕТЕВАЯ СМЕНА",536,580);
            var play=game.Play;
            Label(tr,play.Label,34,94,520,30,17,Sky);
            if(game.Mode==Mode.Steam)ButtonAt(tr,"КОПИРОВАТЬ",392,92,154,35,()=>{
                GUIUtility.systemCopyBuffer=play.Label.Substring(play.Label.LastIndexOf(' ')+1);Toast("SteamID скопирован");
            },false,13);
            ButtonAt(tr,"ВЕРНУТЬСЯ",34,145,512,54,game.Resume,true);
            ButtonAt(tr,"РЮКЗАК",34,208,250,47,Recipes);
            ButtonAt(tr,"ПАМЯТКА",296,208,250,47,Help);
            ButtonAt(tr,"ГАРАЖ И ОБЛИК",34,264,250,47,Garage);
            ButtonAt(tr,"ФОТОГРАФИИ",296,264,250,47,game.OpenPhotos);
            ButtonAt(tr,"M    УЧАСТКИ",34,320,250,47,Atlas);
            ButtonAt(tr,"P    БРИГАДА",296,320,250,47,Ledger);
            ButtonAt(tr,"НАСТРОЙКИ",34,376,512,47,Options);
            ButtonAt(tr,play.Host?"СОХРАНИТЬ И ВЫЙТИ В МЕНЮ":"ПОКИНУТЬ СМЕНУ",34,432,512,47,()=>game.End());
            Label(tr,game.Mode==Mode.Solo?"Время остановлено":"Время идёт   /   Работников  "+play.World.Workers.Count,34,487,520,26,15,Muted);
        }
        void Options()
        {
            var tr=Sheet(Page.Options,"НАСТРОЙКИ",500,630);
            string[] names={"Музыка","Окружение и эффекты","Чувствительность мыши","Движение камеры и тряска"};
            for(int i=0;i<4;i++){
                int n=i,y=107+i*63;
                Label(tr,names[i],34,y,324,46,19,Paper);
                var value=Label(tr,"",407,y,106,46,20,Amber,true,TextAnchor.MiddleCenter);
                void Adjust(int dir){
                    float v=n==0?game.Music:n==1?game.Effects:n==2?game.Sensitivity:game.Motion;
                    if(dir!=0)game.Setting(n,v+dir*(n==2?.02f:n==3?.10f:.05f));
                    v=n==0?game.Music:n==1?game.Effects:n==2?game.Sensitivity:game.Motion;
                    value.text=n==2?v.ToString("F2"):Mathf.RoundToInt(v*100)+"%";
                }
                Adjust(0);
                ButtonAt(tr,"-",353,y,47,46,()=>Adjust(-1));
                ButtonAt(tr,"+",522,y,47,46,()=>Adjust(1));
            }
            ButtonAt(tr,"ОКНО   /   ВЕСЬ ЭКРАН",34,389,339,55,()=>{
                if(Screen.fullScreen)Screen.SetResolution(1600,900,FullScreenMode.Windowed);
                else Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            });
            ButtonAt(tr,"ГОТОВО",384,389,212,55,Back,true);
        }
        void Help()
        {
            var tr=Sheet(Page.Help,"ПАМЯТКА РАБОТНИКА",656,926);
            string[] rows={
                "WASD    Мышь","Идите и осматривайтесь. Shift — бег, пробел — прыжок.",
                "E    или ПКМ","Полить и собрать. У колодца крутите ручку мышью.",
                "1  2  3","Выберите семена. Посадите их на свободной земле.",
                "4   5   /   E","Станки в Tab. Установите технику. E — заполнить бак.",
                "Tab   /   B   /   G","Рюкзак, загоны и икра, оседлать рыбу или слезть.",
                "ЛКМ   /   N   /   C","Серп или рубка, посадка дерева, леска из авто или седла.",
                "Станция","E — сдать груз у почты. F — зацепиться за поезд.",
                "Скамья","E — сесть, A/D — подвинуться, F3 — фото.",
                "F   /   Q   /   H","Водитель, пассажир, гараж и тюнинг. X — выпрыгнуть.",
                "Полёт","WASD и мышь, Shift — газ, пробел — взлёт, Ctrl — посадка.",
                "Рыбалка","Ночью с авто или рыбы. ЛКМ — забросить, ПКМ — смотать.",
                "Трактор","E — сесть, Q — прыжок, пробел — занос, T — стропа.",
                "M   /   P","Карта и покупка островов. Уровень и навыки бригады."
            };
            for(int i=0;i<rows.Length/2;i++){
                Label(tr,rows[i*2],34,89+37*i,173,44,17,Amber,true);
                Label(tr,rows[i*2+1],207,89+37*i,607,44,16,Paper);
            }
            ButtonAt(tr,"ПОНЯТНО",34,586,220,53,Back,true);
            Label(tr,"F2   Скрыть или вернуть интерфейс и руки.",278,587,550,50,16,Muted);
        }
        public void Toast(string text,float seconds=2.7f)
        {
            if(string.IsNullOrEmpty(text))return;
            if(!toast){
                toast=Box(Canvas,0,94,760,44,C(0x111c20,.94f),TC).rectTransform;
                message=Center(toast,"",17,Paper);
                message.horizontalOverflow=HorizontalWrapMode.Wrap;
                message.resizeTextForBestFit=true;message.resizeTextMinSize=12;message.resizeTextMaxSize=17;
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
