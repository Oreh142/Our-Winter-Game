using UnityEngine;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        public void SelectCell(int index, int shortcut=-1)
        {
            var bag=session.Me.Pack;
            IServerCall cmd=shortcut<0?PackInventory.QuickSelect(bag,index):
                shortcut==index?PackInventory.Select(index):PackInventory.Equip(bag,index,shortcut);
            if(!FarmCommands.Preview(session.World,session.LocalId,cmd))return;
            scrollSlot=cmd is SelectSlotRequest select ? select.slot : ((EquipSlotRequest)cmd).slot;
            WorksControls.Choosing(bag,index,scrollSlot,shortcut<0);
            scrollUntil=Time.unscaledTime+.26f;
            session.Do(cmd);
            sound.Click();uiRefresh=0;
            ResetPlacement();
        }

        public void Select(Tool tool)
        {
            var bag=session.Me.Pack;
            for(int i=0;i<Inventory.Size;i++)
                if(!bag[i].Empty&&PackInventory.ToolFor(bag[i].Id)==tool){SelectCell(i);return;}
            ui.Toast(Loc.Get("Pack.NotInPack")+FarmCommands.Name(tool));
        }
        public void Craft(Tool t)
        {
            Perform(Requests.Craft(t));
        }
        void Perform(IServerCall command)
        {
            var w=session.World;
            bool ok=FarmCommands.Preview(w,session.LocalId,command);
            int id=command switch { UseRequest use => use.siteId, RemoveRequest remove => remove.siteId, _ => 0 };
            var target=WorldQuery.FindSite(w,id);
            var kind=target?.Kind;
            bool pour=ok&&command is UseRequest&&session.Me.Pack.Held.Id==ItemId.WateringCan&&kind is SiteKind.Plot or SiteKind.Sprinkler;
            sound.Action(command,kind,ok);
            if(command is AttackRequest)attackLock=ok?.34f:.35f;
            session.Do(command);
            if(command is not CraftRequest&&(ok||command is AttackRequest)){
                swing=.001f;
                var point=target?.Pos??(command is UseRequest aim?WorldQuery.Snap(aim.point):Vector3.zero);
                if(ok&&session.Me.Pack.Held.Id==ItemId.Hoe)art.ForestBurst(point,0);
                art.UseTool(command,pour,kind==SiteKind.Sprinkler?point+Vector3.up*.44f:point,ok);
            }
            uiRefresh=0;
        }
        internal string FieldAction(WorldState w,Worker p,InteractionTarget target,RaycastHit r)
        {
            var tr=cam.transform;
            var point=tr.position+tr.forward*5.4f;
            bool hit=r.collider&&(target.Id!=0||r.collider.name=="Ground");
            var cmd=Requests.Use(target.Id,PackInventory.ToolFor(p.Pack.Held.Id),hit?r.point:point);
            var b=WorldQuery.FindBeast(w,cmd.siteId);
            var s=WorldQuery.FindSite(w,cmd.siteId);
            if(hit&&b==null&&s==null){
                var tile=WorldQuery.Snap(cmd.point);
                foreach(var item in w.Sites)
                    if((item.Pos-tile).sqrMagnitude<.01f){s=item;cmd.siteId=item.Id;break;}
            }
            bool ripe=s?.Kind==SiteKind.Plot&&s.Growth>=1;
            bool swingSickle=cmd.tool==Tool.Sickle&&!ripe;
            if(swingSickle&&Interactions.Trigger(Control.Primary,InteractionGesture.Repeat,attackLock<=0&&p.AttackCd<=0)){
                var atk=Requests.Attack(cmd.siteId,cmd.point);
                if(b==null||b.Kind!=BeastKind.Leviathan)atk.point=point;
                Perform(atk);
            }
            if(!hit||b!=null)art.HidePreview();
            if(!hit)return "";
            if(b!=null&&cmd.tool!=Tool.Sickle)return PackInventory.Need(p.Pack,ItemId.Sickle);
            if(b?.Kind==BeastKind.Vacuum)
            {
                if(VacuumCombat.Guarded(b))return Loc.Get("Combat.FilterGuard");
                var hitPreview=FarmCommands.Evaluate(w,p.Id,Requests.Attack(b.Id,default));
                return hitPreview.Allowed?$"{Binding(Control.Primary)}   {hitPreview.Hint}":"";
            }
            if(b!=null)return $"{Binding(Control.Primary)}   {FarmCommands.Name(b.Kind)}   {b.Hp}{Loc.Get("Simple.Of")}{b.MaxHp}";
            if(s?.Kind==SiteKind.Workbench){art.HidePreview();return WorkshopControls.TableHint(w,p,s);}
            if(s==null&&!PackInventory.Placeable(cmd.tool))
            {
                art.HidePreview();
                return "";
            }
            var decision=FarmCommands.Evaluate(w,p.Id,cmd);
            bool valid=decision.Allowed;
            bool soil=s?.Kind is SiteKind.Tilled or SiteKind.Plot;
            if((s==null||soil)&&(WorldQuery.Snap(cmd.point)-p.Pos).sqrMagnitude<20)
                art.Preview(cmd,valid||soil&&cmd.tool==Tool.Hoe);
            else art.HidePreview();
            var use = s == null || s.Kind is SiteKind.Tilled or SiteKind.Plot or SiteKind.Stump or SiteKind.Sprinkler
                ? Control.Primary : Control.Interact;
            string hint=(valid?Binding(use)+"   ":"")+decision.Hint;
            if(Interactions.Trigger(use,InteractionGesture.Press,valid&&(use!=Control.Primary||!swingSickle)))Perform(cmd);
            else if(s?.Kind is SiteKind.Plot or SiteKind.Sprinkler or SiteKind.Beacon||s?.Kind==SiteKind.Tilled&&cmd.tool==Tool.Hoe)
            {
                var remove=Requests.Remove(cmd.siteId,cmd.point);
                var preview=FarmCommands.Evaluate(w,p.Id,remove);
                if(Interactions.Trigger(Control.Secondary,InteractionGesture.Hold,preview.Allowed,cmd.siteId))Perform(remove);
                if(preview.Allowed)
                {
                    string extra=Loc.Get("Input.Hold")+Binding(Control.Secondary)+"   "+preview.Hint;
                    hint=s.Kind==SiteKind.Tilled||cmd.tool==Tool.Hoe?extra:hint+"     "+extra;
                }
                else if(Inputs.Held(Control.Secondary))hint=preview.Hint;
            }
            return hint;
        }
    }
}
