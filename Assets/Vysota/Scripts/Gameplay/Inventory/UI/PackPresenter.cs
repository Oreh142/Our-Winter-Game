using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class PackPresenter
    {
        readonly StationUI owner;
        internal PackPresenter(StationUI owner) => this.owner = owner;

        const int CellSize=49, BeltGap=8;
        static readonly Color Rim=StationUI.C(0x4d5e56),Recess=StationUI.C(0x1d2b2d),Stock=StationUI.C(0x2c403f);
        sealed class Pocket
        {
            public Image Frame,Face,Item,Badge;
            public Text Count;
            public ItemStack Displayed=new(ItemId.None,-1);
        }

        internal RectTransform packGrid,packGhost;
        Canvas packCanvas;
        internal Camera PackCamera=>packCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:packCanvas.worldCamera;
        CanvasGroup ghostAlpha;
        readonly Pocket[] pockets=new Pocket[Inventory.Size];
        Pocket lifted;
        Text packLine;
        internal int grabbed=-1,landing;
        ItemStack grabValue,described;
        bool split,click;
        float landingTime,feedbackEnd;
        Vector2 floating,drift;
        string feedback,itemDescription;
        bool badDrop;

        Pocket PocketAt(int cell)
        {
            var slot = ((RecipesView)owner.view).Cells[cell];
            return new Pocket { Frame=slot.Frame, Face=slot.Face, Item=slot.Icon, Badge=slot.Badge, Count=slot.Count };
        }
        internal void BuildPack()
        {
            packCanvas=owner.Canvas.GetComponent<Canvas>();

            var numbers=((RecipesView)owner.view).Shortcuts;
            for(int i=0;i<numbers.Length;i++)numbers[i].text=(i+1).ToString();
            packGrid=((RecipesView)owner.view).PackGrid;
            for(int i=0;i<pockets.Length;i++)
                pockets[i]=PocketAt(i);
            packLine=((RecipesView)owner.view).PackLine;

            packGhost=((RecipesView)owner.view).PackGhost;
            packGhost.pivot=StationUI.Mid;
            ghostAlpha=packGhost.GetComponent<CanvasGroup>();
            ghostAlpha.blocksRaycasts=false;

            lifted=PocketAt(pockets.Length);
            lifted.Face.color=StationUI.C(0x445041);
            HudPresenter.Active(packGhost,false);
            grabbed=-1;described=default;landingTime=feedbackEnd=0;
        }
        // The nine shortcuts share their indices with the HUD, below the storage rows.
        internal static Vector2 CellCenter(int i)
        {
            int row=i<Inventory.Hotbar?Inventory.Size/Inventory.Columns-1:i/Inventory.Columns-1;
            return new Vector2((i%Inventory.Columns+.5f)*CellSize,-(row+.5f)*CellSize-(i<Inventory.Hotbar?BeltGap:0));
        }

        static int HitCell(Vector2 local)
        {
            int x=Mathf.FloorToInt(local.x/CellSize);
            float down=-local.y;
            if(x<0||x>=Inventory.Columns||down<0)return -1;
            int edge=(Inventory.Size/Inventory.Columns-1)*CellSize;
            if(down<edge)return Inventory.Hotbar+Mathf.FloorToInt(down/CellSize)*Inventory.Columns+x;
            return down>=edge+BeltGap&&down<edge+BeltGap+CellSize?x:-1;
        }

        internal static string CountLabel(ItemStack stack) => stack.Count<=1 ? "" :
            stack.Count>=10000 ? stack.Count/1000+Loc.Get("Pack.Thousands") : stack.Count.ToString();

        void PaintStack(Pocket cell,ItemStack value)
        {
            if(value==cell.Displayed)return;
            cell.Displayed=value;
            HudPresenter.Active(cell.Item,!value.Empty);
            HudPresenter.Active(cell.Badge,value.Count>1);HudPresenter.Active(cell.Count,value.Count>1);
            if(value.Empty)return;
            cell.Item.sprite=owner.Stamp(Items.Get(value.Id).Icon);
            string text=CountLabel(value);
            cell.Count.text=text;
            cell.Count.fontSize=text.Length>=4?13:16;
            var badge=cell.Badge.rectTransform;
            float width=22+9*(text.Length-1);
            badge.anchoredPosition=new Vector2(54-width,-34);
            badge.sizeDelta=new Vector2(width,20);
        }
        int Carry=>split?(grabValue.Count+1)/2:grabValue.Count;

        internal void DrawPack(IInventoryView bag)
        {
            for(int i=0;i<pockets.Length;i++)
            {
                var content=bag[i];
                if(i==grabbed&&content==grabValue)content=split?content.WithCount(content.Count-Carry):default;
                PaintStack(pockets[i],content);
            }
        }

        void Lift(IInventoryView bag,int index,bool half)
        {
            grabValue=bag[index];
            split=half&&grabValue.Count>1;
            click=!half;
            grabbed=index;
            feedbackEnd=landingTime=0;
            floating=CellCenter(index);drift=Vector2.zero;
            HudPresenter.Active(packGhost,true);
            ghostAlpha.alpha=1;
            PaintStack(lifted,grabValue.WithCount(Carry));
            owner.game.Click();
        }
        void Drop(IInventoryView bag,int target,bool valid,string message)
        {
            landing=valid?target:grabbed;
            landingTime=.24f;
            if(valid)
            {
                owner.game.Play.Do(PackInventory.StackMove(bag,grabbed,target,split));
                owner.game.Click();
            }
            feedback=message;
            badDrop=!valid;
            feedbackEnd=Time.unscaledTime+(valid?.8f:1.5f);
            grabbed=-1;
        }

        // Follow a moving handle with an underdamped spring. A shorter, stiffer
        // spring catches the stack at release. Substeps keep both stable at low FPS.
        void SwingStack(Vector2 pointer)
        {
            if(grabbed<0&&landingTime<=0)return;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.08f);
            bool held=grabbed>=0;
            var goal=held?pointer+new Vector2(12,17):CellCenter(landing);
            float frequency=held?36:43;
            for(float time=dt;time>0;time-=1f/180)
            {
                float step=Mathf.Min(time,1f/180);
                drift+=((goal-floating)*(frequency*frequency)-drift*(frequency*1.34f))*step;
                floating+=drift*step;
            }
            var tr=packGhost;
            tr.anchoredPosition=packGrid.anchoredPosition+floating;
            tr.localRotation=Quaternion.Euler(0,0,Mathf.Clamp(-drift.x*.009f,-15,15)+(held?-4:0));
            if(!held)
            {
                landingTime-=dt;
                ghostAlpha.alpha=Mathf.Clamp01((landingTime-.025f)*9);
                if(landingTime<=0)HudPresenter.Active(tr,false);
            }
            tr.localScale=Vector3.one*(held?1.11f:1+.11f*Mathf.Cos((.24f-landingTime)*41)*ghostAlpha.alpha);
        }

        bool SelectItem(Worker player,int index)
        {
            if(player.Flying||player.Tractor||player.Seat!=0||player.RailSeat!=0||player.WellId!=0||
                RescueLines.Guided(player)||player.Hp<=0)return false;
            owner.game.SelectCell(index);
            owner.game.Resume();
            grabbed=-1;
            return true;
        }

        public void PackTick()
        {
            if(owner.page!=StationUI.Page.Recipes||!packGrid||owner.game.Play?.Me==null)return;
            var w=owner.game.Play.World;
            IInventoryView bag=owner.game.Play.Me.Pack;
            var mouse=owner.game.Inputs;
            var pointer=new Vector2(-1,1);
            if(mouse!=null&&!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                packGrid,mouse.PointerPosition,PackCamera,out pointer))pointer=new Vector2(-1,1);
            var numbers=((RecipesView)owner.view).Shortcuts;
            foreach(var key in numbers)HudPresenter.Active(key.transform.parent,mouse!=null&&!mouse.UsingGamepad);
            int hover=HitCell(pointer);
            int shortcut=mouse?.BeltKey()??-1;
            if(grabbed<0&&shortcut>=0&&shortcut<Inventory.Hotbar)
            {
                owner.game.SelectCell(hover>=0&&!bag[hover].Empty?hover:shortcut,shortcut);
                return;
            }
            if(grabbed<0&&hover>=0&&(!bag[hover].Empty||hover<Inventory.Hotbar)&&mouse!=null)
            {
                if(bag[hover].Empty)
                {
                    if(mouse.Pressed(Control.Primary)&&SelectItem(owner.game.Play.Me,hover))return;
                }
                else if(mouse.Pressed(Control.Primary))Lift(bag,hover,false);
                else if(mouse.Pressed(Control.Secondary))Lift(bag,hover,true);
            }
            bool valid=false;
            string label=null;
            if(grabbed>=0)
            {
                bool changed=grabValue!=bag[grabbed];
                bool held=mouse!=null&&(mouse.Held(Control.Primary)||mouse.Held(Control.Secondary));
                if(hover!=grabbed)click=false;
                if(click&&!changed&&!held&&SelectItem(owner.game.Play.Me,grabbed))return;
                // A short right-click splits into the first free cell. Dragging the
                // right button lets the player choose where to put the half.
                bool quickSplit=!held&&split&&hover==grabbed;
                if(quickSplit)hover=bag.Find(ItemId.None);
                var kind=grabValue.Id;
                if(changed)label=Loc.Get("Pack.Reselect");
                else if(quickSplit&&hover<0)label=Loc.Get("Pack.SplitSlot");
                else if(hover<0)label=Loc.Get("Pack.Outside");
                else if(hover==grabbed)label=Loc.Item(kind)+Loc.Get("Pack.DragAnother");
                else
                {
                    var cmd=PackInventory.StackMove(bag,grabbed,hover,split);
                    var decision=FarmCommands.Evaluate(w,owner.game.Play.Me.Id,cmd);
                    valid=decision.Allowed;
                    label=decision.Hint;
                    if(valid)
                    {
                        int n=bag[hover].Id==kind?
                            Mathf.Min(Carry,Items.Get(kind).StackLimit-bag[hover].Count):Carry;
                        label=label+"    "+Loc.Item(kind)+" ×"+n;
                    }
                }
                if(changed||!held)
                {
                    if(!changed&&!quickSplit&&(hover<0||hover==grabbed))label=Loc.Get("Pack.Cancelled");
                    if(valid)label=(owner.game.Play.Host?Loc.Get("Pack.Done"):Loc.Get("Pack.Drag"))+Loc.Item(kind);
                    Drop(bag,hover,valid,label);
                }
            }
            SwingStack(pointer);
            DrawPack(bag);
            bool dragging=grabbed>=0;
            for(int i=0;i<pockets.Length;i++)
            {
                var cell=pockets[i];
                bool target=hover==i&&i!=grabbed;
                cell.Frame.color=i==grabbed?StationUI.Sky:target?(dragging&&!valid?StationUI.Rust:StationUI.Amber):i==bag.ActiveSlot?StationUI.Amber:i<Inventory.Hotbar?StationUI.Sky:Rim;
                cell.Face.color=target?(dragging&&!valid?StationUI.C(0x592f27):StationUI.C(0x485044)):
                    cell.Displayed.Empty?Recess:Stock;
            }
            if(dragging)
            {
                packLine.color=hover>=0&&hover!=grabbed&&!valid?StationUI.C(0xff9270):StationUI.Amber;
                packLine.text=label;
            }
            else if(Time.unscaledTime<feedbackEnd)
            {
                packLine.color=badDrop?StationUI.C(0xff9270):StationUI.Sky;
                packLine.text=feedback;
            }
            else if(hover>=0&&!bag[hover].Empty)
            {
                if(described!=bag[hover])
                {
                    described=bag[hover];
                    var item=Items.Get(described.Id);
                    string action=described.Id switch {
                        ItemId.Axe=>Loc.Get("Pack.Chop"), ItemId.Sickle=>Loc.Get("Pack.Level")+described.Level+Loc.Get("Pack.Cut"),
                        ItemId.WateringCan=>Loc.Get("Pack.Water"), ItemId.Fertilizer=>Loc.Get("Pack.Feed"),
                        ItemId.Sapling or ItemId.RyeSeed or ItemId.BeetSeed or ItemId.MoonSeed=>Loc.Get("Pack.Plant"),
                        ItemId.Hoe=>Loc.Get("Simple.Tool"),
                        ItemId.Sprinkler or ItemId.Beacon or >=ItemId.MillKit and <=ItemId.WhalePen=>Loc.Get("Simple.Kit"),
                        _=>item.Weight==0?Loc.Get("Pack.Weightless"):Loc.Get("Pack.UpTo")+item.StackLimit+Loc.Get("Pack.PerStack")
                    };
                    itemDescription=Loc.Item(item.Id)+(item.IsTool?"":"   ×"+described.Count)+"    "+action;
                }
                packLine.color=StationUI.Amber;
                packLine.text=itemDescription;
            }
            else
            {
                packLine.color=StationUI.Muted;
                packLine.text=Loc.Format("Pack.Controls", owner.Key(Control.Primary), owner.Key(Control.Secondary));
            }
        }
    }
}
