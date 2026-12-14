using UnityEngine;
using UnityEngine.InputSystem;

namespace Vysota
{
    public sealed class GroveController
    {
        readonly FarmClient client;
        internal GroveController(FarmClient client) => this.client = client;

        internal bool chopping;

        internal string TreeAim(WorldState w,Worker p)
        {
            bool pressing=client.Inputs.Held(Control.Primary);
            if(!pressing)chopping=false;
            if(client.Inputs.Pressed(Control.PlantTree))
            {
                client.level.Planting=!client.level.Planting;
                client.sound.Click();
                client.uiRefresh=0;
                if(!client.level.Planting){client.art.HidePreview();return "";}
            }
            var view=client.cam.transform;
            bool hit=Physics.Raycast(view.position,view.forward,out var ray,5.15f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if(client.level.Planting)
            {
                client.art.HidePreview();
                if(client.Inputs.Pressed(Control.Secondary))
                {
                    client.level.Planting=false;client.uiRefresh=0;
                    client.sound.Click();
                    return "";
                }
                client.art.TreeHand(true,false);
                if(!hit||ray.collider.name!="Ground")
                    return "Саженцы  "+w.Saplings+"   •   Наведите на землю   •   ПКМ   Отмена";
                var cmd=new FarmCommand{Action=Verb.PlantTree,Point=ray.point};
                string hint=Forestry.TreeAction(w,p,cmd,false,out bool valid);
                if(valid&&Physics.CheckCapsule(ray.point+Vector3.up*.53f,ray.point+Vector3.up*2.63f,.451f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    valid=false;hint="Над саженцем должно быть свободно";
                }
                client.level.ShowSprout(ray.point,valid);
                if(client.Inputs.Pressed(Control.Primary)||client.Inputs.Pressed(Control.Interact))
                {
                    if(valid)
                    {
                        client.session.Do(cmd);
                        client.level.HideSprout();client.level.Planting=false;
                        client.art.TreeHand(true,true);
                        client.sound.Action(cmd,null,true);
                        client.visual.Impulse(.18f);
                        client.uiRefresh=0;
                        chopping=pressing;
                        return "";
                    }
                    client.sound.Click();
                }
                return (valid?"ЛКМ   ":"")+hint+"   •   Саженцы  "+w.Saplings+"   •   ПКМ   Отмена";
            }

            int id=hit?client.level.TreeTarget(ray.collider):0;
            if(id==0)
            {
                // Continuing to hold after a fall must not attack whatever the
                // disappearing trunk just revealed behind it.
                if(chopping){client.art.HidePreview();return "";}
                return null;
            }
            client.art.HidePreview();
            var tree=WorldQuery.FindSite(w,id);
            if(tree==null)return "";
            var cut=new FarmCommand{Action=Verb.ChopTree,Target=id,Point=ray.point};
            string text=Forestry.TreeAction(w,p,cut,false,out bool canChop);
            if(tree.Growth<1)return text;
            bool close=(p.Pos-tree.Pos).sqrMagnitude<=Forestry.ChopReach*Forestry.ChopReach+.16f;
            if(!close)return text;
            bool fire=pressing&&client.attackLock<=0&&canChop;
            client.art.TreeHand(false,fire);
            if(fire)
            {
                bool felled=tree.Cuts+1>=Forestry.TreeCuts(tree);
                client.session.Do(cut);
                client.attackLock=Forestry.ChopInterval;
                chopping=true;
                client.sound.Cast();
                client.sound.Action(cut,SiteKind.Stump,true);
                if(felled)client.sound.Creak();
                client.visual.Impulse(felled?.52f:.36f);
                client.uiRefresh=0;
            }
            return "ЛКМ   Рубить    "+text+"     N   Посадить ("+w.Saplings+")";
        }
    }
}
