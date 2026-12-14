using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Button=UnityEngine.UI.Button;
using Image=UnityEngine.UI.Image;
using RawImage=UnityEngine.UI.RawImage;

namespace Vysota
{
    public sealed class TuningPresenter
    {
        readonly StationUI owner;
        internal TuningPresenter(StationUI owner) => this.owner = owner;

        TuningRoom room;
        RawImage tuningImage;
        internal Button fitButton, compareButton, previousCar, nextCar;
        Text styleCash, styleCar, fitting, fitPrice, compareText, spinText;
        internal readonly Button[] styleGroups=new Button[8],styleOptions=new Button[8];
        readonly Text[] fittingNames=new Text[8],fittingStates=new Text[8];
        readonly Image[] fittingSwatch=new Image[8],groupTick=new Image[8],optionTick=new Image[8];
        int tuningSlot,fittingGroup,fittingIndex,seenCash,seenCars;
        uint seenStyle;
        ulong seenCollection;
        bool comparing,turnDrag,previewDirty;
        float lockFitting;

        public void OpenTuning(int slot)
        {
            var world=owner.game.Play?.World;
            if(world==null||slot<1||slot>world.Cars.Count)return;
            owner.Sheet(StationUI.Page.Tuning,Loc.Get("Garage.Tune"));
            room=new TuningRoom();
            Button Key(int control, string caption, System.Action click)
            {
                var key=owner.BindButton(((TuningView)owner.view).Actions[control],caption,click);
                return key;
            }
            previousCar=Key(0,"<",()=>SwitchCar(-1));
            styleCar=((TuningView)owner.view).StyleCar;
            nextCar=Key(1,">",()=>SwitchCar(1));
            styleCash=((TuningView)owner.view).StyleCash;
            for(int i=0;i<8;i++)
            {
                int j=i;

                styleGroups[i]=Key(2+i*2,CarParts.TypeName(i),()=>PickGroup(j));
                groupTick[i]=((TuningView)owner.view).GroupTick[i];
                styleOptions[i]=Key(3+i*2,"",()=>TryFitting(j));

                optionTick[i]=((TuningView)owner.view).OptionTick[i];
                fittingSwatch[i]=((TuningView)owner.view).FittingSwatch[i];
                fittingNames[i]=((TuningView)owner.view).FittingNames[i];
                fittingStates[i]=((TuningView)owner.view).FittingStates[i];
            }

            tuningImage=((TuningView)owner.view).TuningImage.GetComponent<RawImage>();
            tuningImage.texture=room.Photo;
            tuningImage.raycastTarget=true;
            Key(18,"<",()=>TurnCar(45));
            spinText=Key(19,Loc.Get("Tuning.Rotate"),SpinCar).GetComponentInChildren<Text>();
            Key(20,">",()=>TurnCar(-45));

            compareButton=Key(21,Loc.Get("Tuning.Compare"),CompareFitting);
            compareText=compareButton.GetComponentInChildren<Text>();

            Key(22,Loc.Get("Tuning.ToGarage"),owner.GarageScreen.Garage);
            fitting=((TuningView)owner.view).Fitting;
            fitButton=Key(23,Loc.Get("Tuning.Install"),PurchaseFitting);
            fitPrice=fitButton.GetComponentInChildren<Text>();
            tuningSlot=slot;
            fittingGroup=0;
            lockFitting=0;
            turnDrag=false;
            PickGroup(0);
            TuningTick(world);
        }

        CarStyle CurrentStyle()=>owner.game.Play.World.Cars[tuningSlot-1].Style;
        void SwitchCar(int delta)
        {
            int total=owner.game.Play.World.Cars.Count;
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
            var play=owner.game.Play;
            if(!FarmCommands.Preview(play.World,play.LocalId,cmd))return;
            lockFitting=Time.unscaledTime+.19f;
            play.Do(cmd);
            previewDirty=true;
        }

