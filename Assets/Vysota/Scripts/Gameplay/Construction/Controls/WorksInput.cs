using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    internal sealed class WorksController
    {
        readonly FarmClient client;
        StationUI UI=>client.ui;
        GameInput Inputs=>client.Inputs;
        BuildingKind previous;
        int turn;
        bool showing,shown;
        int borrowed=-1,slot,returnTo;
        ItemStack previousItem;
        ItemId kit;
        float awaiting;

        // Only an automatic pickup borrows a slot. An explicit number or drag
        // changes the belt permanently. Use normal checked inventory commands to
        // return a tool after the server has consumed the last kit.
        internal void Choosing(IInventoryView bag,int from,int to,bool automatic)
        {
            borrowed=-1;awaiting=0;
            returnTo=bag.ActiveSlot;
            kit=bag[from].Id;
            if(!automatic||IslandPlan.Kind(kit)==0)return;
            // Consuming the last material can free a belt cell for the product.
            // Nothing was swapped in this case, but the old tool is still on the belt.
            if(from==to&&(to==returnTo||IslandPlan.Kind(bag[returnTo].Id)!=0))return;
            borrowed=from;slot=to;previousItem=bag[to];
        }
        internal void Forget(){borrowed=-1;awaiting=0;returnTo=0;}
        bool Restore(Worker player,bool cancel)
        {
            var bag=player.Pack;
            if(borrowed<0||bag.ActiveSlot!=slot||borrowed!=slot&&bag[borrowed]!=previousItem||
                (cancel?bag.Held.Id!=kit:!bag.Held.Empty))return false;
            int from=borrowed,start=returnTo;
            Forget();
            if(from!=slot&&(cancel||!previousItem.Empty))client.SelectCell(from,slot);
            if(start!=slot&&IslandPlan.Kind(bag[start].Id)==0)client.SelectCell(start);
            return true;
        }
        internal WorksController(FarmClient owner)
        {
            client=owner;
            var focus=client.Interactions;
            focus.Register<Worksite>((w,p,target,hit)=>
            {
                var site=w.Works.Find(target.Id);
                if(site==null)return "";
                string title=IslandPlan.Name(site.Kind);
                string info=OfficePresenter.Status(w,site);
                string hint=site.Kind==BuildingKind.Fence?"":
                    Offer(info.Length==0?title:title+"   "+info,()=>UI.Office.Inspect(site));
                return Packing(w,p,target.Id,hint);
            });
            focus.Register<FarmTrade>((w,p,target,hit)=>
                Offer(Loc.Get("FarmUI.Warehouse")+"   "+w.Trade.Used+Loc.Get("Simple.Of")+w.Trade.Capacity,()=>UI.Office.Open(OfficeTab.Warehouse)));
            focus.Register<MillState>((w,p,target,hit)=>
                Offer(Loc.Get("Works.VillageMill")+"   "+OfficePresenter.Status(w,null),()=>UI.Office.Open(OfficeTab.Mill)));
            focus.Register<FarmWorks>((w,p,target,hit)=>target.Id==2?
                Offer(Loc.Get("TractorShop.Open"),()=>UI.Office.Open(OfficeTab.Machines,0,(int)w.Works.Tool)):
                Offer(Loc.Get("Cargo.Wagon")+"   "+w.Works.CartCount+Loc.Get("Simple.Of")+w.Works.CartCapacity,()=>UI.Office.Open(OfficeTab.Wagon)));
        }
        internal string Packing(WorldState w,Worker p,int id,string hint)
        {
            var target=PlanTarget.Find(w,id);
            if(!target.Valid)return hint;
            var take=Construction.Take(target);
            var preview=FarmCommands.Evaluate(w,p.Id,take);
            if(client.Interactions.Trigger(Control.Secondary,InteractionGesture.Hold,preview.Allowed,id))
            {
                client.session.Do(take);client.Click();client.uiRefresh=0;
                return "";
            }
            if(!preview.Allowed&&!Inputs.Held(Control.Secondary)&&hint.Length!=0)return hint;
            string action=!preview.Allowed?preview.Hint:Loc.Format("Place.PackKey",client.Binding(Control.Secondary));
            return hint.Length==0?action:hint+"     "+action;
        }
        string Offer(string title,Action action)
        {
            if(client.Interactions.Trigger(Control.Interact,InteractionGesture.Press,true))
            {client.Click();action();}
            return client.Binding(Control.Interact)+"   "+title;
        }
        void Desk(WorldState w,Worker p)
        {
            var a=w.Works;
            if(w.Fishery.For(p.Id) is Brood school){UI.Office.Open(OfficeTab.Fish,school.Facility);return;}
            if(p.Tractor){UI.Office.Open(OfficeTab.Machines,0,(int)a.Tool);return;}
            if(Freight.Near(w,p)){UI.Office.Open(OfficeTab.Platform);return;}
            var nearby=IslandPlan.At(w,p.Pos,2.6f);
            if(nearby!=null&&nearby.Kind!=BuildingKind.Fence){UI.Office.Inspect(nearby);return;}
            if(Milling.Near(w,p,0)){UI.Office.Open(OfficeTab.Mill);return;}
            if(a.HasCart&&(a.Puller==p.Id||Vector3.Distance(p.Pos,a.CartAt)<2.7f)){UI.Office.Open(OfficeTab.Wagon);return;}
            if(Machinery.NearShed(w,p.Pos)||Machinery.InReach(w,p)){UI.Office.Open(OfficeTab.Machines,0,(int)a.Tool);return;}
            UI.Office.Open(OfficeTab.Platform);
        }
        internal void Input(WorldState w,Worker p,bool hurt)
        {
            shown=false;
            if(awaiting>0&&!Restore(p,false)&&Time.unscaledTime>awaiting)Forget();
            bool usable=p.Hp>0&&p.FallTime<=0&&!RescueLines.Guided(p)&&p.Snag==0&&p.Hook==0&&
                (p.Activity==0||p.Tractor||p.Flying)&&!client.Interactions.CapturesPause;
            if(UI.Managing&&(!usable||hurt)){client.Resume();return;}
            if(!usable||Time.unscaledTime<=client.suppressInput)return;
            if(Inputs.Pressed(Control.Planner)&&p.Activity==0&&!p.Flying&&(!UI.Blocked||UI.Managing||UI.InWorkshop||UI.page==StationUI.Page.Recipes))
            {
                if(UI.InWorkshop)client.Resume();
                else UI.WorkshopScreen.Catalog();
                return;
            }
            if(UI.Blocked&&!UI.Managing&&UI.page!=StationUI.Page.Recipes)return;
            if(Inputs.Pressed(Control.Office))
            {
                if(UI.Managing)client.Resume();else Desk(w,p);
                return;
            }
            if(UI.Blocked)return;
            var a=w.Works;
            IServerCall command=null;
            if(p.Tractor&&Inputs.Pressed(Control.Lower))
                command=Machinery.Request(w,MachineAction.Lower,a.Lowered?0:1);
            else if(p.Tractor&&Inputs.Pressed(Control.Cycle))
            {
                UI.Office.Open(OfficeTab.Machines,0,(int)a.Tool);
                return;
            }
            else if(Inputs.Pressed(Control.Wagon))
            {
                var yard=Machinery.Bay(w,p,out bool ready);
                command=ready?Machinery.Request(w,MachineAction.CoupleDrill,yard.Id):
                    Hauling.Request(w,a.Puller==p.Id?HaulAction.Release:HaulAction.Hitch);
            }
            else if(Inputs.Pressed(Control.Unload))
                command=Hauling.Request(w,Hauling.Context(w,p));
            if(command==null)return;
            var result=FarmCommands.Evaluate(w,p.Id,command);
            if(result.Allowed)client.session.Do(command);
            else UI.Toast(result.Hint);
            client.uiRefresh=0;
        }

        internal void Hide()
        {
            client.art?.Works?.HidePlan();
            client.art?.HidePreview();
            client.Pens?.HidePenPlan();
            showing=false;shown=false;previous=0;
        }
        internal void FinishFrame()
        {
            if(showing&&!shown)Hide();
        }
        internal string Placement(WorldState w,Worker p)
        {
            var kind=IslandPlan.Kind(p.Pack.Held.Id);
            if(kind==0||p.Activity!=0||p.Flying||!CrewActions.Grounded(w,p))return null;
            if(kind!=previous)
            {
                Hide();
                previous=kind;
                turn=(RoundToInt(p.Yaw/90)%4+4)%4;
            }
            bool rotate=kind<=BuildingKind.Shed;
            if(!rotate)turn=0;
            if(rotate&&Inputs.Pressed(Control.Rotate)){turn=(turn+1)%4;client.Click();}
            if(Inputs.Pressed(Control.Secondary))
            {
                Hide();
                if(Restore(p,true))return "";
                if(IslandPlan.Kind(p.Pack[returnTo].Id)==0){client.SelectCell(returnTo);return "";}
                for(int i=0;i<Inventory.Hotbar;i++)
                    if(IslandPlan.Kind(p.Pack[i].Id)==0){client.SelectCell(i);return "";}
                client.ui.HudScreen.ToggleCraft();
                return "";
            }
            var eye=client.cam.transform;
            var forward=eye.forward;
            var horizontal=Vector3.ProjectOnPlane(forward,Vector3.up);
            if(horizontal.sqrMagnitude<.0001f)return Loc.Get("Place.Look");
            float raw=forward.y<-.025f?eye.position.y*horizontal.magnitude/-forward.y:1000;
            float max=IslandPlan.Rules.BuildRange-.82f;
            var point=eye.position+horizontal.normalized*Clamp(raw,.85f,max);
            point.y=0;
            var at=IslandPlan.Snap(kind,point);
            var cmd=Construction.Plan(w,kind,at,turn);
            var result=FarmCommands.Evaluate(w,p.Id,cmd);
            bool allowed=result.Allowed&&forward.y<.15f;
            showing=shown=true;
            if(IslandPlan.IsPen(kind))client.Pens.PreviewPen(at,allowed);
            else if(IslandPlan.Table(kind) is >=1 and <=3)client.art.PreviewTable(IslandPlan.Table(kind),at,allowed);
            else if(kind is BuildingKind.Beacon or BuildingKind.Sprinkler)
                client.art.Preview(Requests.Use(0,PackInventory.ToolFor(p.Pack.Held.Id),at),allowed);
            else client.art.PreviewStructure(kind,at,turn,allowed);
            if(client.Interactions.Trigger(Control.Primary,InteractionGesture.Press,allowed))
            {
                if(borrowed>=0&&p.Pack.Held.Count==1)awaiting=Time.unscaledTime+3;
                client.session.Do(cmd);client.Click();client.uiRefresh=0;
                Hide();
                return "";
            }
            string hint=forward.y>=.15f?Loc.Get("Place.Look"):result.Hint;
            if(allowed)hint=client.Binding(Control.Primary)+"   "+hint;
            if(rotate)hint+="     "+client.Binding(Control.Rotate)+"  "+Loc.Get("Build.Rotate");
            return hint+"     "+client.Binding(Control.Secondary)+"  "+Loc.Get("Place.Cancel");
        }
    }
}
