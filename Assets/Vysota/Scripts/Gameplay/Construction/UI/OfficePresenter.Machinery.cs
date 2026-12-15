using UnityEngine;
using static UnityEngine.Mathf;
using static Vysota.DeskStyle;

namespace Vysota
{
    public sealed partial class OfficePresenter
    {
        static readonly int[] implementIcons={59,50,49,7,60,48,61};
        static readonly string[] directions=
        {
            "FarmUI.Idle",
            "FarmUI.Drill",
            "FarmUI.Header",
            "FarmUI.Spread",
            "FarmUI.Tank",
            "TractorShop.CartHelp",
            "TractorShop.Furrow"
        };
        TuningRoom bay;
        bool comparing,turnDrag;
        static string Load(TrackedInts a)=>Loc.Format("Cargo.List",a[0],a[1],a[2],a[3]);

        void BindBay()
        {
            var desk=view.Bay;
            ui.BindButton(desk.Left,"<",()=>{bay.Drag(45,0);Refresh();});
            ui.BindButton(desk.Right,">",()=>{bay.Drag(-45,0);Refresh();});
            ui.BindButton(desk.Rotate,"",()=>{bay.Turning=!bay.Turning;Refresh();});
            ui.BindButton(desk.Compare,"",()=>{comparing=!comparing;Refresh();});
            ui.BindButton(desk.Upgrades,"",()=>
            {
                if(tab==OfficeTab.Kits)Back();
                else Switch(OfficeTab.Kits);
            });
        }

        internal void CloseBay()
        {
            if(bay==null)return;
            if(view&&view.Bay.Photo)view.Bay.Photo.texture=null;
            bay.Dispose();
            bay=null;
            turnDrag=false;
        }

        void Turntable()
        {
            if(bay==null)return;
            if(TuningPresenter.DragPreview(ui,view.Bay.Photo,bay,ref turnDrag))Refresh();
            bay.Tick(Min(.09f,Time.unscaledDeltaTime));
        }

        void OpenBay()
        {
            var desk=view.Bay;
            bool kits=tab==OfficeTab.Kits;
            desk.Rows[(int)Implement.Plough].transform.SetSiblingIndex(kits?Machinery.LastProduct:1);
            Caption(desk.Upgrades,Loc.Get(kits?"FarmUI.BackTools":"Works.Upgrade"),Head);
            if(bay==null)bay=new TuningRoom(true);
            desk.Photo.texture=bay.Photo;
        }

        void PreviewControls(bool compare, bool nursery=false)
        {
            var desk=view.Bay;
            Caption(desk.Rotate,Loc.Get(bay.Turning?"Tuning.Stop":"Tuning.Rotate"),Head);
            if(compare)Caption(desk.Compare,Loc.Get(comparing?"Tuning.Try":"Tuning.Compare"),Head);
            else desk.Compare.gameObject.SetActive(false);
            Bottom(Loc.Get(nursery?"TractorShop.DragView":"TractorShop.Drag"));
        }

