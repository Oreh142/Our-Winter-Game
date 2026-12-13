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
        internal Button JobButton(int code)=>page!=Page.Workshop?null:code switch
        {
            8=>deploy[0],9=>buildBench[1],_=>makePart[code]
        };
        internal bool AtTable(int id)=>page==Page.Workshop&&activeTable==id;
    }
    public sealed partial class FarmGame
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
                var table=Farm.FindSite(w,a.Home[index-1]);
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
            yield return Until(()=>w.Wood==0&&a.Boards==6,"boards");
            yield return Snap("126-joiner");
            yield return PressJob(2);
            yield return Open(2);
            yield return PressJob(3);
            yield return Until(()=>a.Frames==1&&a.Plates==2&&a.Boards==2,"plate stock");
            yield return Snap("127-press");
            yield return PressJob(4);
            yield return Open(3);
            yield return PressJob(5);
            yield return Until(()=>a.Sprinklers==1&&w.Wood==0&&w.Iron==0&&a.Drives==0&&a.Frames==0,"finished");
            yield return Snap("128-assembly");
            yield return PressJob(8);
            StandAt(new Vector3(0,0,-4),0,33.5f);
            yield return new WaitForSecondsRealtime(.39f);
            yield return Tap(Key.E);
            yield return Until(()=>a.Sprinklers==0&&w.Sites.Exists(s=>s.Kind==SiteKind.Sprinkler),"place sprinkler");
            yield return Tap(Key.E);
            StandAt(new Vector3(1.85f,0,-4.3f),-29,15);
            yield return Snap("129-installed",.52f);

            // A personal station must accept the same recipes and dismantle cleanly.
            w.Wood=3;w.Iron=1;
            Farm.SyncPack(w);
            StandAt(new Vector3(1.5f,0,3),0,29);
            yield return new WaitForSecondsRealtime(.22f);
            yield return Tap(Key.Tab);
            ui.ToggleWorkshop();
            yield return PressJob(9);
            yield return Until(()=>buildingTable==1&&!ui.Blocked&&Time.unscaledTime>suppressInput,"active table preview");
            var eye=cam.transform;
            var tile=Farm.Snap(eye.position-eye.forward*(eye.position.y/eye.forward.y));
            var plan=new FarmCommand{Action=Verb.BuildTable,Target=buildingTable,Point=tile};
            Debug.Log($"QA workshop preview {session.Me.Pos} to {tile} {Farm.Hint(w,session.Me.Id,plan)}");
            reviewMouse.MakeCurrent();
            InputSystem.QueueStateEvent(reviewMouse,new MouseState().WithButton(MouseButton.Left));
            yield return null;yield return null;
            InputSystem.QueueStateEvent(reviewMouse,new MouseState());
            yield return Until(()=>w.Sites.Exists(s=>s.Kind==SiteKind.Workbench&&!Farm.PublicTable(w,s)),"field table");
            int fresh=w.NextId;
            yield return new WaitForSecondsRealtime(.27f);
            yield return Tap(Key.E);
            yield return Until(()=>ui.AtTable(fresh),"use field table");
            yield return PressJob(1);
            yield return Tap(Key.Tab);
            yield return new WaitForSecondsRealtime(.3f);
            yield return Tap(Key.R);
            yield return Until(()=>Farm.FindSite(w,fresh)==null&&w.Wood==2&&w.Iron==1&&a.Boards==2,"dismantle");
            Debug.Log("QA workshop complete: E at three tables, full starter recipe, installation, field station and refund");
            End(false);Application.Quit();
        }
    }
}
#endif