        static void StyleButton(Button button,bool active)
        {
            var colors=button.colors;
            colors.normalColor=active?StationUI.C(0x386165):StationUI.C(0x203135);
            colors.highlightedColor=active?StationUI.C(0x476e6e):StationUI.C(0x3c5051);
            colors.selectedColor=colors.normalColor;
            button.colors=colors;
        }

        void RefreshFittings(WorldState w,CarStyle style)
        {
            seenStyle=style.Installed;
            seenCollection=style.Collection;
            seenCash=w.Money;
            seenCars=w.Cars.Count;
            styleCar.text=Loc.Get("Tuning.Car")+tuningSlot;
            styleCash.text=Loc.Get("Tuning.Money")+seenCash+Loc.Get("Units.Rubles");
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
                button.gameObject.SetActive(i<options.Count);
                if(i>=options.Count)continue;
                var row=options[i];
                bool current=i==onCar;
                bool owned=style.Owns(fittingGroup*8+i);
                StyleButton(button,i==fittingIndex);
                optionTick[i].enabled=i==fittingIndex;
                fittingNames[i].text=row.Name;
                fittingNames[i].color=current?StationUI.Sky:StationUI.Paper;
                fittingStates[i].text=current?Loc.Get("Tuning.OnCar"):owned?Loc.Get("Tuning.Stored"):row.Price+Loc.Get("Units.Rubles");
                fittingStates[i].color=current?StationUI.Sky:owned?StationUI.Muted:StationUI.Amber;
                fittingSwatch[i].color=row.Color!=0?StationUI.C(row.Color):current?StationUI.Sky:owned?StationUI.C(0x708c81):StationUI.C(0x526264);
            }
            var option=options[fittingIndex];
            var command=CarParts.Command(tuningSlot,fittingGroup,fittingIndex);
            int price=style.Owns(command.group*8+command.choice)?0:option.Price;
            bool installed=fittingIndex==onCar;
            var decision=FarmCommands.Evaluate(w,owner.game.Play.LocalId,command);
            bool canFit=decision.Allowed;
            HudPresenter.EnableRecipe(fitButton,!comparing&&canFit);
            HudPresenter.EnableRecipe(compareButton,!installed);
            compareText.text=comparing?Loc.Get("Tuning.Try"):Loc.Get("Tuning.Compare");
            spinText.text=room.Turning?Loc.Get("Tuning.Stop"):Loc.Get("Tuning.Rotate");
            fitting.text=comparing?Loc.Get("Tuning.Equipped")+options[onCar].Name:
                (installed?Loc.Get("Tuning.Equipped"):Loc.Get("Tuning.Preview"))+option.Name;
            fitPrice.text=installed?Loc.Get("Tuning.Installed"):comparing?Loc.Get("Tuning.Comparing"):
                !canFit?decision.Hint:
                price>0?Loc.Get("Tuning.BuyAndInstall")+price+Loc.Get("Units.Rubles"):Loc.Get("Tuning.Install");
            room.Fit(comparing?style.Installed:style.TryOn(command.group*8+command.choice));
            previewDirty=false;
        }

        public void TuningTick(WorldState w)
        {
            if(owner.page!=StationUI.Page.Tuning||room==null)return;
            if(w==null||tuningSlot<1||tuningSlot>w.Cars.Count){DisposeTuning();owner.Back();return;}
            var mouse=owner.game.Inputs;
            if(mouse!=null)
            {
                if(mouse.Pressed(Control.Primary))
                {
                    var surface=owner.Canvas.GetComponent<Canvas>();
                    turnDrag=RectTransformUtility.RectangleContainsScreenPoint(tuningImage.rectTransform,
                        mouse.PointerPosition,surface.worldCamera);
                }
                if(!mouse.Held(Control.Primary)) turnDrag=false;
                if(turnDrag)
                {
                    var delta=mouse.Vector(Control.Look);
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