        void Machines(WorldState w,Worker p)
        {
            var a=w.Works;
            var desk=view.Bay;
            bool garage=Machinery.NearShed(w,p.Pos);
            bool ready=Machinery.Servicing(w,p);
            int fitted=a.Puller!=0&&WorldQuery.Player(w,a.Puller)?.Tractor==true?Machinery.Cart:(int)a.Tool;
            List(Loc.Get("FarmUI.Shop"),"",Machinery.LastProduct+1);
            for(int i=0;i<=Machinery.LastProduct;i++)
            {
                bool bought=Machinery.Bought(a,i);
                bool active=i>0&&i==fitted;
                string price=active?Loc.Get("TractorShop.Fitted"):bought?Loc.Get("TractorShop.Own"):Money(Machinery.Cost(i));
                Row(i,Machinery.Product(i).TrimEnd(),price,implementIcons[i],active);
            }
            bool compare=selected!=fitted;
            if(!compare)comparing=false;
            int shown=comparing?fitted:selected;
            bay.FitTractor(shown,fitted,a);
            bool current=shown==fitted&&a.HasTractor;
            desk.Heading.text=Machinery.Product(shown).TrimEnd();
            desk.Mode.text=current?Loc.Get(shown==0?"Works.Bare":"TractorShop.Fitted"):
                Loc.Get(shown==0?"Works.Bare":"TractorShop.Try");
            desk.Mode.color=current?StationUI.Sky:StationUI.Amber;
            desk.Detail.text=Loc.Get(directions[shown]);
            PreviewControls(compare);
            if(comparing)
            {
                advice=a.HasTractor?Loc.Get("TractorShop.Now"):Loc.Get("Works.Bare");
                if(shown==0)desk.Detail.text=Loc.Get("TractorShop.Empty");
                else if(shown!=Machinery.Cart)advice=Machinery.LoadLabel(a);
                return;
            }
            if(!Machinery.Bought(a,selected))
            {
                var cmd=Machinery.Request(w,MachineAction.Buy,selected);
                Command(0,Loc.Format("TractorShop.Buy",Money(Machinery.Cost(selected))),cmd,true);
                advice=errors[0]??Loc.Get(selected switch
                {
                    0=>"TractorShop.Shared",
                    Machinery.Cart=>"TractorShop.Hitch",
                    _=>"TractorShop.Separate"
                });
                if(!garage)Route(1,Machinery.NearestGarage(w,p.Pos),Loc.Get("FarmUI.Shop"));
                else if(!a.HasTractor&&selected!=0)Button(1,Loc.Get("Hud.Tractor"),()=>Pick(0));
                return;
            }
            if(selected==Machinery.Cart){WagonCard(w,p);return;}
            if(selected==Machinery.Tractor)
            {
                desk.Detail.text=Loc.Format("TractorShop.Equipped",fitted==0?Loc.Get("Works.Bare"):Machinery.Product(fitted));
                if(a.Tool!=Implement.None)Command(0,Loc.Get("Works.TakeOff"),Machinery.Request(w,MachineAction.Select,0),true);
                else if(!Machinery.InReach(w,p))Route(0,w.Tractor.Pos,Loc.Get("Hud.Tractor"));
                else if(fitted==Machinery.Cart)Command(0,Loc.Get("Cargo.Detach"),Hauling.Request(w,HaulAction.Release),true);
                else Button(0,Loc.Get("TractorShop.PickPlough"),()=>Pick((int)Implement.Plough),true);
                Button(2,Loc.Get("Garage.Tune"),()=>ui.TuningScreen.OpenTuning(CarParts.Tractor),true);
                Command(1,Loc.Get(a.Assist?"Works.Hand":"Works.Row"),Machinery.Request(w,MachineAction.Guide,a.Assist?0:1));
                if(!garage)Route(3,Machinery.NearestGarage(w,p.Pos),Loc.Get("FarmUI.Shop"));
                advice=errors[0]??Loc.Format("TractorShop.Width",(a.Width*Fieldwork.RowWidth).ToString("0.0"));
                return;
            }
            var tool=(Implement)selected;
            if(tool!=a.Tool)
            {
                Command(0,Loc.Get("Works.Attach"),Machinery.Request(w,MachineAction.Select,selected),true);
                advice=errors[0]??Loc.Get("TractorShop.Ready");
                if(!garage)Route(1,Machinery.NearestGarage(w,p.Pos),Loc.Get("FarmUI.Shop"));
                if(!Machinery.InReach(w,p))Route(2,w.Tractor.Pos,Loc.Get("Hud.Tractor"));
                return;
            }
            advice=Machinery.LoadLabel(a);
            if(p.Tractor)Command(0,Loc.Get(a.Lowered?"Works.Up":"Works.Lower"),Machinery.Request(w,MachineAction.Lower,a.Lowered?0:1),true);
            if(tool==Implement.Drill)
            {
                int next=(a.Grain+1)%3;
                Command(1,Loc.Get("Works.Change")+Loc.Item(PackInventory.Seed(next)),Machinery.Request(w,MachineAction.Grain,next));
            }
            else if(p.Tractor||tool==Implement.Plough)
                Button(2,Loc.Get("Garage.Tune"),()=>ui.TuningScreen.OpenTuning(CarParts.Tractor),true);
                Command(1,Loc.Get(a.Assist?"Works.Hand":"Works.Row"),Machinery.Request(w,MachineAction.Guide,a.Assist?0:1));
            if(tool is Implement.Drill or Implement.Tank or Implement.Spreader)
                Command(2,Loc.Get("Works.FillTool"),Machinery.Request(w,MachineAction.Fill),!p.Tractor);
            else if(tool==Implement.Header)Button(2,Loc.Get("Cargo.Loads"),()=>Switch(OfficeTab.Wagon,0,1));
            if(ready)Command(3,Loc.Get("Works.TakeOff"),Machinery.Request(w,MachineAction.Select,0));
            else Route(3,Machinery.NearestGarage(w,p.Pos),Loc.Get("FarmUI.Shop"));
        }

