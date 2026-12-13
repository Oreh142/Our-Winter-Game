#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class StationUI
    {
        internal Button PenControl(Verb action,int index)
        {
            if(page!=Page.Hatchery)return null;
            return action switch
            {
                Verb.BuildPen=>fishCards[index].Build,
                Verb.Stock=>fishCards[index].Tame,
                Verb.FeedRoe=>roeFeed,
                Verb.SellRoe=>roeSale,
                _=>yardRemove
            };
        }
    }

    public sealed partial class FarmGame
    {
        IEnumerator HatcheryTest()
        {
            yield return new WaitForSecondsRealtime(.55f);
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"spawn");
            var w=session.World;
            var p=session.Me;
            w.Time=71;w.Money=240;w.Wood=12;w.Iron=6;w.SmallFish=3;w.BigFish=2;
            Farm.SyncPack(w);
            StandAt(new Vector3(0,0,3),0,15.3f);
            yield return new WaitForSecondsRealtime(.33f);
            IEnumerator PressYard(Verb action,int card=0)
            {
                yield return Until(()=>ui.PenControl(action,card)&&ui.PenControl(action,card).interactable,
                    "button "+action+" "+card);
                ui.PenControl(action,card).onClick.Invoke();
                yield return new WaitForSecondsRealtime(.23f);
            }
            IEnumerator Place(MouseButton which)
            {
                InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(which));
                yield return null;yield return null;
                InputSystem.QueueStateEvent(Mouse.current,new MouseState());
                yield return new WaitForSecondsRealtime(.24f);
            }

            yield return Tap(Key.B);
            yield return PressYard(Verb.Stock);
            yield return PressYard(Verb.Stock,1);
            yield return Until(()=>w.Tamed==3&&w.SmallFish==2&&w.BigFish==1,"first fish in both homes");
            yield return Snap("105-nursery",.34f);
            yield return PressYard(Verb.BuildPen);
            yield return Until(()=>plannedPen==MountKind.Spark,"select species");
            yield return Snap("106-preview",.41f);
            yield return Place(MouseButton.Right);
            yield return Until(()=>plannedPen==MountKind.Car&&w.Money==240&&w.Nursery.Pens.Count==0,"cancel preview");
            yield return Tap(Key.B);
            yield return PressYard(Verb.BuildPen);
            yield return Place(MouseButton.Left);
            yield return Until(()=>w.Nursery.Pens.Count==1&&w.Money==140&&w.Wood==6&&w.Iron==3,"build");
            var center=w.Nursery.Pens[0].Pos;
            yield return Until(()=>Farm.PenBlocked(w,center)&&!Farm.CanPlace(w,center),"plot exclusion");
            yield return Tap(Key.B);
            yield return PressYard(Verb.Stock);
            yield return PressYard(Verb.Stock);
            yield return Until(()=>w.SmallFish==0&&Farm.AtHome(w,MountKind.Spark)==3&&
                !ui.PenControl(Verb.Stock,0).interactable&&!ui.PenControl(Verb.DismantlePen,0).interactable,"full pen");
            yield return Tap(Key.B);
            StandAt(center+new Vector3(3.9f,0,-6.4f),-31,2);
            art.HideHands=true;
            yield return Snap("107-school",.6f);
            art.HideHands=false;
            StandAt(center+Vector3.back*5.2f,0,5);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.E);
            yield return Until(()=>p.Flying&&p.Ride==MountKind.Spark&&Farm.AtHome(w,p.Ride)==2,"board through gate");
            yield return new WaitForSecondsRealtime(.56f);
            yield return Tap(Key.G);
            yield return Until(()=>!p.Flying&&Farm.AtHome(w,MountKind.Spark)==3,"return");
            yield return new WaitForSecondsRealtime(.45f);
            yield return Tap(Key.G);
            yield return Until(()=>p.Flying,"mount shortcut");
            Hold(Key.Space);
            yield return Until(()=>p.Pos.y>=4,"lift");
            Hold();
            yield return Snap("108-flight",.5f);
            Hold(Key.LeftCtrl);
            yield return Until(()=>Farm.Grounded(p),"landing");
            Hold();
            yield return Tap(Key.G);
            yield return Until(()=>!p.Flying,"dismount");
            Farm.HatcheryTick(w,Farm.DayLength*1.67f);
            yield return Tap(Key.B);
            yield return Until(()=>w.Nursery.Roe>=8,"incubation");
            int count=w.Nursery.Roe;
            yield return PressYard(Verb.FeedRoe);
            yield return Until(()=>w.Nursery.Rank==1&&w.Nursery.Roe==count-4,"feed");
            yield return Snap("109-roe",.41f);
            yield return PressYard(Verb.SellRoe);
            yield return Until(()=>w.Nursery.Roe==0&&w.Money==140+(count-4)*Farm.RoePrice,"roe sale");
            Debug.Log("QA hatchery complete: placement, cancel, multiple pets, E / G, incubation, rank and sale");
            End(false);Application.Quit();
        }
    }
}
#endif
