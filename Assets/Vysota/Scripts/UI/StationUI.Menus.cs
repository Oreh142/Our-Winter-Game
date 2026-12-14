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
            Sheet(Page.Connect,Loc.Get("Menu.Connecting"));

            BindButton(((ConnectView)view).Cancel,Loc.Get("Menu.Cancel"),Back);
        }
        void Confirm(Action start)
        {
            if(!FarmSave.Exists){start();return;}
            Sheet(Page.Reset,Loc.Get("Menu.New"));

            BindButton(((ResetView)view).Create,Loc.Get("Menu.Create"),start);
            BindButton(((ResetView)view).Cancel,Loc.Get("Menu.Back"),Back);
        }
        void Link()
        {
            Sheet(Page.Link,Loc.Get("Menu.Multiplayer"));

            BindText(((LinkView)view).SaveInfo,FarmSave.Exists?Loc.Get("Menu.LoadFarm"):Loc.Get("Menu.FirstFarm"));
            BindButton(((LinkView)view).HostSteam,Loc.Get("Menu.Steam"),()=>game.Begin(Mode.Steam,true,FarmSave.Exists));
            BindButton(((LinkView)view).HostTcp,Loc.Get("Menu.Tcp"),()=>game.Begin(Mode.Socket,true,FarmSave.Exists));

            var field=((LinkView)view).AddressFrame;field.raycastTarget=true;
            var input=field.GetComponent<TMP_InputField>();
            var body=((LinkView)view).AddressText;
            input.textComponent=body;input.targetGraphic=field;
            input.placeholder=((LinkView)view).Placeholder;
            input.characterLimit=48;input.lineType=TMP_InputField.LineType.SingleLine;
            input.customCaretColor=true;input.caretColor=Rust;input.selectionColor=C(0xcd9d50,.5f);
            BindButton(((LinkView)view).JoinSteam,Loc.Get("Menu.JoinSteam"),()=>Join(Mode.Steam,input.text));
            BindButton(((LinkView)view).JoinTcp,Loc.Get("Menu.JoinIp"),()=>Join(Mode.Socket,input.text));

        }
        void Join(Mode mode,string text)
        {
            if(string.IsNullOrWhiteSpace(text)){Toast(Loc.Get("Menu.EnterAddress"));return;}
            game.Begin(mode,false,false,text);
        }
        void Pause()
        {
            Sheet(Page.Pause,game.Mode==Mode.Solo?Loc.Get("Menu.Pause"):Loc.Get("Menu.Network"));
            var play=game.Play;
            BindText(((PauseView)view).SessionLabel,play.Label);
            if(game.Mode==Mode.Steam)BindButton(((PauseView)view).CopySteamId,Loc.Get("Menu.Copy"),()=>{
                GUIUtility.systemCopyBuffer=play.Label.Substring(play.Label.LastIndexOf(' ')+1);Toast(Loc.Get("Menu.Copied"));
            });
            BindButton(((PauseView)view).Resume,Loc.Get("Menu.Resume"),game.Resume);
            BindButton(((PauseView)view).Inventory,Loc.Get("Hud.Backpack"),HudScreen.Recipes);
            BindButton(((PauseView)view).Help,Loc.Get("Menu.Help"),Help);
            BindButton(((PauseView)view).Garage,Loc.Get("Menu.Garage"),GarageScreen.Garage);
            BindButton(((PauseView)view).Photos,Loc.Get("Menu.Photos"),game.OpenPhotos);
            BindButton(((PauseView)view).Atlas,Loc.Get("Map.Title"),NavigationScreen.Atlas);
            BindButton(((PauseView)view).Ledger,Loc.Get("Ledger.Title"),NavigationScreen.Ledger);
            BindButton(((PauseView)view).Settings,Loc.Get("Menu.Settings"),Options);
            BindButton(((PauseView)view).Leave,play.Host?Loc.Get("Menu.SaveQuit"):Loc.Get("Menu.Leave"),()=>game.End());
            BindText(((PauseView)view).TimeStatus,game.Mode==Mode.Solo?Loc.Get("Menu.Stopped"):Loc.Get("Menu.Running")+play.World.Workers.Count);
        }
        void Options()
        {
            Sheet(Page.Options,Loc.Get("Menu.Settings"));
            string[] names={Loc.Get("Options.Music"),Loc.Get("Options.Effects"),Loc.Get("Options.Sensitivity"),Loc.Get("Options.Motion")};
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
            BindButton(((OptionsView)view).Fullscreen,Loc.Get("Options.Window"),()=>{
                if(Screen.fullScreen)Screen.SetResolution(1600,900,FullScreenMode.Windowed);
                else Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            });
            BindButton(((OptionsView)view).Done,Loc.Get("Options.Done"),Back);
        }
        void Help()
        {
            Sheet(Page.Help,Loc.Get("Menu.Guide"));
            string[] rows={
                Loc.Get("Help.Walk"),Loc.Get("Help.MoveKeys"),
                Loc.Get("Help.JumpKeys"),Loc.Get("Help.Jump"),
                "E / X",Loc.Get("Help.Interact"),
                Loc.Get("Help.PrimaryKeys"),Loc.Get("Help.Primary"),
                Loc.Get("Help.SecondaryKeys"),Loc.Get("Help.Secondary"),
                Loc.Get("Help.ScrollKeys"),Loc.Get("Help.Scroll"),
                "Tab / Y",Loc.Get("Help.Pack"),
                "Esc / Menu",Loc.Get("Help.Pause"),
                Loc.Get("Help.Gamepad"),Loc.Get("Help.Navigation"),
                Loc.Get("Help.Well"),Loc.Get("Help.WellControls"),
                Loc.Get("Help.Train"),Loc.Get("Help.TrainControls"),
                Loc.Get("Help.Transport"),Loc.Get("Help.FlightControls"),
                Loc.Get("Skill.Fishing"),Loc.Get("Help.Fishing")
            };
            for(int i=0;i<rows.Length/2;i++){
                BindText(((HelpView)view).Controls[i],rows[i*2]);
                BindText(((HelpView)view).Descriptions[i],rows[i*2+1]);
            }
            BindButton(((HelpView)view).Done,Loc.Get("Help.Accept"),Back);

        }
    }
}