        // The tank is bought once on the equipment page. Only permanent upgrades
        // appear here. The sales command remains authoritative for each one.
        static readonly (Kit type,int model,int icon,string caption)[] upgrades=
        {
            (Kit.Wide,(int)Implement.Plough,61,"Works.Double"),
            (Kit.Bin,(int)Implement.Header,44,"Works.Bigger"),
            (Kit.Motor,Machinery.Tractor,24,"Works.Power"),
            (Kit.Trailer,Machinery.Cart,48,"Works.Carry"),
            (Kit.AutoFeed,0,29,"Works.Feeders"),
            (Kit.Deep,0,43,"Works.Winch")
        };
        void Kits(WorldState w,Worker p)
        {
            var a=w.Works;
            var desk=view.Bay;
            List(Loc.Get("Works.Upgrade"),Loc.Get("FarmUI.Cost"),upgrades.Length);
            for(int i=0;i<upgrades.Length;i++)
            {
                var item=upgrades[i];
                bool owned=a.Installed(item.type);
                Row(i,Machinery.UpgradeName(item.type),owned?Loc.Get("TractorShop.Own"):Money(Machinery.Price(item.type)),item.icon,owned);
            }
            var (kit,model,_,caption)=upgrades[selected];
            bool fitted=a.Installed(kit);
            bool nursery=kit is Kit.AutoFeed or Kit.Deep;
            if(fitted)comparing=false;
            desk.Heading.text=Loc.Get("Works.Upgrade");
            desk.Mode.text=Loc.Get(fitted?"Works.Installed":comparing?"TractorShop.Stock":"TractorShop.Try");
            desk.Mode.color=fitted?StationUI.Sky:StationUI.Amber;
            desk.Detail.text=Loc.Get(caption);
            bay.FitTractor(model,(int)a.Tool,a,kit,!comparing);
            PreviewControls(!fitted,nursery);
            if(comparing){advice=Loc.Get("TractorShop.Stock");return;}
            if(!fitted)
                Command(0,Loc.Format("TractorShop.Buy",Money(Machinery.Price(kit))),Machinery.Request(w,MachineAction.Upgrade,(int)kit),true);
            advice=errors[0]??(kit==Kit.Wide&&!a.Owns(Implement.Plough)?
                Loc.Get("TractorShop.PloughExtra"):Loc.Get("FarmUI.KitInfo"));
            if(!nursery)
                Button(1,Machinery.Product(model).TrimEnd(),()=>Switch(OfficeTab.Machines,0,model));
            else Button(1,Loc.Get("FarmUI.BackTools"),()=>Back());
            if(!Machinery.NearShed(w,p.Pos)&&(!nursery||!Freight.Near(w,p)))
                Route(2,Machinery.NearestGarage(w,p.Pos),Loc.Get("FarmUI.Shop"));
        }
        void WagonCard(WorldState w,Worker p)
        {
            var a=w.Works;
            view.Bay.Detail.text=Loc.Get("Cargo.Wagon")+"    "+a.CartCount+Loc.Get("Simple.Of")+a.CartCapacity+
                "        "+Distance(p,a.CartAt);
            advice=Load(a.Cart);
            Button(0,Loc.Get("Cargo.Manage"),()=>Switch(OfficeTab.Wagon),true);
            Route(1,a.CartAt,Loc.Get("Cargo.Wagon"));
            if(a.Puller==0)
            {
                Command(2,Loc.Get("Cargo.Recall"),Hauling.Request(w,HaulAction.Recall));
                if(p.Tractor)Command(3,Loc.Get("Cargo.Pull"),Hauling.Request(w,HaulAction.Hitch));
            }
            else Command(2,Loc.Get("Cargo.Detach"),Hauling.Request(w,HaulAction.Release));
        }
        void Wagon(WorldState w,Worker p)
        {
            var a=w.Works;
            List(Loc.Get("Cargo.Loads"),Loc.Get("FarmUI.Condition"),4);
            Row(0,Loc.Get("Cargo.Wagon"),a.CartCount+Loc.Get("Simple.Of")+a.CartCapacity,48);
            Row(1,Loc.Get("Works.Header"),a.BinCount+Loc.Get("Simple.Of")+a.BinCapacity,49);
            Row(2,Loc.Get("Hud.Backpack"),p.Pack.Load+Loc.Get("Simple.Of")+PackEconomy.PackCapacity(p.Pack),8);
            Row(3,Loc.Get("FarmUI.Warehouse"),w.Trade.Used+Loc.Get("Simple.Of")+w.Trade.Capacity,44);
            bool header=selected==1;
            string load=Load(header?a.Bin:a.Cart);
            string owner=WorldQuery.Player(w,a.Puller)?.Name??Loc.Get("Cargo.Parked");
            Card(Loc.Get(header?"Works.Header":"Cargo.Wagon"),header?Machinery.Name(a.Tool):owner,header?49:48,
                load+"\n"+Loc.Get("Cargo.UnloadAt"),Loc.Get("Cargo.Info"));
            Gauge(header?Machinery.LoadLabel(a):Loc.Get("Cargo.Wagon")+"   "+a.CartCount+Loc.Get("Simple.Of")+a.CartCapacity,
                header?(float)a.BinCount/a.BinCapacity:(float)a.CartCount/a.CartCapacity);
            void Haul(int slot,string title,HaulAction op,bool hot=false)=>Command(slot,title,Hauling.Request(w,op),hot);
            if(selected==0)
            {
                Haul(0,Loc.Get(a.Puller==p.Id?"Cargo.Detach":"Cargo.Pull"),a.Puller==p.Id?HaulAction.Release:HaulAction.Hitch,true);
                Haul(1,Loc.Get("Cargo.Recall"),HaulAction.Recall);
                Haul(2,Loc.Get("Cargo.Store"),HaulAction.CartToStore);
                Route(3,a.CartAt,Loc.Get("Cargo.Wagon"));
            }
            if(selected==1||selected==3)
            {
                Haul(0,Loc.Get("Cargo.BinCart"),HaulAction.Transfer,true);
                Haul(1,Loc.Get("Cargo.BinDesk"),HaulAction.ToStore);
                Haul(2,Loc.Get("Cargo.CartDesk"),HaulAction.CartToStore);
                Route(3,Freight.Warehouse(w),Loc.Get("FarmUI.Warehouse"));
            }
            if(selected==2)
            {
                Haul(0,Loc.Get("Cargo.Take"),HaulAction.TakeBag,true);
                Haul(1,Loc.Get("Cargo.Give"),HaulAction.TipBag);
                Route(3,a.CartAt,Loc.Get("Cargo.Wagon"));
            }
            Bottom(Loc.Get("Cargo.Side"));
        }
    }
}
