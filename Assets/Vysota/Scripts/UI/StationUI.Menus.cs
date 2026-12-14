using TMPro;
using System;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        public void Wait()
        {
            Sheet(Page.Connect,"ВЫЗОВ СТАНЦИИ");

            BindButton(((ConnectView)view).Cancel,"ОТМЕНА",Back);
        }
        void Confirm(Action start)
        {
            if(!FarmSave.Exists){start();return;}
            Sheet(Page.Reset,"НОВАЯ СМЕНА");

            BindButton(((ResetView)view).Create,"СОЗДАТЬ ФЕРМУ",start);
            BindButton(((ResetView)view).Cancel,"НАЗАД",Back);
        }
        void Link()
        {
            Sheet(Page.Link,"СЕТЕВАЯ ИГРА");

            BindText(((LinkView)view).SaveInfo,FarmSave.Exists?"Будет открыта сохранённая ферма.":"Будет создана ваша первая ферма.");
            BindButton(((LinkView)view).HostSteam,"STEAM   /   ДРУЗЬЯ",()=>game.Begin(Mode.Steam,true,FarmSave.Exists));
            BindButton(((LinkView)view).HostTcp,"TCP   /   ПОРТ 27480",()=>game.Begin(Mode.Socket,true,FarmSave.Exists));

            var field=((LinkView)view).AddressFrame;field.raycastTarget=true;
            var input=field.GetComponent<TMP_InputField>();
            var body=((LinkView)view).AddressText;
            input.textComponent=body;input.targetGraphic=field;
            input.placeholder=((LinkView)view).Placeholder;
            input.characterLimit=48;input.lineType=TMP_InputField.LineType.SingleLine;
            input.customCaretColor=true;input.caretColor=Rust;input.selectionColor=C(0xcd9d50,.5f);
            BindButton(((LinkView)view).JoinSteam,"ВОЙТИ ЧЕРЕЗ STEAM",()=>Join(Mode.Steam,input.text));
            BindButton(((LinkView)view).JoinTcp,"ВОЙТИ ПО IP",()=>Join(Mode.Socket,input.text));

        }
        void Join(Mode mode,string text)
        {
            if(string.IsNullOrWhiteSpace(text)){Toast("Введите адрес хозяина");return;}
            game.Begin(mode,false,false,text);
        }
        void Pause()
        {
            Sheet(Page.Pause,game.Mode==Mode.Solo?"ПЕРЕРЫВ":"СЕТЕВАЯ СМЕНА");
            var play=game.Play;
            BindText(((PauseView)view).SessionLabel,play.Label);
            if(game.Mode==Mode.Steam)BindButton(((PauseView)view).CopySteamId,"КОПИРОВАТЬ",()=>{
                GUIUtility.systemCopyBuffer=play.Label.Substring(play.Label.LastIndexOf(' ')+1);Toast("SteamID скопирован");
            });
            BindButton(((PauseView)view).Resume,"ВЕРНУТЬСЯ",game.Resume);
            BindButton(((PauseView)view).Inventory,"РЮКЗАК",HudScreen.Recipes);
            BindButton(((PauseView)view).Help,"ПАМЯТКА",Help);
            BindButton(((PauseView)view).Garage,"ГАРАЖ И ОБЛИК",GarageScreen.Garage);
            BindButton(((PauseView)view).Photos,"ФОТОГРАФИИ",game.OpenPhotos);
            BindButton(((PauseView)view).Atlas,"КАРТА",NavigationScreen.Atlas);
            BindButton(((PauseView)view).Ledger,"БРИГАДА",NavigationScreen.Ledger);
            BindButton(((PauseView)view).Settings,"НАСТРОЙКИ",Options);
            BindButton(((PauseView)view).Leave,play.Host?"СОХРАНИТЬ И ВЫЙТИ В МЕНЮ":"ПОКИНУТЬ СМЕНУ",()=>game.End());
            BindText(((PauseView)view).TimeStatus,game.Mode==Mode.Solo?"Время остановлено":"Время идёт   /   Работников  "+play.World.Workers.Count);
        }
        void Options()
        {
            Sheet(Page.Options,"НАСТРОЙКИ");
            string[] names={"Музыка","Окружение и эффекты","Чувствительность мыши","Движение камеры и тряска"};
            for(int i=0;i<4;i++){
                int n=i;
                BindText(((OptionsView)view).SettingNames[i],names[i]);
                var value=((OptionsView)view).Values[i];
                void Adjust(int dir){
                    float v=n==0?game.Music:n==1?game.Effects:n==2?game.Sensitivity:game.Motion;
                    if(dir!=0)game.Setting(n,v+dir*(n==2?.02f:n==3?.10f:.05f));
                    v=n==0?game.Music:n==1?game.Effects:n==2?game.Sensitivity:game.Motion;
                    value.text=n==2?v.ToString("F2"):Mathf.RoundToInt(v*100)+"%";
                }
                Adjust(0);
                BindButton(((OptionsView)view).Decrease[i],"-",()=>Adjust(-1));
                BindButton(((OptionsView)view).Increase[i],"+",()=>Adjust(1));
            }
            BindButton(((OptionsView)view).Fullscreen,"ОКНО   /   ВЕСЬ ЭКРАН",()=>{
                if(Screen.fullScreen)Screen.SetResolution(1600,900,FullScreenMode.Windowed);
                else Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            });
            BindButton(((OptionsView)view).Done,"ГОТОВО",Back);
        }
        void Help()
        {
            Sheet(Page.Help,"ПАМЯТКА РАБОТНИКА");
            string[] rows={
                "Ходьба и обзор","WASD и мышь / левый и правый стики.",
                "Shift, Пробел / LB, A","Бег и прыжок. В полёте — ускорение и набор высоты.",
                "E / X","Взаимодействие со станком, почтой или транспортом.",
                "ЛКМ / RT","Применить предмет в руке. Сажать, поливать, строить, рубить и собирать.",
                "ПКМ / LT","Отмена, место пассажира, стропа, занос. Удерживайте, чтобы разобрать.",
                "Колесо / ← →","Сменить предмет на панели. В рюкзаке переносите предметы между ячейками.",
                "Tab / Y","Рюкзак. Отсюда доступны станки, гараж и загоны.",
                "Esc / Menu","Пауза. Здесь карта, навыки, настройки, сохранение и выход.",
                "Меню геймпада","Крестовина и A — выбор, B — назад. Правый стик и RT/LT — курсор.",
                "Колодец","A/D, мышь или левый стик. Esc или B — закончить.",
                "Поезд","E / X — зацепиться или сдать груз. ПКМ / LT — сойти.",
                "Транспорт","Ctrl / B — снизиться. Удерж. E / X — выпрыгнуть из авто в воздухе.",
                "Рыбалка","ЛКМ / RT — забросить и тянуть. ПКМ / LT — смотать."
            };
            for(int i=0;i<rows.Length/2;i++){
                BindText(((HelpView)view).Controls[i],rows[i*2]);
                BindText(((HelpView)view).Descriptions[i],rows[i*2+1]);
            }
            BindButton(((HelpView)view).Done,"ПОНЯТНО",Back);

        }
    }
}
