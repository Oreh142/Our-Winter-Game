using UnityEngine;
using UnityEngine.InputSystem;
using Button=UnityEngine.UI.Button;
using Image=UnityEngine.UI.Image;
using RawImage=UnityEngine.UI.RawImage;
using Text=UnityEngine.UI.Text;

namespace Vysota
{
    public sealed partial class StationUI
    {
        TuningRoom room;
        RawImage tuningImage;
        Button fitButton, compareButton, previousCar, nextCar;
        Text styleCash, styleCar, fitting, fitPrice, compareText, spinText;
        readonly Button[] styleGroups=new Button[8],styleOptions=new Button[8];
        readonly Text[] fittingNames=new Text[8],fittingStates=new Text[8];
        readonly Image[] fittingSwatch=new Image[8],groupTick=new Image[8],optionTick=new Image[8];
        int tuningSlot,fittingGroup,fittingIndex,seenCash,seenCars;
        uint seenStyle;
        ulong seenCollection;
        bool comparing,turnDrag,previewDirty;
        float lockFitting;

        public void OpenTuning(int slot)
        {
            var world=game.Play?.World;
            if(world==null||slot<1||slot>world.Cars.Count)return;
            var tr=Sheet(Page.Tuning,"ТЮНИНГ",636,1184);
            room=new TuningRoom();
            Button Key(string name,string caption,float x,float y,float width,float height,System.Action click,bool primary=false,int size=16)
            {
                var key=ButtonAt(tr,caption,x,y,width,height,click,primary,size).GetComponent<Button>();
                key.name=name;
                return key;
            }
            previousCar=Key("PrevCar","<",274,24,42,40,()=>SwitchCar(-1));
            styleCar=Label(tr,"",327,22,193,45,19,Paper,true,TextAnchor.MiddleCenter);
            nextCar=Key("NextCar",">",530,24,42,40,()=>SwitchCar(1));
            styleCash=Label(tr,"",671,25,401,37,17,Amber,true,TextAnchor.MiddleRight);
            for(int i=0;i<8;i++)
            {
                int j=i;
                int y=99+49*i;
                var tab=styleGroups[i]=Key("Group"+i,CarParts.Types[i],34,y,166,43,()=>PickGroup(j));
                groupTick[i]=Box(tab.transform,0,0,5,43,Amber);
                var row=styleOptions[i]=Key("Fitting"+i,"",838,y,312,43,()=>TryFitting(j));
                var rt=row.transform;
                optionTick[i]=Box(rt,0,0,5,43,Amber);
                fittingSwatch[i]=Box(rt,16,12,19,19,Muted);
                fittingNames[i]=Label(rt,"",46,0,171,43,16,Paper,true);
                fittingStates[i]=Label(rt,"",213,0,86,43,14,Muted,false,TextAnchor.MiddleRight);
            }

            Box(tr,215,99,608,390,C(0x0c181b));
            tuningImage=Rect(tr,"Поворотный круг",217,101,604,386).gameObject.AddComponent<RawImage>();
            tuningImage.texture=room.Photo;
            tuningImage.raycastTarget=true;
            Key("TurnLeft","<",217,499,42,40,()=>TurnCar(45));
            spinText=Key("Spin","ВРАЩАТЬ",266,499,147,40,SpinCar,false,14).GetComponentInChildren<Text>();
            Key("TurnRight",">",420,499,42,40,()=>TurnCar(-45));
            Label(tr,"ЛКМ   Повернуть",469,498,185,41,15,Muted,false,TextAnchor.MiddleCenter);
            compareButton=Key("Compare","СРАВНИТЬ",664,499,157,40,CompareFitting,false,14);
            compareText=compareButton.GetComponentInChildren<Text>();

            Box(tr,34,553,1116,1,C(0x586464));
            Key("BackGarage","В ГАРАЖ",34,569,166,46,Garage,false,15);
            fitting=Label(tr,"",218,568,598,46,19,Sky,true);
            fitButton=Key("Fit","УСТАНОВИТЬ",838,569,312,46,PurchaseFitting,true,16);
            fitPrice=fitButton.GetComponentInChildren<Text>();
            tuningSlot=slot;
            fittingGroup=0;
            lockFitting=0;
            turnDrag=false;
            PickGroup(0);
            TuningTick(world);
        }

        CarStyle CurrentStyle()=>game.Play.World.Cars[tuningSlot-1].Style;
        void SwitchCar(int delta)
        {
            int total=game.Play.World.Cars.Count;
            tuningSlot=1+(tuningSlot-1+delta+total)%total;
            PickGroup(fittingGroup);
        }

        void PickGroup(int group)
        {
            fittingGroup=group;
            TryFitting(CurrentStyle().Current(group));
            // Point the booth at the relevant part, leaving further rotation to the player.
            switch(group)
            {
                case CarParts.Roof: room.View(121,26);break;
                case CarParts.Spoiler: room.View(37,14);break;
                case CarParts.Lights: room.View(162,10);break;
                case CarParts.Rims: room.View(106,8);break;
                case CarParts.Neon: room.View(137,13);break;
                case CarParts.Decal: room.View(110,20);break;
                default:room.View(132,16);break;
            }
        }

        void TryFitting(int choice)
        {
            fittingIndex=choice;
            comparing=false;
            previewDirty=true;
        }

