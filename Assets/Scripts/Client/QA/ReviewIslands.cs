#if VYSOTA_QA
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Vysota.Net;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        IEnumerator IslandTest()
        {
            yield return new WaitForSecondsRealtime(.65f);
            seed=1978;
            Begin(Mode.Solo,true,false);
            yield return Until(()=>session.Me!=null,"island owner");
            var w=session.World;
            var pilot=session.Me;
            w.Time=32;
            w.Money=0;
            for(int i=1;i<=IslandPlots.IslandCount;i++)w.Money+=IslandPlots.IslandPrice(i);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Tap(Key.M);
            yield return Until(()=>ui.Blocked,"parcel atlas open");
            yield return Snap("80-atlas",.56f);
            yield return Tap(Key.M);
            yield return Until(()=>!ui.Blocked,"parcel atlas closed");
            StandAt(SkyFishing.AirPad+Vector3.left*2.55f,90,12);
            yield return new WaitForSecondsRealtime(.34f);
            yield return Tap(Key.F);
            yield return Until(()=>pilot.Flying&&pilot.Car==1,"board to survey parcels");
            Hold(Key.Space);
            yield return Until(()=>pilot.Pos.y>6,"island takeoff");
            Hold();
            // Place the aircraft at approach waypoints only. Descent, ground
            // contact, pilot exit and planting go through regular game input.
            pilot.Pos=IslandPlots.IslandPad(1)+Vector3.up*5;
            FlightControls.velocity=Vector3.zero;
            Hold(Key.LeftCtrl);
            yield return new WaitForSecondsRealtime(1.1f);
            Hold();
            if(pilot.Pos.y<3||CrewActions.Grounded(pilot)||Farm.CanPlace(w,IslandPlots.IslandCenter(1)))
            {
                Debug.LogError("QA locked parcel accepted a landing");
                Application.Quit(21);
                yield break;
            }
            for(int i=1;i<=IslandPlots.IslandCount;i++)
            {
                session.Do(new FarmCommand{Action=Verb.BuyIsland,Target=i});
                yield return Until(()=>IslandPlots.Owned(w,i),"deed "+i);
            }
            if(w.Money!=0||w.Islands!=63)
            {
                Debug.LogError("QA island billing failed");
                Application.Quit(22);
                yield break;
            }

            string[] shots={"","81-windmill","82-rowan","83-moon","84-cedar","85-mine","86-marsh"};
            art.HideHands=true;
            for(int i=1;i<=IslandPlots.IslandCount;i++)
            {
                float side=i%2==0?1:-1;
                pilot.Pos=IslandPlots.IslandCenter(i)+new Vector3(side*9,11,-18);
                pilot.Yaw=-side*22;
                pilot.Pitch=21;
                FlightControls.velocity=Vector3.zero;
                yield return Snap(shots[i],.52f);
                pilot.Pos=IslandPlots.IslandPad(i)+Vector3.up*5.5f;
                pilot.Yaw=0;pilot.Pitch=10;
                FlightControls.velocity=Vector3.zero;
                Hold(Key.LeftCtrl);
                yield return Until(()=>CrewActions.Grounded(pilot)&&IslandPlots.IslandAt(pilot.Pos)==i,"landing "+i);
                Hold();
                yield return new WaitForSecondsRealtime(.14f);
                Debug.Log($"QA island {i} {IslandPlots.IslandName(i)} landed {pilot.Pos}");
                if(i==IslandPlots.IslandCount)continue;
                Hold(Key.Space);
                yield return Until(()=>pilot.Pos.y>=2.5f,"takeoff "+i);
                Hold();
            }
            art.HideHands=false;
            yield return Tap(Key.F);
            yield return Until(()=>!pilot.Flying,"leave car on marsh");
            var field=IslandPlots.IslandCenter(IslandPlots.IslandCount);
            StandAt(field+Vector3.back*2.7f,0,31);
            yield return new WaitForSecondsRealtime(.38f);
            yield return Tap(Key.E);
            yield return Until(()=>w.Sites.Exists(s=>s.Pos==field&&s.Kind==SiteKind.Plot),"island sowing");
            yield return new WaitForSecondsRealtime(.58f);
            yield return Tap(Key.E);
            yield return Until(()=>w.Sites.Exists(s=>s.Pos==field&&s.Watered&&s.Growth>0),"island irrigation");
            yield return Snap("87-farm",.72f);
            Debug.Log("QA six parcels purchased, landed, planted and watered");
            End(false);
            Application.Quit();
        }
    }
}
#endif
