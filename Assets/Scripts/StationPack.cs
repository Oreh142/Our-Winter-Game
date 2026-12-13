using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vysota
{
    public sealed partial class StationUI
    {
        const int CellSize=60;
        static readonly int[] PackIcons={0,0,1,2,9,10,11,12,7,17,18,19,21,22,23,24};
        static readonly string[] PackNames={"","Рожь","Свёкла","Лунник","Дерево","Железо",
            "Искра","Китолёт","Подкормка","Семена ржи","Семена свёклы","Семена лунника",
            "Доски","Рама","Пластины","Привод"};
        static readonly Color Rim=C(0x4d5e56),Recess=C(0x1d2b2d),Stock=C(0x2c403f);
        sealed class Pocket
        {
            public Image Frame,Face,Item,Badge;
            public Text Count;
            public int Displayed=-1;
        }

        RectTransform packGrid,packGhost;
        Canvas packCanvas;
        Camera PackCamera=>packCanvas.renderMode==RenderMode.ScreenSpaceOverlay?null:packCanvas.worldCamera;
        CanvasGroup ghostAlpha;
        readonly Pocket[] pockets=new Pocket[Farm.PackSlots];
        Pocket lifted;
        Text packLine;
        int grabbed=-1,grabValue,landing,described;
        bool split;
        float landingTime,feedbackEnd;
        Vector2 floating,drift;
        string feedback,itemDescription;
        bool badDrop;

        Pocket PocketAt(Transform parent,int x,int y,bool ghost)
        {
            var frame=Box(parent,x+2,y+2,56,56,ghost?Amber:Rim);
            var t=frame.rectTransform;
            var face=Box(t,2,2,52,52,Stock);
            Box(t,2,2,52,4,C(0x101f23,.48f));
            Box(t,2,6,3,48,C(0x121c20,.36f));
            Box(t,4,53,49,1,C(0xc3c196,.2f));
            Box(t,26,26,4,4,C(0x647976,.25f));
            var icon=Icon(t,0,3,1,48);
            var badge=Box(t,32,34,22,20,C(0x0a171c,.92f));
            var number=Label(t,"",3,33,47,21,16,Paper,true,TextAnchor.MiddleRight);
            return new Pocket{Frame=frame,Face=face,Item=icon,Badge=badge,Count=number};
        }
        void BuildPack(RectTransform tr)
        {
            packCanvas=Canvas.GetComponent<Canvas>();
            if(game.Play.Host)Farm.SyncPack(game.Play.World);
            Label(tr,"ОБЩИЙ ЗАПАС",34,94,170,26,16,Paper,true);
            Label(tr,"ЛКМ  перенос     ПКМ  половина",206,94,305,26,14,Sky,false,TextAnchor.MiddleRight);
            packGrid=Rect(tr,"Ячейки",34,126,Farm.PackColumns*CellSize,3*CellSize);
            for(int i=0;i<pockets.Length;i++)
                pockets[i]=PocketAt(packGrid,(i%Farm.PackColumns)*CellSize,(i/Farm.PackColumns)*CellSize,false);
            packLine=Label(tr,"",36,311,476,26,15,Muted);
            Box(tr,34,340,480,1,C(0x3a4947));

            packGhost=Rect(tr,"Перенос",0,0,60,60);
            packGhost.pivot=Mid;
            ghostAlpha=packGhost.gameObject.AddComponent<CanvasGroup>();
            ghostAlpha.blocksRaycasts=false;
            Box(packGhost,6,9,56,56,C(0x040908,.5f));
            lifted=PocketAt(packGhost,0,0,true);
            lifted.Face.color=C(0x445041);
            Active(packGhost,false);
            grabbed=-1;landingTime=feedbackEnd=0;
        }
        static Vector2 CellCenter(int i)=>new Vector2(i%Farm.PackColumns+.5f,-(i/Farm.PackColumns)-.5f)*CellSize;
        static int HitCell(Vector2 local)
        {
            int x=Mathf.FloorToInt(local.x/CellSize),y=Mathf.FloorToInt(-local.y/CellSize);
            if(x<0||x>=Farm.PackColumns||y<0||y>=Farm.PackSlots/Farm.PackColumns)return -1;
            return y*Farm.PackColumns+x;
        }
        void PaintStack(Pocket cell,int value)
        {
            if(value==cell.Displayed)return;
            cell.Displayed=value;
            Active(cell.Item,value!=0);Active(cell.Badge,value!=0);Active(cell.Count,value!=0);
            if(value==0)return;
            cell.Item.sprite=Stamp(PackIcons[Farm.StackKind(value)]);
            int n=Farm.StackCount(value);
            string text=n>=10000?n/1000+"к":n.ToString();
            cell.Count.text=text;
            cell.Count.fontSize=text.Length>=4?13:16;
            var badge=cell.Badge.rectTransform;
            float width=22+9*(text.Length-1);
            badge.anchoredPosition=new Vector2(54-width,-34);
            badge.sizeDelta=new Vector2(width,20);
        }
        int Carry=>split?(Farm.StackCount(grabValue)+1)/2:Farm.StackCount(grabValue);

        void DrawPack(WorldState w)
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
            split=half&&Farm.StackCount(grabValue)>1;
            grabbed=index;
            feedbackEnd=landingTime=0;
            floating=CellCenter(index);drift=Vector2.zero;
            Active(packGhost,true);
            ghostAlpha.alpha=1;
            PaintStack(lifted,(Carry<<4)|Farm.StackKind(grabValue));
            game.Click();
        }
        void Drop(WorldState w,int target,bool valid,string message)
        {
            landing=valid?target:grabbed;
            landingTime=.24f;
            if(valid)
            {
                game.Play.Do(Farm.StackMove(w,grabbed,target,split));
                game.Click();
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
                if(landingTime<=0)Active(tr,false);
            }
            tr.localScale=Vector3.one*(held?1.11f:1+.11f*Mathf.Cos((.24f-landingTime)*41)*ghostAlpha.alpha);
        }

        public void PackTick()
        {
            if(page!=Page.Recipes||!packGrid||game.Play?.Me==null)return;
            var w=game.Play.World;
            if(w.Slots?.Length!=pockets.Length)return;
            var mouse=Mouse.current;
            var pointer=new Vector2(-1,1);
            if(mouse!=null&&!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                packGrid,mouse.position.ReadValue(),PackCamera,out pointer))pointer=new Vector2(-1,1);
            int hover=HitCell(pointer);
            if(grabbed<0&&hover>=0&&w.Slots[hover]!=0&&mouse!=null)
            {
                if(mouse.leftButton.wasPressedThisFrame)Lift(w,hover,false);
                else if(mouse.rightButton.wasPressedThisFrame)Lift(w,hover,true);
            }
            bool valid=false;
            string label=null;
            if(grabbed>=0)
            {
                bool changed=grabValue!=w.Slots[grabbed];
                bool held=mouse!=null&&(mouse.leftButton.isPressed||mouse.rightButton.isPressed);
                // A short right-click splits into the first free cell. Dragging the
                // right button lets the player choose where to put the half.
                bool quickSplit=!held&&split&&hover==grabbed;
                if(quickSplit)hover=System.Array.IndexOf(w.Slots,0);
                int kind=Farm.StackKind(grabValue);
                if(changed)label="Ячейка изменилась. Выберите предмет заново";
                else if(quickSplit&&hover<0)label="Для разделения нужна свободная ячейка";
                else if(hover<0)label="Вне рюкзака  ·  отпустите для отмены";
                else if(hover==grabbed)label=PackNames[kind]+"  ·  перетащите в другую ячейку";
                else
                {
                    var cmd=Farm.StackMove(w,grabbed,hover,split);
                    valid=Farm.Preview(w,game.Play.Me.Id,cmd);
                    label=Farm.Hint(w,game.Play.Me.Id,cmd);
                    if(valid)
                    {
                        int n=Farm.StackKind(w.Slots[hover])==kind?
                            Mathf.Min(Carry,Farm.StackLimit(kind)-Farm.StackCount(w.Slots[hover])):Carry;
                        label=label+"  ·  "+PackNames[kind]+" ×"+n;
                    }
                }
                if(changed||!held)
                {
                    if(!changed&&!quickSplit&&(hover<0||hover==grabbed))label="Перенос отменён";
                    if(valid)label=(game.Play.Host?"Готово  ·  ":"Перенос  ·  ")+PackNames[kind];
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
                cell.Frame.color=i==grabbed?Sky:target?(dragging&&!valid?Rust:Amber):Rim;
                cell.Face.color=target?(dragging&&!valid?C(0x592f27):C(0x485044)):
                    cell.Displayed==0?Recess:Stock;
            }
            if(dragging)
            {
                packLine.color=hover>=0&&hover!=grabbed&&!valid?C(0xff9270):Amber;
                packLine.text=label;
            }
            else if(Time.unscaledTime<feedbackEnd)
            {
                packLine.color=badDrop?C(0xff9270):Sky;
                packLine.text=feedback;
            }
            else if(hover>=0&&w.Slots[hover]!=0)
            {
                if(described!=w.Slots[hover])
                {
                    described=w.Slots[hover];
                    int kind=Farm.StackKind(described),amount=Farm.StackCount(described);
                    itemDescription=PackNames[kind]+"   ×"+amount+(kind>7?"  ·  не занимает места":
                        "  ·  в стопке до "+Farm.StackLimit(kind));
                }
                packLine.color=Amber;
                packLine.text=itemDescription;
            }
            else
            {
                packLine.color=Muted;
                packLine.text="Семена, подкормка и детали не занимают места";
            }
        }
    }
}
