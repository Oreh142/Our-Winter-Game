using TMPro;
using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    internal sealed class FarmStrip
    {
        readonly HUDView view;
        readonly StationUI ui;
        string Key(Control c)=>ui.Key(c);
        internal FarmStrip(StationUI owner,HUDView hud)
        {
            ui=owner;view=hud;
            foreach(var t in new[]{view.OfficeKeys,view.FarmTask,view.FieldHelp,view.FarmMarker,view.FreightClock})
                Show(t,false);
        }
        static void Show(TMP_Text t,bool value)=>HudPresenter.Active(t.transform.parent,value);

        public void Refresh(WorldState w,Worker p,bool foot,bool quiet)
        {
            bool visible=quiet&&p.Hp>0&&!p.OnBus&&p.WellId==0&&p.FallTime<=0&&!p.Passenger&&!p.Reeling;
            bool ground=visible&&foot;
            var a=w.Works;
            Show(view.FreightClock,visible&&(foot||p.Tractor));
            view.FreightClock.transform.parent.GetComponent<UnityEngine.UI.Image>().enabled=!foot;
            view.FreightClock.text=Clock(w);
            view.FreightClock.color=Freight.Standing(w)&&w.Trade.Dwell<25?StationUI.Amber:StationUI.Sky;
            Show(view.OfficeKeys,ground);
            if(ground)view.InventoryKey.text=Key(Control.Inventory);
            var lot=w.Fishery.For(p.Id);
            Show(view.FieldHelp,p.Tractor||lot!=null);
            if(p.Tractor||lot!=null)
                ((RectTransform)view.FieldHelp.transform.parent).anchoredPosition=new Vector2(17,p.Tractor?-15:-49);
            if(p.Tractor)
            {
                string speed=RoundToInt(ui.game.TractorSpeed*3.6f)+Loc.Get("Hud.Speed");
                bool cart=a.Puller==p.Id;
                string name=a.Tool==Implement.None?Loc.Get("Hud.Tractor").Trim():Machinery.Name(a.Tool);
                string load=a.Tool==Implement.None?"":"     "+Machinery.LoadLabel(a);
                if(cart)load+="     "+Loc.Get("Cargo.Wagon")+" "+a.CartCount+Loc.Get("Simple.Of")+a.CartCapacity;
                string note=Machinery.Guide(w,p);
                if(a.Tool!=Implement.Plough&&(a.BinCount>0||a.Bin[3]>0||cart&&a.CartCount+a.Cart[3]>0)&&Hauling.Receiver(w,p.Pos))
                    note=Loc.Get("Simple.UnloadHere");
                else if(a.Tool!=Implement.Plough&&(a.BinCount>0||a.Bin[3]>0)&&Hauling.CartInRange(w))
                    note=Loc.Get("Simple.MoveCart");
                else if(a.Tool==Implement.Header&&a.BinCount>0&&a.BinCapacity-a.BinCount<GameRules.Current.Harvest.FieldYield)
                    note=Loc.Get("Coop.TakeFull");
                else if(a.Tool==Implement.None)
                    note=Machinery.NearShed(w,p.Pos)?Loc.Get("Simple.Shop"):
                        Loc.Format("Simple.Tricks",w.Tractor.Score,w.Tractor.Best);
                view.FieldHelp.text=speed+"     "+name+load+"\n"+note;
            }
            else if(lot!=null)
            {
                string tip=lot.Followers<lot.Count?Loc.Get("Coop.Wait"):
                    Vector3.Distance(SchoolFlight.Ring(w),p.Pos)<GameRules.Current.Harvest.DeliveryRange?
                    Loc.Get("Coop.Meet"):Loc.Get("Coop.Height");
                view.FieldHelp.text=Loc.Format("Coop.Lead",lot.Followers,lot.Count,Money(lot.Contract))+"\n"+tip;
            }
            string help=ground?Objective(w,p):"";
            if(ground)
                view.OfficeKeys.text=help.StartsWith(Key(Control.Office)+" ",System.StringComparison.Ordinal)?
                    Key(Control.Planner)+"  "+Loc.Get("Simple.Catalog"):
                    Loc.Format("Coop.Keys",Key(Control.Planner),Key(Control.Office));
            Show(view.FarmTask,help.Length!=0);
            view.FarmTask.text=help;
        }

        string Objective(WorldState w,Worker p)
        {
            var a=w.Works;
            if(a.HasCart&&(a.Puller==p.Id||Vector3.Distance(a.CartAt,p.Pos)<2.5f&&!Machinery.InReach(w,p)))
            {
                string key=a.Puller==p.Id?Loc.Get("Cargo.Detach"):Loc.Get("Cargo.Pull");
                return Loc.Format("Coop.Cart",Key(Control.Wagon),key,a.CartCount,a.CartCapacity,Key(Control.Unload));
            }
            if(IslandPlan.Kind(p.Pack.Held.Id)!=0)return "";
            if(Freight.Near(w,p))
                return Loc.Format("Coop.ByRail",Key(Control.Office),Loc.Get(w.Trade.Hold?"Freight.OnlyHand":"Coop.Auto"),Money(Freight.Reward(w)));
            var b=IslandPlan.At(w,p.Pos,2.6f);
            if(b!=null&&b.Kind!=BuildingKind.Fence)
                return Key(Control.Office)+"   "+IslandPlan.Name(b.Kind)+"\n"+OfficePresenter.Status(w,b);
            if(Milling.Near(w,p,0))
                return Key(Control.Office)+"   "+Loc.Get("Works.VillageMill")+"\n"+OfficePresenter.Status(w,null);
            if(Machinery.NearShed(w,p.Pos)||Machinery.InReach(w,p))
                return Key(Control.Office)+"   "+Loc.Get("FarmUI.Shop");
            if(ui.Office.Destination.HasValue||w.Incursion>0)return "";
            if(w.Orders!=0)
                return NurseryCycle.Lesson(w)&&!w.Works.Buildings.Exists(site=>site.Kind==BuildingKind.Incubator)?
                    Loc.Format("Coop.Hatch",Key(Control.Planner)):"";
            int need=0,waiting=0,ripe=0,dry=0,empty=0;
            ItemId next=0;
            for(int i=0;i<3;i++)
            {
                Tool crop=(Tool)i;
                int missing=Freight.Missing(w,i)-p.Pack[PackInventory.Crop(i)]-a.Bin[i]-a.Cart[i];
                if(missing<=0)continue;
                int left=CeilToInt((float)missing/GameRules.Current.Cultivation.HarvestYield);
                foreach(var bed in w.Sites)
                {
                    if(bed.Kind!=SiteKind.Plot||bed.Crop!=crop)continue;
                    left--;
                    if(bed.Growth>=1)ripe++;
                    else if(bed.Watered)waiting++;
                    else dry++;
                }
                if(left>0){need+=left;if(next==0)next=PackInventory.Seed(i);}
            }
            foreach(var bed in w.Sites)if(bed.Kind==SiteKind.Tilled)empty++;
            string Pick(ItemId id)
            {
                int n=p.Pack.Find(id);
                if(p.Pack.Held.Id==id)return "";
                if(n<0||n>=Inventory.Hotbar)return Key(Control.Inventory)+"  ";
                return ui.game.Inputs.UsingGamepad?"":(n+1)+"  ";
            }
            if(ripe>0)return Pick(ItemId.Sickle)+Loc.Get("Hoe.Reap");
            if(need>empty&&empty==0)return Pick(ItemId.Hoe)+Loc.Get("Hoe.First");
            if(need>0&&empty>0)return Pick(next)+Loc.Format("Hoe.Sow",FarmCommands.CropObject((Tool)((int)next-(int)ItemId.RyeSeed)));
            if(dry>0)return p.Water>0?Pick(ItemId.WateringCan)+Loc.Get("Hoe.Wet"):Loc.Get("Field.GetWater");
            if(waiting>0)return Loc.Get("Hoe.Wait");
            if(Freight.Full(w))return "";
            return Loc.Get("Coop.ToStation");
        }

        // Only guide the first haul. Explicit directions, flight and rescue always take priority.
        static Vector3? FirstRoute(WorldState w,Worker p,out string label)
        {
            label="";
            if(w.Orders!=0||p.Flying||w.Incursion>0||p.Reeling||p.WellId!=0||RescueLines.Guided(p)||
                p.Activity!=0&&!p.Tractor||Freight.Full(w)||Freight.AtStore(w,p))return null;
            for(int i=0;i<3;i++)
                if(p.Pack[PackInventory.Crop(i)]+w.Works.Bin[i]+w.Works.Cart[i]<Freight.Missing(w,i))return null;
            label=Loc.Get("FarmUI.Warehouse");
            return Freight.Warehouse(w);
        }
        public bool Mark(WorldState w,Worker p)
        {
            var lot=w.Fishery.For(p.Id);
            var pos=ui.Office.Destination;
            var label=ui.Office.DestinationName;
            if(lot!=null)
            {
                pos=SchoolFlight.Ring(w);label=Loc.Get("Coop.Ring");
            }
            else if(!pos.HasValue&&ui.game.Destination<0)
                pos=FirstRoute(w,p,out label);
            if(!pos.HasValue||p.Hp<1||p.OnBus||p.Seat!=0||p.RailSeat!=0||p.FallTime>0)
            {Show(view.FarmMarker,false);return false;}
            var target=pos.Value;
            if(lot==null)
            {
                if(ui.Office.Destination.HasValue)
                {
                    if(label==Loc.Get("Cargo.Wagon"))target=w.Works.CartAt;
                    if(label==Loc.Get("Hud.Tractor"))target=w.Tractor.Pos;
                    if(label==Loc.Get("FarmUI.Shop"))target=Machinery.NearestGarage(w,p.Pos);
                }
                if(Vector3.Distance(target,p.Pos)<3.25f)
                {ui.Office.ResetRoute();Show(view.FarmMarker,false);return false;}
            }
            var marker=view.FarmMarker;
            Show(marker,true);
            Vector3 uv=ui.game.View.WorldToViewportPoint(target+Vector3.up*(lot==null?2.65f:1.6f));
            var size=ui.Canvas.rect.size;
            var point=Vector2.Scale(new Vector2(uv.x-.5f,uv.y-.5f),size);
            if(uv.z<0)point=new Vector2(point.x>0?-size.x:size.x,0);
            float x=Max(60,size.x*.5f-126),y=Max(40,size.y*.5f-158);
            string start=point.x< -x?"<   ":"",end=point.x>x?"   >":"";
            string title=start+label+"  "+Distance(p,target)+end;
            if(marker.text!=title)marker.text=title;
            var backing=(RectTransform)marker.transform.parent;
            float vertical=Clamp(point.y,-y,y);
            if(Abs(point.x)<135&&vertical is > -120 and <40)vertical=42;
            backing.anchoredPosition=new Vector2(Clamp(point.x,-x,x),vertical);
            return true;
        }
    }
}
