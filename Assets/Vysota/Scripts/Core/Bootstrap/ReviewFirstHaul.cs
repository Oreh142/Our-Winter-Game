#if VYSOTA_QA && !UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Vysota.Net;
using V=UnityEngine.Vector3;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        internal sealed partial class HarvestReview
        {
            // Use the normal simulation clock and only local input, from the bus to the first sale.
            void HaulCheck(bool ok,string stage)
            {
                if(!ok)Shot("99-stopped");
                Check(ok,stage+" heading "+p.Yaw+" pitch "+p.Pitch+" dwell "+board.Dwell);
            }
            IEnumerable WalkTo(float x,float z)
            {
                var end=Time.realtimeSinceStartup+10;
                while(true)
                {
                    V delta=new V(x-p.Pos.x,0,z-p.Pos.z);
                    if(delta.magnitude<.19f)break;
                    HaulCheck(Time.realtimeSinceStartup<end,"cannot walk to "+x+","+z);
                    V d=Quaternion.Euler(0,-p.Yaw,0)*delta.normalized;
                    var stick=new Vector2(d.x,d.z)*Mathf.Clamp(.16f+delta.magnitude*.77f,.43f,1);
                    InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});
                    yield return null;
                }
                PadUp();yield return wait;
            }
            IEnumerable AimAt(V point)
            {
                var end=Time.realtimeSinceStartup+5;
                while(true)
                {
                    var target=Quaternion.LookRotation(point-c.cam.transform.position).eulerAngles;
                    var stick=new Vector2(Mathf.DeltaAngle(p.Yaw,target.y),-Mathf.DeltaAngle(p.Pitch,target.x));
                    if(stick.magnitude<1.1f)break;
                    HaulCheck(Time.realtimeSinceStartup<end,"look at "+point);
                    stick=stick.normalized*Mathf.Clamp(.155f+stick.magnitude*.045f,.205f,1);
                    InputSystem.QueueStateEvent(pad,new GamepadState{rightStick=stick});
                    yield return null;
                }
                PadUp();yield return wait;
            }
            IEnumerable ClickAt(Vector2 point)
            {
                Pointer(point);yield return null;yield return null;
                Pointer(point,true);yield return null;Pointer(point);yield return wait;
            }
            IEnumerable Tap(Key key)
            {
                Press(key);yield return null;Press();yield return wait;
            }
            internal IEnumerator FirstHaul()
            {
                c.seed=941;c.OpenSlot(Mode.Solo,1);
                yield return wait;
                HaulCheck(p.OnBus&&w.Orders==0&&w.Money==0,"fresh slot");
                while(p.OnBus)yield return null;
                yield return wait;
                Shot("90-arrival");
                Check(!w.Sites.Any(s=>s.Kind is SiteKind.Tilled or SiteKind.Plot)&&!a.HasTractor,"bare ground");
                foreach(var step in WalkTo(0,-2.3f))yield return step;
                Vector2 Mouse()=>mouse.position.ReadValue();
                var row=new[]{V.right*1.5f,V.zero,V.left*1.5f};
                // Lay out the first three beds. Aim through the camera at ground height.
                foreach(var step in Tap(Key.Digit4))yield return step;
                int i=0;
                foreach(var pos in row)
                {
                    foreach(var step in AimAt(pos))yield return step;
                    if(i==0)Shot("91-hoe");
                    foreach(var step in ClickAt(Mouse()))yield return step;
                    HaulCheck(w.Sites.Any(s=>s.Kind==SiteKind.Tilled&&s.Pos==pos),"till "+pos);
                    i++;
                }
                Shot("92-row");
                for(i=2;i>=0;i--)
                {
                    if(i==2||i==0)foreach(var step in Tap(i==0?Key.Digit6:Key.Digit5))yield return step;
                    foreach(var step in AimAt(row[i]))yield return step;
                    foreach(var step in ClickAt(Mouse()))yield return step;
                    HaulCheck(w.Sites.Any(s=>s.Kind==SiteKind.Plot&&s.Pos==row[i]&&s.Crop==(i==0?Tool.Beet:Tool.Rye)),"sow "+row[i]);
                }
                foreach(var step in Tap(Key.Digit3))yield return step;
                foreach(var pos in row)
                {
                    var bed=w.Sites.Single(s=>s.Pos==pos);
                    foreach(var step in AimAt(pos+V.up*.12f))yield return step;
                    int water=p.Water;
                    foreach(var step in ClickAt(Mouse()))yield return step;
                    HaulCheck(bed.Watered&&p.Water<water,"water "+pos);
                }
                Shot("93-water");
                foreach(var step in Tap(Key.Digit1))yield return step;
                for(i=2;i>=0;i--)
                {
                    var bed=w.Sites.Single(s=>s.Pos==row[i]);
                    while(bed.Growth<1)yield return null;
                    foreach(var step in AimAt(row[i]+V.up*.16f))yield return step;
                    if(i==2)Shot("94-ripe");
                    foreach(var step in ClickAt(Mouse()))yield return step;
                    HaulCheck(bed.Kind==SiteKind.Tilled,"reap "+row[i]);
                }
                HaulCheck(p.Pack[ItemId.Beet]>=2&&p.Pack[ItemId.Rye]>=4,"first harvest");
                Shot("95-grain");
                foreach(var step in WalkTo(0,5.8f))yield return step;
                // Leave a margin for analogue stick deadzone and the last frame of travel.
                var counter=Freight.Warehouse(w)+V.back*3.6f;
                foreach(var step in WalkTo(counter.x,counter.z))yield return step;
                HaulCheck(Freight.Near(w,p),"walk up to warehouse");
                foreach(var step in Tap(Key.F))yield return step;
                HaulCheck(ui.Managing&&ui.Office.Current==OfficeTab.Platform,"platform");
                HaulCheck(office.Tasks[0].gameObject.activeInHierarchy&&office.Tasks[0].interactable,"deposit available");
                Shot("97-check");
                foreach(var step in ClickAt(Point(office.Tasks[0])))yield return step;
                HaulCheck(w.Orders==1||Freight.Full(w),"deposit accepted");
                foreach(var step in Tap(Key.F))yield return step;
                while(w.Orders==0&&w.Time<170)yield return null;
                HaulCheck(board.Departures==1&&w.Orders==1&&w.Money==10,"first order");
                Debug.Log("FIRST HAUL PAID | "+w.Time+" seconds | "+w.Money+" rub | "+board.Used+" stored");
                Shot("98-shipped");
                c.End(false);
                yield return null;
            }
        }
    }
}
#endif
