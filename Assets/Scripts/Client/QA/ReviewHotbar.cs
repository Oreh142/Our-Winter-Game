#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator HotbarTest()
        {
            yield return new WaitForSecondsRealtime(.65f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            var p=session.Me;
            var bag=p.Pack;
            var w=session.World;
            w.Time=73;
            StandAt(Vector3.back*3.9f,0,34);
            var tools=GameObject.Find("Hands(Clone)").transform.Find("HandRig/Root/Sleeve/Wrist/Palm/ToolSocket/Tools");
            bool Showing(string prop)=>tools.Find(prop).gameObject.activeInHierarchy;
            void MouseInput(MouseState state)=>InputSystem.QueueStateEvent(reviewMouse,state);
            yield return Until(()=>Showing("Sickle")&&bag.ActiveSlot==0,"start with sickle");
            yield return Snap("141-belt",.62f);
            yield return Tap(Key.Digit2);
            yield return Until(()=>bag.Held.Id==ItemId.Axe&&Showing("Forester")&&!Showing("Sickle"),"axe");
            yield return Snap("142-axe",.42f);
            MouseInput(new MouseState{scroll=new Vector2(0,120)});
            yield return null;yield return null;MouseInput(new MouseState());
            yield return Until(()=>bag.ActiveSlot==0,"scroll back");
            MouseInput(new MouseState{scroll=new Vector2(0,120)});
            yield return null;yield return null;MouseInput(new MouseState());
            yield return Until(()=>bag.ActiveSlot==8,"scroll wrap");
            yield return Tap(Key.Digit3);
            yield return Until(()=>Showing("Can"),"watering can");
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.32f);
            MouseInput(new MouseState{position=ui.PackPoint(35)});
            yield return null;yield return null;
            yield return Tap(Key.Digit3);
            yield return Until(()=>bag[35].Id==ItemId.WateringCan&&bag.Held.Empty,"exchange with empty storage");
            yield return Snap("143-storage",.45f);
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.44f);
            yield return Until(()=>!Showing("Sickle")&&!Showing("Can")&&!Showing("Forester"),"unequip");
            yield return Snap("144-empty",.22f);
            yield return Tap(Key.Digit4);
            yield return Until(()=>Showing("Rye"),"seed in hand");
            int rye=bag.Held.Count;
            MouseInput(new MouseState().WithButton(MouseButton.Right));
            yield return null;yield return null;MouseInput(new MouseState());
            yield return Until(()=>bag.Held.Count==rye-1,"right click sow");
            var plot=w.Sites.Find(x=>x.Kind==SiteKind.Plot&&x.Pos==Vector3.back*1.5f);
            yield return Tap(Key.Digit3);
            yield return Tap(Key.E);
            bool ok=plot!=null&&!plot.Watered;
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.3f);
            MouseInput(new MouseState{position=ui.PackPoint(35)});
            yield return null;yield return null;
            yield return Tap(Key.Digit9);
            yield return Until(()=>bag.ActiveSlot==8&&bag.Held.Id==ItemId.WateringCan,"shortcut nine");
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.35f);
            yield return Tap(Key.E);
            yield return Until(()=>plot.Watered,"water from ninth slot");
            yield return Snap("145-can",.28f);
            plot.Growth=1;
            yield return Tap(Key.Digit1);
            yield return new WaitForSecondsRealtime(.34f);
            MouseInput(new MouseState().WithButton(MouseButton.Left));
            yield return null;yield return null;MouseInput(new MouseState());
            yield return Until(()=>!w.Sites.Contains(plot)&&bag[ItemId.Rye]>0,"left click harvest");
            Debug.Log("QA hotbar selection, wheel, exchange, empty, sow, water and reap = "+ok);
            End(false);Application.Quit(ok?0:85);
        }
    }
}
#endif
