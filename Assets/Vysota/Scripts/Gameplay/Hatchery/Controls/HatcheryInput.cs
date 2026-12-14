using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class HatcheryController
    {
        readonly FarmClient client;
        internal HatcheryController(FarmClient client)
        {
            this.client=client;
            client.Interactions.Register<FishPen>((w,p,target,hit)=>
                client.Interactions.Offer(w,p,Requests.MountAtPen(target.Id),Control.Interact));
        }

        internal MountKind plannedPen;
        public void ResetPenTool()
        {
            plannedPen=MountKind.Car;
            client.Pens?.HidePenPlan();
        }
        public void BeginPenTool(MountKind kind)
        {
            client.Resume();
            plannedPen=kind;
            client.art.HideHands=false;
            client.art.HidePreview();
            client.uiRefresh=0;
        }
        internal string PenHint(WorldState w,Worker p)
        {
            if(plannedPen==MountKind.Car)return null;
            if(p.Hp<=0||p.Flying||p.Tractor||p.Seat!=0||p.RailSeat!=0||RescueLines.Guided(p))
            {
                ResetPenTool();return null;
            }
            client.art.HidePreview();
            if(client.Inputs.Pressed(Control.Secondary))
            {
                ResetPenTool();client.uiRefresh=0;return "";
            }
            var t=client.cam.transform;
            if(t.forward.y>=-.02f)
            {
                client.Pens.HidePenPlan();
                return Loc.Get("Pen.Aim")+client.Binding(Control.Secondary)+Loc.Get("Pen.Cancel");
            }
            var point=WorldQuery.Snap(t.position-t.forward*(t.position.y/t.forward.y));
            var cmd=Requests.BuildPen((int)plannedPen, point);
            var decision=FarmCommands.Evaluate(w,p.Id,cmd);
            bool valid=decision.Allowed;
            if((p.Pos-point).sqrMagnitude<=144)client.Pens.PreviewPen(point,valid);
            else client.Pens.HidePenPlan();
            if(valid&&client.Inputs.Pressed(Control.Primary))
            {
                client.session.Do(cmd);
                client.sound.Click();
                ResetPenTool();
                client.uiRefresh=0;
                return "";
            }
            return (valid?client.Binding(Control.Primary)+"   ":"")+decision.Hint+"   ·   "+client.Binding(Control.Secondary)+Loc.Get("Pen.Cancel");
        }
    }
}
