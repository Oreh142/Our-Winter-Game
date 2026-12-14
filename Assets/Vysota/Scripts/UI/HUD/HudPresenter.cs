using TMPro;
using Text = TMPro.TMP_Text;
using UnityEngine;
using UnityEngine.UI;
using LitMotion;

namespace Vysota
{
    public sealed class HudPresenter
    {
        readonly StationUI owner;
        internal HudPresenter(StationUI owner) => this.owner = owner;

        internal Text health,water,day,command,bossName,location,death,flightKeys,flightMeter,focus,selection,capacity,overage,balance,order,goal,packCost,sale;
        internal Image life,jar,bossHealth,pull,tension,used;
        readonly Text[] items=new Text[Inventory.Hotbar],tags=new Text[8],counters=new Text[3];
        readonly Image[] slots=new Image[Inventory.Hotbar], icons=new Image[Inventory.Hotbar];
        readonly Button[] recipes=new Button[5];
        Button improve,trade;
        readonly Button[] mounts=new Button[2];
        Text alert,rideKey,photoKeys;
        RectTransform crosshair,selectionPlate;
        RectTransform strip,prompt,bossPanel,wipe,vitals,manifest,flying,meters;
        float showName;
        RectTransform hold;
        public void HoldProgress(float progress)
        {
            if(!hold)return;
            Active(hold,progress>0);
            hold.anchorMax=new Vector2(Mathf.Clamp01(progress),0);
        }
        readonly Color[] crops={StationUI.C(0xf3bd51),StationUI.C(0xff7854),StationUI.C(0x95dbd9),StationUI.C(0x86c3e8),StationUI.C(0xf9e8b1)};
        readonly Tool[] tools={Tool.Bread,Tool.Sickle,Tool.Fertilizer,Tool.Sprinkler,Tool.Beacon};

