using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Vysota
{
    public sealed class WorkshopController
    {
        readonly FarmClient client;
        internal WorkshopController(FarmClient client) => this.client = client;

        internal int buildingTable;
        public void ResetTableTool()
        {
            if(buildingTable!=0)client.art?.HidePreview();
            buildingTable=0;
        }
        public void StartTable(int type)
        {
            client.Resume();
            buildingTable=type;
            client.art.HideHands=false;
            client.uiRefresh=0;
        }
        internal string TablePlacement(WorldState w,Worker p)
        {
            if(buildingTable==0)return null;
            if(p.Flying||p.Tractor||p.Seat!=0||RescueLines.Guided(p))
            {
                ResetTableTool();return null;
            }
            if(client.Inputs.Pressed(Control.Secondary)){ResetTableTool();return "";}
            var eye=client.cam.transform;
            if(eye.forward.y>-.08f)
            {
                client.art.HidePreview();return "Наведите на поле    ·    "+client.Binding(Control.Secondary)+"   Отмена";
            }
            var tile=WorldQuery.Snap(eye.position-eye.forward*(eye.position.y/eye.forward.y));
            var cmd=new FarmCommand{Action=Verb.BuildTable,Target=buildingTable,Point=tile};
            var decision=FarmCommands.Evaluate(w,p.Id,cmd);
            bool valid=decision.Allowed;
            if((tile-p.Pos).sqrMagnitude<42)client.art.PreviewTable(buildingTable,tile,valid);
            else client.art.HidePreview();
            if(valid&&client.Inputs.Pressed(Control.Primary))
            {
                client.session.Do(cmd);client.sound.Click();ResetTableTool();client.uiRefresh=0;return "";
            }
            return (valid?client.Binding(Control.Primary)+"    ":"")+decision.Hint+"    ·    "+client.Binding(Control.Secondary)+"   Отмена";
        }
        internal string TableHint(WorldState w,Worker p,Site table)
        {
            var use=new FarmCommand{Action=Verb.Use,Target=table.Id};
            var decision=FarmCommands.Evaluate(w,p.Id,use);
            if(!decision.Allowed)return decision.Hint;
            bool fixedTable=Production.PublicTable(w,table);
            if(client.Inputs.Pressed(Control.Interact))
            {
                client.sound.Click();client.ui.WorkshopScreen.OpenTable(table.Id);
            }
            else if(!fixedTable&&client.Inputs.Performed(Control.Remove))
                client.session.Do(new FarmCommand{Action=Verb.Remove,Target=table.Id});
            return client.Binding(Control.Interact)+"    "+Production.TableName(table.Table)+(fixedTable?"":"    ·    Удерж. "+client.Binding(Control.Remove)+" — разобрать");
        }
    }
}
