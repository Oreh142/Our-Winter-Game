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
            scrollUntil=Time.unscaledTime+.26f;
            session.Do(cmd);
            sound.Click();uiRefresh=0;
            WorkshopControls.ResetTableTool();HatcheryControls.ResetPenTool();
        }

        public void Select(Tool tool)
        {
            var bag=session.Me.Pack;
            for(int i=0;i<Inventory.Size;i++)
                if(!bag[i].Empty&&PackInventory.ToolFor(bag[i].Id)==tool){SelectCell(i);return;}
            ui.Toast("Нет в рюкзаке   ·   "+FarmCommands.Name(tool));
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
                var point=target?.Pos??Vector3.zero;
                art.UseTool(command,pour,kind==SiteKind.Sprinkler?point+Vector3.up*.44f:point,ok);
            }
            uiRefresh=0;
        }
        internal string Aim(WorldState w,Worker p)
        {
            var tr=cam.transform;

            bool rail=TrainRiders.ClosestBar(w,p)>0;
            string grab=Binding(Control.Interact)+"   Зацепиться за поезд";
            var point=tr.position+tr.forward*5.4f;
            var cmd=Requests.Use(0, PackInventory.ToolFor(p.Pack.Held.Id), point);
            bool hit=Physics.Raycast(tr.position,tr.forward,out var r,5.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if(hit){
                cmd.point=r.point;cmd.siteId=art.Target(r.collider);
                int landmark=level.Landmark(r.collider);
                if(landmark!=0)cmd.siteId=landmark;
                if(cmd.siteId==0&&r.collider.name!="Ground")hit=false;
            }
            int bench=level.Bench(r.collider);
            if(bench!=0)return CrewControls.BenchAim(w,p,bench,r.point.x);
            var pen=level.Pen(r.collider);
            if(pen!=MountKind.Car){
                art.HidePreview();
                string species=pen==MountKind.Spark?"Искра":"Китолёт";
                if(!SkyFishing.Tamed(w,pen))return species+"   ·   Приручить улов в загонах";
                if(FishBreeding.AtHome(w,pen)==0)return "Все в полёте   ·   Рюкзак → Загоны";
                if(Inputs.Pressed(Control.Interact))FlightControls.Companion(pen,false);
                return Binding(Control.Interact)+"   Оседлать   ·   "+species;
            }
            int slot=FlightControls.fleet.Bay(r.collider);
            if(slot==0&&!hit&&!rail&&(Inputs.Pressed(Control.Interact)||Inputs.Pressed(Control.Secondary)))slot=CrewActions.NearbyCar(w,p);
            if(slot!=0)return CrewControls.CarAim(w,p,slot);
            var b=WorldQuery.FindBeast(w,cmd.siteId);
            var s=WorldQuery.FindSite(w,cmd.siteId);
            if(hit&&b==null&&s==null){
                var tile=WorldQuery.Snap(cmd.point);
                foreach(var item in w.Sites)
                    if((item.Pos-tile).sqrMagnitude<.01f){s=item;cmd.siteId=item.Id;break;}
            }
            bool ripe=s?.Kind==SiteKind.Plot&&s.Growth>=1;
            bool swingSickle=cmd.tool==Tool.Sickle&&!ripe;
            if(swingSickle&&Inputs.Held(Control.Primary)&&attackLock<=0&&p.AttackCd<=0){
                var atk=Requests.Attack(cmd.siteId,cmd.point);
                if(b==null||b.Kind!=BeastKind.Leviathan)atk.point=point;
                Perform(atk);
            }
            if(!hit||b!=null)art.HidePreview();
            if(!hit)return rail?GrabTrain(grab):"";
            if(b!=null&&cmd.tool!=Tool.Sickle)return PackInventory.Need(p.Pack,ItemId.Sickle);
            if(b!=null)return $"{Binding(Control.Primary)}   {FarmCommands.Name(b.Kind)}   {b.Hp}/{b.MaxHp}";
            if(s?.Kind==SiteKind.Workbench){art.HidePreview();return WorkshopControls.TableHint(w,p,s);}
            if(s==null&&!PackInventory.Placeable(cmd.tool))
            {
                art.HidePreview();
                return rail?GrabTrain(grab):"";
            }
            var decision=FarmCommands.Evaluate(w,p.Id,cmd);
            bool valid=decision.Allowed;
            if(s==null&&(WorldQuery.Snap(cmd.point)-p.Pos).sqrMagnitude<20)art.Preview(cmd,valid);
            else art.HidePreview();
            var use = s == null || s.Kind is SiteKind.Plot or SiteKind.Stump or SiteKind.Well or SiteKind.Sprinkler
                ? Control.Primary : Control.Interact;
            string hint=(valid?Binding(use)+"   ·   ":"")+decision.Hint;
            if(Inputs.Pressed(use)&&(use!=Control.Primary||!swingSickle))
                {if(s?.Kind==SiteKind.Well)session.Do(cmd);else Perform(cmd);}
            else if(s?.Kind is SiteKind.Plot or SiteKind.Sprinkler or SiteKind.Beacon)
            {
                if(Inputs.Performed(Control.Remove))Perform(Requests.Remove(cmd.siteId,cmd.point));
                if(s.Kind!=SiteKind.Plot)hint+="   ·   Удерж. "+Binding(Control.Remove)+" — убрать";
            }
            else if(rail&&s==null&&(!valid||Inputs.Pressed(Control.Interact)))return GrabTrain(grab);
            return hint;
        }

        string GrabTrain(string hint)
        {
            if(Inputs.Pressed(Control.Interact)&&Time.unscaledTime>=TrainControls.railLock)
            {
                TrainControls.railLock=Time.unscaledTime+.28f;
                session.Rpc.Rail();
            }
            return hint;
        }
    }
}