        Sprite activeSlot, emptySlot;
        public void Hud()
        {
            owner.Menus.Reset();StationUI.Remove(ref owner.hud);StationUI.Remove(ref owner.toast);
            owner.hud=owner.Open("HUD");
            activeSlot=((HUDView)owner.view).ActiveSlot;
            emptySlot=((HUDView)owner.view).SlotBackground;
            day=((HUDView)owner.view).Day;
            owner.NavigationScreen.NavigationHud();
            vitals=((HUDView)owner.view).Vitals;

            life=((HUDView)owner.view).Life;
            jar=((HUDView)owner.view).Jar;
            health=((HUDView)owner.view).Health;
            water=((HUDView)owner.view).Water;
            manifest=((HUDView)owner.view).Manifest;

            for(int i=0;i<3;i++){

                counters[i]=((HUDView)owner.view).Counters[i];
            }
            bossPanel=((HUDView)owner.view).BossPanel;
            bossName=((HUDView)owner.view).BossName;

            bossHealth=((HUDView)owner.view).BossHealth;
            owner.CombatHudScreen.CreateStormHud();
            bossPanel.gameObject.SetActive(false);
            alert=((HUDView)owner.view).Alert;
            crosshair=((HUDView)owner.view).Crosshair;

            photoKeys=((HUDView)owner.view).PhotoKeys;
            strip=((HUDView)owner.view).Strip;
            for(int i=0;i<slots.Length;i++){
                slots[i]=((HUDView)owner.view).Slots[i];
                icons[i]=((HUDView)owner.view).Icons[i];
                items[i]=((HUDView)owner.view).Items[i];
            }
            selection=((HUDView)owner.view).Selection;
            selectionPlate=((HUDView)owner.view).SelectionPlate.rectTransform;

            rideKey=((HUDView)owner.view).RideKey;
            overage=((HUDView)owner.view).Overage;
            flying=((HUDView)owner.view).Flying;
            flightKeys=((HUDView)owner.view).FlightKeys;
            flightMeter=((HUDView)owner.view).FlightMeter;
            meters=((HUDView)owner.view).Meters.rectTransform;

            pull=((HUDView)owner.view).Pull;tension=((HUDView)owner.view).Tension;

            focus=((HUDView)owner.view).Focus;
            prompt=((HUDView)owner.view).Prompt.rectTransform;
            command=((HUDView)owner.view).Command;
            var bar=new GameObject("Hold Progress",typeof(RectTransform),typeof(Image));
            hold=(RectTransform)bar.transform;
            hold.SetParent(prompt,false);
            hold.anchorMin=hold.anchorMax=Vector2.zero;
            hold.pivot=Vector2.zero;
            hold.anchoredPosition=Vector2.zero;
            hold.sizeDelta=new Vector2(0,3);
            var fill=bar.GetComponent<Image>();
            fill.raycastTarget=false;
            fill.color=StationUI.C(0xf3bd51);
            HoldProgress(0);
            location=((HUDView)owner.view).Location;
            for(int i=0;i<tags.Length;i++)
                tags[i]=((HUDView)owner.view).Tags[i];
            wipe=((HUDView)owner.view).Wipe;
            var overlay=wipe.GetComponent<Image>();overlay.color=StationUI.C(0x280e0b,.84f);overlay.raycastTarget=false;
            death=((HUDView)owner.view).Death;
            wipe.gameObject.SetActive(false);
            StationUI.Fade(owner.hud);
        }
        public void Pulse(int index)
        {
            if(index<0||index>=slots.Length||!slots[index])return;
            showName=Time.unscaledTime+1.52f;
            var t=slots[index].rectTransform;
            LMotion.Create(1.12f,1f,.19f).WithEase(Ease.OutCubic).Bind(f=>{if(t)t.localScale=Vector3.one*f;});
        }
        internal static void Active(Component c,bool show){if(c.gameObject.activeSelf!=show)c.gameObject.SetActive(show);}
        public void Refresh(WorldState w,Worker p,string hint)
        {
            string time=w.Time<65?Loc.Get("Hud.Dawn"):w.Phase==Phase.Day?Loc.Get("Hud.Day"):w.Phase==Phase.Sunset?Loc.Get("Hud.Sunset"):Loc.Get("Hud.Night");
            day.text=$"{WorldSeasons.SeasonName(w)} {WorldSeasons.SeasonDay(w)}   {time}  {w.Day:00}   {Mathf.FloorToInt(w.Time/60):00}:{Mathf.FloorToInt(w.Time%60):00}";
            bool sitting=p.Seat!=0,rail=p.RailSeat!=0,foot=!p.Flying&&!sitting&&!rail&&!p.Tractor&&!RescueLines.Guided(p);
            Active(photoKeys,sitting);Active(day,!sitting&&!rail);Active(crosshair,!sitting&&!rail&&!p.Tractor&&!RescueLines.Guided(p));
            if(sitting)
            {
                string zoom=owner.game.Inputs.UsingGamepad?"← →":Loc.Get("Hud.Wheel");
                photoKeys.text=Loc.Format("Hud.Controls", owner.Key(Control.Primary), zoom, owner.Key(Control.Interact));
            }
            string signal=TrainIncursions.Alert(w);
            alert.text=rail?"":signal;
            alert.color=TrainIncursions.Incoming(w)||w.Incursion>0?StationUI.C(0xffae63):StationUI.Paper;
            Active(vitals,foot);Active(manifest,foot&&signal.Length==0);Active(strip,foot);Active(flying,p.Flying||p.Tractor);Active(flightMeter,p.Flying||p.Tractor);
            if(foot){
                rideKey.text="";
                health.text=p.Hp.ToString();water.text=p.Water.ToString();
                life.rectTransform.sizeDelta=new Vector2(84f*p.Hp/GameRules.Current.Workers.Health,5);
                jar.rectTransform.sizeDelta=new Vector2(p.Water*84f/WorldQuery.WaterCapacity,5);
                var bag=p.Pack;
                for(int i=0;i<3;i++)
                {
                    int need=FarmCommands.Required(w,(Tool)i);
                    int stock=bag[PackInventory.Crop(i)];
                    counters[i].text=need>0?stock+"/"+need:"–";
                    counters[i].color=need>0&&stock>=need?StationUI.Sky:StationUI.Paper;
                }
                for(int i=0;i<slots.Length;i++)
                {
                    var cell=bag[i];
                    bool current=i==bag.ActiveSlot;
                    icons[i].enabled=!cell.Empty;
                    if(!cell.Empty)icons[i].sprite=owner.Stamp(Items.Get(cell.Id).Icon);
                    items[i].text=PackPresenter.CountLabel(cell);
                    slots[i].sprite=current?activeSlot:emptySlot;
                    slots[i].color=current?Color.white:StationUI.C(0xe4ebe5);
                    slots[i].rectTransform.anchoredPosition=new Vector2(i*58,current?7:0);
                }
                selection.text=Time.unscaledTime<showName?
                    (bag.Held.Empty?Loc.Get("Item.EmptyHand"):Loc.Item(bag.Held.Id)):"";
                Active(selectionPlate,selection.text.Length>0);
                if(selectionPlate.gameObject.activeSelf)
                    selectionPlate.sizeDelta=new Vector2(selection.preferredWidth+26,26);
                overage.text=p.Pack.Load>=PackEconomy.PackCapacity(p.Pack)?Loc.Get("Hud.Full"):"";
            }else if(p.Tractor){
                var t=w.Tractor;
                flightMeter.text=Loc.Get("Hud.Tractor")+Mathf.RoundToInt(owner.game.TractorSpeed*3.6f)+Loc.Get("Hud.Speed");
                flightKeys.text=Loc.Format("Hud.Score", t.Score, t.Best, owner.Key(Control.Jump), owner.Key(Control.Jump), owner.Key(Control.Sprint));
                Active(meters,false);
            }else if(p.Flying){
                bool landed=CrewActions.Grounded(w,p);
                bool riding=SkyFishing.Riding(p);
                string role=riding?(p.Ride==MountKind.Whale?Loc.Get("Item.Whale"):Loc.Get("Item.Spark")):
                    (p.Passenger?Loc.Get("Hud.Passenger"):Loc.Get("Hud.Pilot"))+"  №"+p.Car;
                flightMeter.text=Loc.Format("Hud.Flight", p.Pos.y, owner.game.AirSpeed*3.6f, role);
                string interact=owner.Key(Control.Interact), rise=owner.Key(Control.Jump), descend=owner.Key(Control.Descend);
                string exit=landed?interact+(riding?Loc.Get("Hud.Dismount"):Loc.Get("Hud.Exit")):riding?"":Loc.Get("Input.Hold")+interact+Loc.Get("Hud.Jump");
                string move=owner.game.Inputs.UsingGamepad?Loc.Get("Hud.LeftStick"):"WASD";
                flightKeys.text=p.Hook!=0?owner.Key(Control.Secondary)+Loc.Get("Hud.Reel"):
                    p.Passenger?owner.Key(Control.Primary)+Loc.Get("Hud.Fish")+exit:
                    landed&&!riding?Loc.Format("Hud.Drive", move, descend, rise, exit):
                    (owner.game.ShowFlightKeys||landed?Loc.Format("Hud.Fly", move, owner.Key(Control.Sprint), rise, descend, exit):descend+Loc.Get("Hud.Descend")+exit);
                Active(meters,p.Hook!=0&&p.Bite<=0);
                pull.rectTransform.sizeDelta=new Vector2(256*p.Pull,11);
                tension.rectTransform.sizeDelta=new Vector2(256*p.Tension,9);
                tension.color=p.Tension>.73f?StationUI.C(0xff4b27):StationUI.Amber;
            }
            if(p.Tractor){prompt.anchoredPosition=new Vector2(0,-owner.Canvas.rect.height*.5f+72);}
            else prompt.anchoredPosition=new Vector2(0,-77);
            if(command.text!=hint){
                command.text=hint;
                prompt.sizeDelta=new Vector2(Mathf.Clamp(command.GetPreferredValues(hint,Mathf.Min(900,owner.Canvas.rect.width-80),64).x+32,100,Mathf.Min(930,owner.Canvas.rect.width-48)),38);
            }
            command.color=p.Tension>.73f?StationUI.C(0xff7343):StationUI.Paper;
            Active(prompt,!string.IsNullOrEmpty(hint));
            if(owner.page==StationUI.Page.Garage&&owner.GarageScreen.count)owner.GarageScreen.GarageStatus(w,p);
            if(owner.page==StationUI.Page.Recipes&&capacity)UpdateBag(w,p);
            var boss=w.Beasts.Find(b=>WorldQuery.Boss(b.Kind));
            Active(bossPanel,boss!=null&&foot);
            if(boss!=null){
                bossName.text=FarmCommands.Name(boss.Kind).ToUpperInvariant()+"   "+boss.Hp;
                bossHealth.rectTransform.sizeDelta=new Vector2(286f*boss.Hp/boss.MaxHp,6);
                owner.CombatHudScreen.StormHud(boss);
            }
            Active(wipe,p.Hp<=0);
            if(p.Hp<=0)death.text=Loc.Get("Hud.Returning")+Mathf.CeilToInt(p.Respawn);
        }
        void Pin(Text tag,Vector3 world,string text)
        {
            Vector3 uv=owner.game.View.WorldToViewportPoint(world);
            bool show=uv.z>1.9f&&uv.x>.075f&&uv.x<.925f&&uv.y>.16f&&uv.y<.86f;
            Active(tag,show);
            if(!show)return;
            tag.text=text;
            tag.rectTransform.anchoredPosition=Vector2.Scale(new Vector2(uv.x-.5f,uv.y-.5f),owner.Canvas.rect.size);
        }
        public void Animate(WorldState w,Worker p)
        {
            if(!owner.hud)return;
            owner.NavigationScreen.UpdateNavigation(w,p);
            if(p.Seat!=0||p.RailSeat!=0||p.Tractor||RescueLines.Guided(p)){
                Active(location,false);Active(focus,false);
                foreach(var tag in tags)Active(tag,false);
                return;
            }
            bool depot=TrainIncursions.CanDispatch(w,p.Pack);
            int slot=!p.Flying&&w.Phase!=Phase.Day?CrewActions.NearbyCar(w,p,1000):0;
            if(!p.Flying&&(depot||p.Water==0)&&owner.game.Destination<0)
                Pin(location,(depot?FarmObject.Nearest<RailwayStation>(w,p.Pos):FarmObject.Nearest<Well>(w,p.Pos)).Place(w).Frame.Pos+Vector3.up*(depot?2.35f:2.93f),depot?Loc.Get("Hud.Mail"):Loc.Get("Hud.Well"));
            else if(slot!=0&&owner.game.Destination<0&&Vector3.Distance(p.Pos,w.Cars[slot-1].Pos)>4.35f)
                Pin(location,w.Cars[slot-1].Pos+Vector3.up*2.5f,Loc.Get("Hud.Car")+slot);
            else Active(location,false);
            if(p.Flying&&p.Hook==0&&owner.game.FocusFish>0)Pin(focus,SkyFishing.FishAt(w,owner.game.FocusFish),"[     ]");
            else Active(focus,false);
            int n=0;
            foreach(var other in w.Workers)
                if(other.Id!=p.Id&&other.FallTime==0&&other.Hp>0&&n<tags.Length&&!(p.Car!=0&&other.Car==p.Car)&&(!other.Passenger||CrewActions.Driver(w,other.Car)==null))
                    Pin(tags[n++],other.Pos+Vector3.up*(SkyFishing.Riding(other)?4.22f:other.Flying?2.52f:1.96f),other.Name);
            for(;n<tags.Length;n++)Active(tags[n],false);
        }
        public void SetVisible(bool show)
        {
            if(owner.hud)Active(owner.hud,show&&owner.page==StationUI.Page.None);
            if(!show&&owner.toast)Active(owner.toast,false);
        }
        public void ToggleCraft()
        {
            if(owner.page==StationUI.Page.Recipes||owner.page==StationUI.Page.Garage||owner.page==StationUI.Page.Workshop)owner.game.Resume();
            else if(owner.page==StationUI.Page.None)Recipes();
        }
        internal void Recipes()
        {
            owner.Sheet(StationUI.Page.Recipes,Loc.Get("Hud.Backpack"));
            capacity=((RecipesView)owner.view).Capacity;
            used=((RecipesView)owner.view).Used;
            owner.BindButton(((RecipesView)owner.view).Garage,Loc.Get("Garage.Title"),owner.GarageScreen.Garage);
            owner.BindButton(((RecipesView)owner.view).Hatchery,Loc.Get("Hud.Pens"),owner.HatcheryScreen.ToggleHatchery);
            balance=((RecipesView)owner.view).Balance;

            owner.PackScreen.BuildPack();

            packCost=((RecipesView)owner.view).PackCost;
            improve=owner.BindButton(((RecipesView)owner.view).Improve,"",()=>owner.game.Craft(Tool.Pack));
            trade=owner.BindButton(((RecipesView)owner.view).Trade,"",owner.game.Sell);
            sale=trade.GetComponentInChildren<Text>();

            owner.BindButton(((RecipesView)owner.view).Workshop,Loc.Get("Hud.Tables"),owner.WorkshopScreen.ToggleWorkshop);
            var rules = GameRules.Current;
            string[] desc={Loc.Format("Hud.Heal", rules.Economy.BreadHeal),Loc.Format("Hud.Damage", rules.Combat.SickleUpgradeDamage),Loc.Format("Hud.Crops", rules.Economy.FertilizerYield),Loc.Format("Hud.Radius", Progression.Irrigation(owner.game.Play.World)),Loc.Format("Hud.Radius", Progression.BeaconRange(owner.game.Play.World))};
            for(int i=0;i<5;i++){
                Tool t=tools[i];

                StationUI.BindText(((RecipesView)owner.view).ItemNames[i],FarmCommands.Name(t));
                StationUI.BindText(((RecipesView)owner.view).Descriptions[i],desc[i]);
                var need=StationUI.BindText(((RecipesView)owner.view).Need[i],FarmCommands.Cost(t));
                if(i>=3)assembled[i-3]=need;
                recipes[i]=owner.BindButton(((RecipesView)owner.view).Recipes[i],t==Tool.Sickle?Loc.Get("Hud.Upgrade"):i<3?Loc.Get("Workshop.Craft"):Loc.Get("Hud.Select"),()=>{
                    if(t>=Tool.Bread)owner.game.Craft(t);else{owner.game.Select(t);owner.game.Resume();}
                });
            }

            for(int i=0;i<2;i++){
                MountKind kind=(MountKind)(i+1);
                var choice=owner.BindButton(((RecipesView)owner.view).Choice[i],"",()=>owner.game.Companion(kind,!SkyFishing.Tamed(owner.game.Play.World,kind)));
                mounts[i]=choice;

            }

            order=((RecipesView)owner.view).Order;
            goal=((RecipesView)owner.view).Goal;
            owner.PackScreen.packGhost.SetAsLastSibling();
            UpdateBag(owner.game.Play.World,owner.game.Play.Me);
        }
        internal static void EnableRecipe(Button button,bool enable)
        {
            button.interactable=enable;
            button.GetComponentInChildren<Text>().color=enable?StationUI.Paper:StationUI.C(0xbac1ae);
        }
        readonly Text[] assembled=new Text[2];
        void UpdateBag(WorldState w,Worker p)
        {
            int space=PackEconomy.PackCapacity(p.Pack),load=p.Pack.Load;
            capacity.text=load+" / "+space;
            used.rectTransform.sizeDelta=new Vector2(184f*Mathf.Clamp01((float)load/space),10);
            used.color=load>=space?StationUI.Rust:StationUI.Sky;
            balance.text=w.Money+Loc.Get("Units.Rubles");
            owner.PackScreen.DrawPack(p.Pack);
            packCost.text=PackEconomy.PackCost(p.Pack);
            improve.GetComponentInChildren<Text>().text=p.Pack.Tier>=PackEconomy.MaxPack?Loc.Get("Hud.MaxCapacity"):
                Loc.Get("Hud.Sew")+(p.Pack.Tier==0?GameRules.Current.Economy.MediumPack:GameRules.Current.Economy.LargePack)+Loc.Get("Hud.Slots");
            EnableRecipe(improve,FarmCommands.Preview(w,p.Id,Requests.Craft(Tool.Pack)));
            sale.text=Loc.Get("Hud.SellSurplus")+PackEconomy.PackSale(w,p.Pack)+Loc.Get("Units.Rubles");
            EnableRecipe(trade,FarmCommands.Preview(w,p.Id,Requests.Sell()));
            for(int i=0;i<3;i++)EnableRecipe(recipes[i],FarmCommands.Preview(w,p.Id,Requests.Craft(tools[i])));
            for(int i=0;i<2;i++){
                int available=Production.MachineStock(p.Pack,tools[i+3]);
                assembled[i].text=Loc.Get("Hud.AssemblyReady")+available;
                EnableRecipe(recipes[i+3],available>0&&!p.Flying);
            }
            for(int i=0;i<2;i++){
                var kind=(MountKind)(i+1);
                bool trained=SkyFishing.Tamed(w,kind);
                IServerCall request=trained?Requests.Mount(i+1):Requests.Tame(i+1);
                mounts[i].GetComponentInChildren<Text>().text=(i==0?Loc.Get("Hud.Spark"):Loc.Get("Hud.Whale"))+(trained?Loc.Get("Hud.Mount"):Loc.Get("Hud.Tame"));
                EnableRecipe(mounts[i],FarmCommands.Preview(w,p.Id,request));
            }
            order.text=Loc.Format("Hud.Order", w.Orders+1, FarmCommands.Order(w,p.Pack));
            goal.text=p.Flying?Loc.Get("Hud.LandToExit"):FarmCommands.Goal(w,p.Pack);
        }
    }
}
