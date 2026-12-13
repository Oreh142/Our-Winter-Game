using UnityEngine;
using UnityEngine.InputSystem;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        bool chopping;

        string TreeAim(WorldState w,Worker p)
        {
            var keys=Keyboard.current;
            var mouse=Mouse.current;
            if(keys==null||mouse==null)return null;
            bool pressing=mouse.leftButton.isPressed;
            if(!pressing)chopping=false;
            if(keys.nKey.wasPressedThisFrame)
            {
                level.Planting=!level.Planting;
                sound.Click();
                uiRefresh=0;
                if(!level.Planting){art.HidePreview();return "";}
            }
            var view=cam.transform;
            bool hit=Physics.Raycast(view.position,view.forward,out var ray,5.15f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if(level.Planting)
            {
                art.HidePreview();
                if(mouse.rightButton.wasPressedThisFrame)
                {
                    level.Planting=false;uiRefresh=0;
                    sound.Click();
                    return "";
                }
                art.TreeHand(true,false);
                if(!hit||ray.collider.name!="Ground")
                    return "Саженцы  "+w.Saplings+"   •   Наведите на землю   •   ПКМ   Отмена";
                var cmd=new FarmCommand{Action=Verb.PlantTree,Point=ray.point};
                string hint=Farm.TreeAction(w,p,cmd,false,out bool valid);
                if(valid&&Physics.CheckCapsule(ray.point+Vector3.up*.53f,ray.point+Vector3.up*2.63f,.451f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    valid=false;hint="Над саженцем должно быть свободно";
                }
                level.ShowSprout(ray.point,valid);
                if(mouse.leftButton.wasPressedThisFrame||keys.eKey.wasPressedThisFrame)
                {
                    if(valid)
                    {
                        session.Do(cmd);
                        level.HideSprout();level.Planting=false;
                        art.TreeHand(true,true);
                        sound.Action(cmd,null,true);
                        visual.Impulse(.18f);
                        uiRefresh=0;
                        chopping=pressing;
                        return "";
                    }
                    sound.Click();
                }
                return (valid?"ЛКМ   ":"")+hint+"   •   Саженцы  "+w.Saplings+"   •   ПКМ   Отмена";
            }

            int id=hit?level.TreeTarget(ray.collider):0;
            if(id==0)
            {
                // Continuing to hold after a fall must not attack whatever the
                // disappearing trunk just revealed behind it.
                if(chopping){art.HidePreview();return "";}
                return null;
            }
            art.HidePreview();
            var tree=Farm.FindSite(w,id);
            if(tree==null)return "";
            var cut=new FarmCommand{Action=Verb.ChopTree,Target=id,Point=ray.point};
            string text=Farm.TreeAction(w,p,cut,false,out bool canChop);
            if(tree.Growth<1)return text;
            bool close=(p.Pos-tree.Pos).sqrMagnitude<=Farm.ChopReach*Farm.ChopReach+.16f;
            if(!close)return text;
            bool fire=pressing&&attackLock<=0&&canChop;
            art.TreeHand(false,fire);
            if(fire)
            {
                bool felled=tree.Cuts+1>=Farm.TreeCuts(tree);
                session.Do(cut);
                attackLock=Farm.ChopInterval;
                chopping=true;
                sound.Cast();
                sound.Action(cut,SiteKind.Stump,true);
                if(felled)sound.Creak();
                visual.Impulse(felled?.52f:.36f);
                uiRefresh=0;
            }
            return "ЛКМ   Рубить    "+text+"     N   Посадить ("+w.Saplings+")";
        }
    }
}
