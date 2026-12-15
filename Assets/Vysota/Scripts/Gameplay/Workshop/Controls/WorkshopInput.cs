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

        internal string TableHint(WorldState w,Worker p,Site table)
        {
            var use=Requests.Use(table.Id, default, default);
            var decision=FarmCommands.Evaluate(w,p.Id,use);
            if(!decision.Allowed)return decision.Hint;
            bool fixedTable=Production.PublicTable(w,table);
            if(client.Interactions.Trigger(Control.Interact,InteractionGesture.Press,true))
            {
                client.sound.Click();client.ui.WorkshopScreen.OpenTable(table.Id);
            }
            string hint=client.Binding(Control.Interact)+"   "+Production.TableName(table.Table);
            return fixedTable?hint:client.WorksControls.Packing(w,p,table.Id,hint);
        }
    }
}