        void SpinCar()
        {
            room.Turning=!room.Turning;
            previewDirty=true;
        }

        void TurnCar(float angle)
        {
            room.Drag(angle,0);
            previewDirty=true;
        }

        void CompareFitting()
        {
            comparing=!comparing;
            previewDirty=true;
        }

        void PurchaseFitting()
        {
            if(room==null||comparing||Time.unscaledTime<lockFitting)return;
            var cmd=CarParts.Command(tuningSlot,fittingGroup,fittingIndex);
            var play=game.Play;
            if(!Farm.Preview(play.World,play.LocalId,cmd))return;
            lockFitting=Time.unscaledTime+.19f;
            play.Do(cmd);
            previewDirty=true;
        }

        static void StyleButton(Button button,bool active)
        {
            var colors=button.colors;
            colors.normalColor=active?C(0x386165):C(0x203135);
            colors.highlightedColor=active?C(0x476e6e):C(0x3c5051);
            colors.selectedColor=colors.normalColor;
            button.colors=colors;
        }

        void RefreshFittings(WorldState w,CarStyle style)
        {
            seenStyle=style.Installed;
            seenCollection=style.Collection;
            seenCash=w.Money;
            seenCars=w.Cars.Count;
            styleCar.text="ЖИГУЛИ   № "+tuningSlot;
            styleCash.text="Касса бригады     "+seenCash+" руб.";
            previousCar.interactable=nextCar.interactable=seenCars>1;
            var options=CarParts.Menu[fittingGroup];
            int onCar=style.Current(fittingGroup);
            if(onCar==fittingIndex) comparing=false;
            for(int i=0;i<8;i++)
            {
                bool selected=i==fittingGroup;
                StyleButton(styleGroups[i],selected);
                groupTick[i].enabled=selected;
                var button=styleOptions[i];
                button.gameObject.SetActive(i<options.Length);
                if(i>=options.Length)continue;
                var row=options[i];
                bool current=i==onCar;
                bool owned=style.Owns(fittingGroup*8+i);
                StyleButton(button,i==fittingIndex);
                optionTick[i].enabled=i==fittingIndex;
                fittingNames[i].text=row.Name;
                fittingNames[i].color=current?Sky:Paper;
                fittingStates[i].text=current?"На авто":owned?"В запасе":row.Price+" руб.";
                fittingStates[i].color=current?Sky:owned?Muted:Amber;
                fittingSwatch[i].color=row.Color!=0?C(row.Color):current?Sky:owned?C(0x708c81):C(0x526264);
            }
            var option=options[fittingIndex];
            var command=CarParts.Command(tuningSlot,fittingGroup,fittingIndex);
            int price=style.Owns(command.Count)?0:option.Price;
            bool installed=fittingIndex==onCar;
            bool canFit=Farm.Preview(w,game.Play.LocalId,command);
            EnableRecipe(fitButton,!comparing&&canFit);
            EnableRecipe(compareButton,!installed);
            compareText.text=comparing?"К ПРИМЕРКЕ":"СРАВНИТЬ";
            spinText.text=room.Turning?"ОСТАНОВИТЬ":"ВРАЩАТЬ";
            fitting.text=comparing?"На машине     "+options[onCar].Name:
                (installed?"На машине     ":"Примерка     ")+option.Name;
            fitPrice.text=installed?"УСТАНОВЛЕНО":comparing?"ИДЁТ СРАВНЕНИЕ":
                !canFit?Farm.Hint(w,game.Play.LocalId,command):
                price>0?"КУПИТЬ И ПОСТАВИТЬ    "+price+" руб.":"УСТАНОВИТЬ";
            room.Fit(comparing?style.Installed:style.TryOn(command.Count));
            previewDirty=false;
        }

        public void TuningTick(WorldState w)
        {
            if(page!=Page.Tuning||room==null)return;
            if(w==null||tuningSlot<1||tuningSlot>w.Cars.Count){DisposeTuning();Back();return;}
            var mouse=Mouse.current;
            if(mouse!=null)
            {
                if(mouse.leftButton.wasPressedThisFrame)
                {
                    var surface=Canvas.GetComponent<Canvas>();
                    turnDrag=RectTransformUtility.RectangleContainsScreenPoint(tuningImage.rectTransform,
                        mouse.position.ReadValue(),surface.worldCamera);
                }
                if(!mouse.leftButton.isPressed) turnDrag=false;
                if(turnDrag)
                {
                    var delta=mouse.delta.ReadValue();
                    if(delta.sqrMagnitude>.01f)
                    {
                        if(room.Turning)previewDirty=true;
                        room.Drag(delta.x*.49f,delta.y*.18f);
                    }
                }
            }
            var style=w.Cars[tuningSlot-1].Style;
            if(previewDirty||seenStyle!=style.Installed||seenCollection!=style.Collection||seenCash!=w.Money||seenCars!=w.Cars.Count)
                RefreshFittings(w,style);
            room.Tick(Mathf.Min(.09f,Time.unscaledDeltaTime));
        }

        public void DisposeTuning()
        {
            if(tuningImage)tuningImage.texture=null;
            room?.Dispose();
            room=null;
            tuningImage=null;
        }
    }
}
