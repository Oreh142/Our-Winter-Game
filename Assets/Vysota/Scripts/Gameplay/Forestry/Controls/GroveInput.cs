using UnityEngine;
using UnityEngine.InputSystem;

namespace Vysota
{
    public sealed class GroveController
    {
        readonly FarmClient client;
        internal GroveController(FarmClient client)
        {
            this.client=client;
            client.Interactions.Register<GroveSession>((w,p,target,ray)=>TreeAction(w,p,ray,target.Id));
        }


        internal string TreeAction(WorldState w,Worker p,RaycastHit ray,int id)
        {
            bool hit=ray.collider;
            if(p.Pack.Held.Id==ItemId.Sapling)
            {
                client.art.HidePreview();
                if(hit&&ray.collider.name!="Ground"&&id==0)return null;
                client.art.TreeHand(true,false);
                if(!hit||ray.collider.name!="Ground")
                    return Loc.Get("Tree.Saplings")+p.Pack.Held.Count+Loc.Get("Tree.Aim");
                var decision=client.session.Preview.PlantTree(ray.point);
                string hint=decision.Hint;
                bool valid=decision.Allowed;
                if(valid&&Physics.CheckCapsule(ray.point+Vector3.up*.53f,ray.point+Vector3.up*2.63f,.451f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    valid=false;hint=Loc.Get("Tree.ClearAbove");
                }
                client.Trees.ShowSprout(ray.point,valid);
                if(client.Inputs.Pressed(Control.Primary))
                {
                    if(valid)
                    {
                        client.session.Rpc.PlantTree(ray.point);
                        client.Trees.HideSprout();
                        client.art.TreeHand(true,true);
                        client.sound.Action(Requests.PlantTree(ray.point),null,true);
                        client.uiRefresh=0;
                        return "";
                    }
                    client.sound.Click();
                }
                return (valid?client.Binding(Control.Primary)+"   ":"")+hint+Loc.Get("Tree.Count")+p.Pack.Held.Count+Loc.Get("Tree.Cancel");
            }

            if(id==0)return null;
            client.art.HidePreview();
            var tree=WorldQuery.FindSite(w,id);
            if(tree==null)return "";
            var action=client.session.Preview.For(tree).ChopTree();
            string text=action.Hint;
            bool canChop=action.Allowed;
            if(tree.Growth<1||p.Pack.Held.Id!=ItemId.Axe)return text;
            bool close=(p.Pos-tree.Pos).sqrMagnitude<=Forestry.ChopReach*Forestry.ChopReach+.16f;
            if(!close)return text;
            bool fire=client.Interactions.Trigger(Control.Primary,InteractionGesture.Repeat,canChop&&client.attackLock<=0);
            bool felled=fire && tree.Cuts+1>=Forestry.TreeCuts(tree);
            client.art.TreeHand(false,fire,felled);
            if(fire)
            {
                client.session.Rpc.For(tree).ChopTree();
                client.attackLock=Forestry.ChopInterval;
                client.sound.Cast();
                client.sound.Action(Requests.ChopTree(id),SiteKind.Stump,true);
                if(felled)client.sound.Creak();
                client.uiRefresh=0;
            }
            return client.Binding(Control.Primary)+Loc.Get("Tree.ChopHint")+text;
        }
    }
}
