#if VYSOTA_QA
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal Vector2 PackPoint(int index)=>RectTransformUtility.WorldToScreenPoint(PackCamera,
            packGrid.TransformPoint(CellCenter(index)));
        internal bool DraggingStack=>grabbed>=0&&packGhost&&packGhost.gameObject.activeInHierarchy;
    }

    public sealed partial class FarmGame
    {
        IEnumerator PackTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"open farm");
            var w=session.World;
            w.Slots=Array.Empty<int>();w.Harvest=new[]{7,5,3};
            w.Wood=10;w.Iron=6;w.PackLevel=1;w.Money=Farm.SecondPackCost+28;
            w.SmallFish=3;w.BigFish=2;w.Fertilizer=4;
            Farm.SyncPack(w);
            int before=Farm.PackUsed(w);
            int rye=w.Slots[0],beet=w.Slots[1];
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.32f);

            void Pointer(Vector2 pt,MouseButton? button=null)
            {
                var state=new MouseState{position=pt};
                if(button.HasValue)state=state.WithButton(button.Value);
                InputSystem.QueueStateEvent(Mouse.current,state);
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
            Pointer(ui.PackPoint(0));
            yield return Snap("74-bag",.35f);
            yield return Drag(0,20,MouseButton.Right,true);
            yield return Until(()=>Farm.StackCount(w.Slots[0])==3&&Farm.StackCount(w.Slots[20])==4,"split");
            yield return Drag(20,0,MouseButton.Left);
            yield return Until(()=>w.Slots[0]==rye&&w.Slots[20]==0,"merge");
            yield return Drag(0,1,MouseButton.Left);
            yield return Until(()=>w.Slots[0]==beet&&w.Slots[1]==rye,"swap");
            yield return Tap(Key.Tab);yield return Tap(Key.Tab);
            yield return Until(()=>Farm.PackUsed(w)==before&&w.Slots[0]==beet&&w.Slots[1]==rye,"reopen");
            Debug.Log("QA pack complete: mouse split, merge, swap, reopen. Weight="+before);
            End(false);
            Application.Quit();
        }
    }
}
#endif
