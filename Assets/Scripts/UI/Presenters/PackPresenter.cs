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

        const int CellSize=60;
        static readonly int[] PackIcons={0,0,1,2,9,10,11,12,7,17,18,19,21,22,23,24};
        static readonly string[] PackNames={"","Рожь","Свёкла","Лунник","Дерево","Железо",
            "Искра","Китолёт","Подкормка","Семена ржи","Семена свёклы","Семена лунника",
            "Доски","Рама","Пластины","Привод"};
        static readonly Color Rim=StationUI.C(0x4d5e56),Recess=StationUI.C(0x1d2b2d),Stock=StationUI.C(0x2c403f);
        sealed class Pocket
        {
            public Image Frame,Face,Item,Badge;
            public Text Count;
            public int Displayed=-1;
        }

        internal RectTransform packGrid,packGhost;
        Canvas packCanvas;
        internal Camera PackCamera=>packCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:packCanvas.worldCamera;
        CanvasGroup ghostAlpha;
        readonly Pocket[] pockets=new Pocket[PackInventory.PackSlots];
        Pocket lifted;
        Text packLine;
        internal int grabbed=-1,grabValue,landing,described;
        bool split;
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
            grabbed=-1;landingTime=feedbackEnd=0;
        }
        internal static Vector2 CellCenter(int i)=>new Vector2(i%PackInventory.PackColumns+.5f,-(i/PackInventory.PackColumns)-.5f)*CellSize;
        static int HitCell(Vector2 local)
        {
            int x=Mathf.FloorToInt(local.x/CellSize),y=Mathf.FloorToInt(-local.y/CellSize);
            if(x<0||x>=PackInventory.PackColumns||y<0||y>=PackInventory.PackSlots/PackInventory.PackColumns)return -1;
            return y*PackInventory.PackColumns+x;
        }
        void PaintStack(Pocket cell,int value)
        {
            if(value==cell.Displayed)return;
            cell.Displayed=value;
            HudPresenter.Active(cell.Item,value!=0);HudPresenter.Active(cell.Badge,value!=0);HudPresenter.Active(cell.Count,value!=0);
            if(value==0)return;
            cell.Item.sprite=owner.Stamp(PackIcons[PackInventory.StackKind(value)]);
            int n=PackInventory.StackCount(value);
            string text=n>=10000?n/1000+"к":n.ToString();
            cell.Count.text=text;
            cell.Count.fontSize=text.Length>=4?13:16;
            var badge=cell.Badge.rectTransform;
            float width=22+9*(text.Length-1);
            badge.anchoredPosition=new Vector2(54-width,-34);
            badge.sizeDelta=new Vector2(width,20);
        }
        int Carry=>split?(PackInventory.StackCount(grabValue)+1)/2:PackInventory.StackCount(grabValue);

        internal void DrawPack(WorldState w)
        {
            if(w.Slots?.Length!=pockets.Length)return;
            for(int i=0;i<pockets.Length;i++)
            {
                int content=w.Slots[i];
                if(i==grabbed&&content==grabValue)content=split?content-(Carry<<4):0;
                PaintStack(pockets[i],content);
            }
        }

        void Lift(WorldState w,int index,bool half)
        {
            grabValue=w.Slots[index];
            split=half&&PackInventory.StackCount(grabValue)>1;
            grabbed=index;
            feedbackEnd=landingTime=0;
            floating=CellCenter(index);drift=Vector2.zero;
            HudPresenter.Active(packGhost,true);
            ghostAlpha.alpha=1;
            PaintStack(lifted,(Carry<<4)|PackInventory.StackKind(grabValue));
            owner.game.Click();
        }
        void Drop(WorldState w,int target,bool valid,string message)
        {
            landing=valid?target:grabbed;
            landingTime=.24f;
            if(valid)
            {
                owner.game.Play.Do(PackInventory.StackMove(w,grabbed,target,split));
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

        public void PackTick()
        {
            if(owner.page!=StationUI.Page.Recipes||!packGrid||owner.game.Play?.Me==null)return;
            var w=owner.game.Play.World;
            if(w.Slots?.Length!=pockets.Length)return;
            var mouse=owner.game.Inputs;
            var pointer=new Vector2(-1,1);
            if(mouse!=null&&!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                packGrid,mouse.Vector(Control.Point),PackCamera,out pointer))pointer=new Vector2(-1,1);
            int hover=HitCell(pointer);
            if(grabbed<0&&hover>=0&&w.Slots[hover]!=0&&mouse!=null)
            {
                if(mouse.Pressed(Control.Primary))Lift(w,hover,false);
                else if(mouse.Pressed(Control.Secondary))Lift(w,hover,true);
            }
            bool valid=false;
            string label=null;
            if(grabbed>=0)
            {
                bool changed=grabValue!=w.Slots[grabbed];
                bool held=mouse!=null&&(mouse.Held(Control.Primary)||mouse.Held(Control.Secondary));
                // A short right-click splits into the first free cell. Dragging the
                // right button lets the player choose where to put the half.
                bool quickSplit=!held&&split&&hover==grabbed;
                if(quickSplit)hover=System.Array.IndexOf(w.Slots,0);
                int kind=PackInventory.StackKind(grabValue);
                if(changed)label="Ячейка изменилась. Выберите предмет заново";
                else if(quickSplit&&hover<0)label="Для разделения нужна свободная ячейка";
                else if(hover<0)label="Вне рюкзака  ·  отпустите для отмены";
                else if(hover==grabbed)label=PackNames[kind]+"  ·  перетащите в другую ячейку";
                else
                {
                    var cmd=PackInventory.StackMove(w,grabbed,hover,split);
                    valid=FarmCommands.Preview(w,owner.game.Play.Me.Id,cmd);
                    label=FarmCommands.Hint(w,owner.game.Play.Me.Id,cmd);
                    if(valid)
                    {
                        int n=PackInventory.StackKind(w.Slots[hover])==kind?
                            Mathf.Min(Carry,PackInventory.StackLimit(kind)-PackInventory.StackCount(w.Slots[hover])):Carry;
                        label=label+"  ·  "+PackNames[kind]+" ×"+n;
                    }
                }
                if(changed||!held)
                {
                    if(!changed&&!quickSplit&&(hover<0||hover==grabbed))label="Перенос отменён";
                    if(valid)label=(owner.game.Play.Host?"Готово  ·  ":"Перенос  ·  ")+PackNames[kind];
                    Drop(w,hover,valid,label);
                }
            }
            SwingStack(pointer);
            DrawPack(w);
            bool dragging=grabbed>=0;
            for(int i=0;i<pockets.Length;i++)
            {
                var cell=pockets[i];
                bool target=hover==i&&i!=grabbed;
                cell.Frame.color=i==grabbed?StationUI.Sky:target?(dragging&&!valid?StationUI.Rust:StationUI.Amber):Rim;
                cell.Face.color=target?(dragging&&!valid?StationUI.C(0x592f27):StationUI.C(0x485044)):
                    cell.Displayed==0?Recess:Stock;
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
            else if(hover>=0&&w.Slots[hover]!=0)
            {
                if(described!=w.Slots[hover])
                {
                    described=w.Slots[hover];
                    int kind=PackInventory.StackKind(described),amount=PackInventory.StackCount(described);
                    itemDescription=PackNames[kind]+"   ×"+amount+(kind>7?"  ·  не занимает места":
                        "  ·  в стопке до "+PackInventory.StackLimit(kind));
                }
                packLine.color=StationUI.Amber;
                packLine.text=itemDescription;
            }
            else
            {
                packLine.color=StationUI.Muted;
                packLine.text="Семена, подкормка и детали не занимают места";
            }
        }
    }
}
