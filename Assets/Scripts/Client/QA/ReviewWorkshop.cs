#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator WorkshopTest()
        {
            yield return new WaitForSecondsRealtime(.6f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"spawn");
            var w=session.World;
            var a=w.Workshop;
            w.Time=84;
            IEnumerator Open(int index)
            {
                if(ui.Blocked)yield return Tap(Key.Tab);
                var table=WorldQuery.FindSite(w,a.Home[index-1]);
                StandAt(table.Pos+Vector3.back*1.94f,0,16);
                yield return new WaitForSecondsRealtime(.35f);
                yield return Tap(Key.E);
                yield return Until(()=>ui.AtTable(table.Id),"open table "+index);
                yield return new WaitForSecondsRealtime(.27f);
            }
            IEnumerator PressJob(int id)
            {
                yield return Until(()=>ui.JobButton(id)&&ui.JobButton(id).interactable,"job "+id);
                ui.JobButton(id).onClick.Invoke();
                yield return new WaitForSecondsRealtime(.24f);
            }
            StandAt(new Vector3(-8.95f,0,-4.3f),0,7);
            art.HideHands=true;
            yield return Snap("125-workshop",.55f);
            art.HideHands=false;
            yield return Open(1);
            for(int j=0;j<3;j++)yield return PressJob(1);
            yield return Until(()=>session.Me.Pack[ItemId.Wood]==0&&session.Me.Pack[ItemId.Boards]==6,"boards");
            yield return Snap("126-joiner");
            yield return PressJob(2);
            yield return Open(2);
            yield return PressJob(3);
            yield return Until(()=>session.Me.Pack[ItemId.Frame]==1&&session.Me.Pack[ItemId.Plate]==2&&session.Me.Pack[ItemId.Boards]==2,"plate stock");
            yield return Snap("127-press");
            yield return PressJob(4);
            yield return Open(3);
            yield return PressJob(5);
            yield return Until(()=>session.Me.Pack[ItemId.Sprinkler]==1&&session.Me.Pack[ItemId.Wood]==0&&session.Me.Pack[ItemId.Iron]==0&&session.Me.Pack[ItemId.Drive]==0&&session.Me.Pack[ItemId.Frame]==0,"finished");
            yield return Snap("128-assembly");
            yield return PressJob(8);
            StandAt(new Vector3(0,0,-4),0,33.5f);
            yield return new WaitForSecondsRealtime(.39f);
            yield return Tap(Key.E);
            yield return Until(()=>session.Me.Pack[ItemId.Sprinkler]==0&&w.Sites.Exists(s=>s.Kind==SiteKind.Sprinkler),"place sprinkler");
            yield return Tap(Key.Digit3);
            yield return Tap(Key.E);
            StandAt(new Vector3(1.85f,0,-4.3f),-29,15);
            yield return Snap("129-installed",.52f);

            // A personal station must accept the same recipes and dismantle cleanly.
            session.Me.Pack.SetStock(ItemId.Wood,3);session.Me.Pack.SetStock(ItemId.Iron,1);
            StandAt(new Vector3(1.5f,0,3),0,29);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Tap(Key.Tab);
            ui.WorkshopScreen.ToggleWorkshop();
            yield return PressJob(9);
            yield return Until(()=>WorkshopControls.buildingTable==1&&!ui.Blocked&&Time.unscaledTime>suppressInput,"active table preview");
            var eye=cam.transform;
            var tile=WorldQuery.Snap(eye.position-eye.forward*(eye.position.y/eye.forward.y));
            var plan=new FarmCommand{Action=Verb.BuildTable,Target=WorkshopControls.buildingTable,Point=tile};
            Debug.Log($"QA workshop preview {session.Me.Pos} to {tile} {FarmCommands.Hint(w,session.Me.Id,plan)}");
            reviewMouse.MakeCurrent();
            InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
            yield return null;yield return null;
            InputSystem.QueueStateEvent(reviewMouse,new MouseState());
            yield return Until(()=>w.Sites.Exists(s=>s.Kind==SiteKind.Workbench&&!Production.PublicTable(w,s)),"field table");
            int fresh=w.NextId;
            yield return new WaitForSecondsRealtime(.27f);
            yield return Tap(Key.E);
            yield return Until(()=>ui.AtTable(fresh),"use field table");
            yield return PressJob(1);
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.R);
            yield return Until(()=>WorldQuery.FindSite(w,fresh)==null&&session.Me.Pack[ItemId.Wood]==2&&session.Me.Pack[ItemId.Iron]==1&&session.Me.Pack[ItemId.Boards]==2,"dismantle");
            Debug.Log("QA workshop complete: E at three tables, full starter recipe, installation, field station and refund");
            End(false);Application.Quit();
        }
    }
}
#endif
