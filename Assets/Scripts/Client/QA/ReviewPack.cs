#if VYSOTA_QA
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator PackTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"open farm");
            var w=session.World;
            var bag=session.Me.Pack;
            session.Me.Pack.SetCrops(7,5,3);
            session.Me.Pack.SetStock(ItemId.Wood,10);session.Me.Pack.SetStock(ItemId.Iron,6);session.Me.Pack.Tier=1;w.Money=PackEconomy.SecondPackCost+28;
            session.Me.Pack.SetStock(ItemId.Spark,3);session.Me.Pack.SetStock(ItemId.Whale,2);session.Me.Pack.SetStock(ItemId.Fertilizer,4);
            int before=session.Me.Pack.Load;
            int from=bag.Find(ItemId.Rye),to=bag.Find(ItemId.Beet);
            ItemStack rye=bag[from],beet=bag[to];
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.32f);

            void Pointer(Vector2 pt,MouseButton? button=null)
            {
                var state=new MouseState{position=pt};
                if(button.HasValue)state=state.WithButton(button.Value);
                InputSystem.QueueStateEvent(reviewMouse,state);
            }
            IEnumerator Drag(int from,int to,MouseButton button,bool capture=false)
            {
                var a=ui.PackPoint(from);
                var b=ui.PackPoint(to);
                Pointer(a,button);
                yield return Until(()=>ui.DraggingStack,"lift item");
                for(int i=1;i<=15;i++)
                {
                    Pointer(Vector2.Lerp(a,b,i/15f),button);
                    yield return null;
                }
                if(capture)yield return Snap("75-drag",.14f);
                Pointer(b);
                yield return Until(()=>!ui.DraggingStack,"release item");
                yield return new WaitForSecondsRealtime(.3f);
            }
            Pointer(ui.PackPoint(from));
            yield return Snap("74-bag",.35f);
            yield return Drag(from,20,MouseButton.Right,true);
            yield return Until(()=>bag[from].Count==3&&bag[20].Count==4,"split");
            yield return Drag(20,from,MouseButton.Left);
            yield return Until(()=>bag[from]==rye&&bag[20].Empty,"merge");
            yield return Drag(from,to,MouseButton.Left);
            yield return Until(()=>bag[from]==beet&&bag[to]==rye,"swap");
            yield return Tap(Key.Tab);yield return Tap(Key.Tab);
            yield return Until(()=>session.Me.Pack.Load==before&&bag[from]==beet&&bag[to]==rye,"reopen");
            int sapling=bag.Find(ItemId.Sapling),axe=bag.Find(ItemId.Axe);
            yield return Drag(axe,21,MouseButton.Left);
            yield return Until(()=>bag[21].Id==ItemId.Axe,"axe move");
            yield return Drag(sapling,sapling,MouseButton.Left);
            yield return Until(()=>bag.Held.Id==ItemId.Sapling&&!ui.Blocked,"plant from inventory");
            yield return new WaitForSecondsRealtime(.32f);
            yield return Tap(Key.Digit1);
            yield return Until(()=>bag.Held.Id==ItemId.Sickle,"cancel planting");
            Pointer(Vector2.zero);
            if(bag[ItemId.Sapling]!=4||bag.Load!=before){Debug.LogError("QA cancelled item spent");Application.Quit(43);yield break;}
            Debug.Log("QA pack complete: split, merge, swap, reopen, axe, sapling and cancel. Weight="+before);
            End(false);
            Application.Quit();
        }
    }
}
#endif
