#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator TractorTest()
        {
            yield return new WaitForSecondsRealtime(.52f);
            Begin(Mode.Solo,true,false);
            var p=session.Me;
            var w=session.World;
            w.Time=27;w.Money=IslandPlots.IslandPrice(2)+28;
            session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=2});
            CrewControls.Skin(true);
            StandAt(w.Tractor.Pos+new Vector3(2.39f,0,-2.024f),-49.6f,9);
            yield return Snap("76-tractor",.53f);
            yield return Tap(Key.E);
            yield return Until(()=>p.Tractor,"tractor board");
            // Fixed simulation steps keep the camera near the apex even on a
            // background player with slow screenshot readback.
            Time.captureDeltaTime=1f/40;
            Hold(Key.W);
            for(int i=0;i<21;i++)yield return null;
            Hold(Key.W,Key.D,Key.LeftShift,Key.Q);
            yield return null;
            Hold();
            for(int i=0;i<14;i++)yield return null;
            yield return Snap("77-trick",.01f);
            yield return Until(()=>!TractorControls.gearbox.Flying&&w.Tractor.Combo>0,"tractor landing");
            Hold(Key.W,Key.A,Key.Space);
            for(int i=0;i<27;i++) yield return null;
            Hold(Key.Space);
            for(int i=0;i<19;i++)yield return null;
            Hold();
            Time.captureDeltaTime=0;
            Debug.Log($"QA tractor trick={w.Tractor.Trick} combo={w.Tractor.Combo} links={w.Tractor.Links}");
            yield return Tap(Key.E);
            yield return Until(()=>!p.Tractor&&w.Tractor.Score>0,"tractor bank");
            yield return new WaitForSecondsRealtime(.4f);

            StandAt(SkyFishing.AirPad+Vector3.right*2.72f,-90,10);
            yield return new WaitForSecondsRealtime(.25f);
            yield return Tap(Key.F);
            yield return Until(()=>p.Car==1&&p.Flying,"tow pilot");
            Hold(Key.Space);
            yield return Until(()=>p.Pos.y>=6,"winch height");
            Hold();
            yield return new WaitForSecondsRealtime(.42f);
            p.Pos=w.Tractor.Pos+Vector3.up*7.3f;
            FlightControls.velocity=Vector3.zero;
            var target=IslandPlots.IslandBay(2);
            var delta=target-p.Pos;
            p.Yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
            p.Pitch=14;
            yield return new WaitForSecondsRealtime(.28f);
            yield return Tap(Key.T);
            yield return Until(()=>w.Tractor.TowCar==1,"tow attach");
            Hold(Key.W,Key.LeftShift,Key.Space);
            yield return Until(()=>p.Pos.y>=12,"freight cruise");
            Hold(Key.W,Key.LeftShift);
            yield return Until(()=>IslandPlots.IslandAt(p.Pos)<0,"cross sky");
            yield return Snap("78-tow",.08f);
            yield return Until(()=>Vector3.ProjectOnPlane(target-p.Pos,Vector3.up).magnitude<6.3f,"arrive over island");
            Hold();
            yield return new WaitForSecondsRealtime(.94f);
            Hold(Key.LeftCtrl);
            yield return Until(()=>p.Pos.y<=7.58f,"lower tractor");
            Hold();
            yield return new WaitForSecondsRealtime(.54f);
            yield return Tap(Key.T);
            yield return Until(()=>w.Tractor.TowCar==0&&IslandPlots.IslandAt(w.Tractor.Pos)==2,"tractor delivery");
            p.Pitch=27;
            yield return Snap("79-freight",.66f);
            Debug.Log($"QA tractor complete score={w.Tractor.Score} record={w.Tractor.Best} island={IslandPlots.IslandAt(w.Tractor.Pos)}");
            End(false);
            Application.Quit();
        }
    }
}
#endif
