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
        FarmStrip farm;
        EmoteDial dial;
        TMP_Text emoteHint;
        public void Wheel(bool open,int choice,Vector2 pointer,bool pad)
        {
            if(!dial)return;
            if(open)
            {
                dial.Display(choice,pointer,pad,owner.Canvas.rect);
                if(owner.toast&&owner.toast.gameObject.activeSelf)
                    owner.toast.anchoredPosition=new Vector2(0,-14);
            }
            else Active(dial,false);
        }
        internal HudPresenter(StationUI owner) => this.owner = owner;

        internal Text health,water,day,command,bossName,location,death,flightKeys,flightMeter,focus,selection,capacity,overage,balance,order,goal,packCost,sale;
        internal Image life,jar,bossHealth,pull,tension,used;
        readonly Text[] items=new Text[Inventory.Hotbar],tags=new Text[8],counters=new Text[3];
        Text[] shortcuts;
        readonly Image[] slots=new Image[Inventory.Hotbar], icons=new Image[Inventory.Hotbar];
        readonly Button[] recipes=new Button[3];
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
        readonly Tool[] tools={Tool.Bread,Tool.Sickle,Tool.Fertilizer};

        Sprite activeSlot, emptySlot;
        public void Hud()
        {
            owner.Menus.Reset();StationUI.Remove(ref owner.hud);StationUI.Remove(ref owner.toast);
            owner.hud=owner.Open("HUD");
            farm=new FarmStrip(owner,(HUDView)owner.view);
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
            orderCrops=((HUDView)owner.view).Crops;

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
            shortcuts=((HUDView)owner.view).Shortcuts;
            for(int i=0;i<slots.Length;i++){
                shortcuts[i].text=(i+1).ToString();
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
            var flag=new GameObject("Emote key",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            var tr=flag.rectTransform;
            tr.SetParent(owner.hud,false);
            tr.anchorMin=tr.anchorMax=tr.pivot=Vector2.right;
            tr.sizeDelta=new Vector2(164,30);
            tr.anchoredPosition=new Vector2(-17,19);
            flag.raycastTarget=false;
            flag.color=StationUI.C(0x122424,.77f);
            emoteHint=new GameObject("Key",typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            emoteHint.rectTransform.SetParent(tr,false);
            emoteHint.rectTransform.sizeDelta=tr.sizeDelta;
            emoteHint.color=StationUI.Paper;
            emoteHint.raycastTarget=false;
            emoteHint.font=day.font;
            emoteHint.fontSize=15;
            emoteHint.alignment=TextAlignmentOptions.Center;
            dial=EmoteDial.Create((HUDView)owner.view);
            StationUI.Fade(owner.hud);
        }
        Image[] orderCrops;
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
            day.text=$"{WorldSeasons.SeasonName(w)}   {Loc.Format("Simple.Day",w.Day)}   {Mathf.FloorToInt(w.Time/60):00}:{Mathf.FloorToInt(w.Time%60):00}";
            bool sitting=p.Seat!=0,rail=p.RailSeat!=0,foot=!p.Flying&&!sitting&&!rail&&!p.Tractor&&!RescueLines.Guided(p);
            Active(photoKeys,sitting);Active(day,foot);
            bool choosing=dial.gameObject.activeSelf;
            Active(emoteHint.transform.parent,!choosing&&CrewEmotes.Available(p));
            emoteHint.text=owner.Key(Control.Emotes)+"   "+(CrewEmotes.Playing(p)?Loc.Get("Crew.Stop"):Loc.Get("Crew.Emotes"));
            Active(crosshair,!choosing&&!CrewEmotes.Playing(p)&&!sitting&&!rail&&!p.Tractor&&!RescueLines.Guided(p));
            if(sitting)
            {
                string zoom=owner.game.Inputs.UsingGamepad?"← →":Loc.Get("Hud.Wheel");
                photoKeys.text=Loc.Format("Hud.Controls", owner.Key(Control.Primary), zoom, owner.Key(Control.Interact));
            }
            string signal=TrainIncursions.Alert(w);
            alert.text=rail?"":signal;
            farm.Refresh(w,p,foot,signal.Length==0);
            alert.color=TrainIncursions.Incoming(w)||w.Incursion>0?StationUI.C(0xffae63):StationUI.Paper;
            Active(vitals,foot);Active(manifest,foot&&signal.Length==0);Active(strip,foot&&!choosing);Active(flying,p.Flying);Active(flightMeter.transform.parent,p.Flying);
            if(foot){
                rideKey.text="";
                health.text=p.Hp.ToString();water.text=p.Water.ToString();
                life.rectTransform.sizeDelta=new Vector2(84f*p.Hp/GameRules.Current.Workers.Health,5);
                jar.rectTransform.sizeDelta=new Vector2(p.Water*84f/WorldQuery.WaterCapacity,5);
                var bag=p.Pack;
                int products=0;
                for(int i=0;i<3;i++)if(FarmCommands.Required(w,(Tool)i)>0)products++;
                float width=278f/Mathf.Max(1,products);
                int line=0;
                for(int i=0;i<3;i++)
                {
                    int need=FarmCommands.Required(w,(Tool)i);
                    Active(counters[i],need>0);
                    Active(orderCrops[i],need>0);
                    if(need==0)continue;
                    var id=PackInventory.Crop(i);
                    int stock=bag[id]+w.Trade.Stored(id);
                    float x=10+width*line+++(width-93)*.5f;
                    orderCrops[i].rectTransform.anchoredPosition=new Vector2(x,-37);
                    counters[i].rectTransform.anchoredPosition=new Vector2(x+32,-38);
                    counters[i].text=Mathf.Min(need,stock)+Loc.Get("Simple.Of")+need;
                    counters[i].color=stock>=need?StationUI.Sky:StationUI.Paper;
                }
                for(int i=0;i<slots.Length;i++)
                {
                    var cell=bag[i];
                    bool current=i==bag.ActiveSlot;
                    icons[i].enabled=!cell.Empty;
                    if(!cell.Empty)icons[i].sprite=owner.Stamp(Items.Get(cell.Id).Icon);
                    items[i].text=PackPresenter.CountLabel(cell);
                    Active(shortcuts[i].transform.parent,!owner.game.Inputs.UsingGamepad);
                    shortcuts[i].color=current?StationUI.Amber:StationUI.Paper;
                    slots[i].sprite=current?activeSlot:emptySlot;
                    slots[i].color=current?Color.white:StationUI.C(0xe4ebe5);
                    slots[i].rectTransform.anchoredPosition=new Vector2(i*58,current?7:0);
                }
                selection.text=Time.unscaledTime<showName?
                    (bag.Held.Empty?Loc.Get("Item.EmptyHand"):Loc.Item(bag.Held.Id)):"";
                Active(selectionPlate,!choosing&&selection.text.Length>0);
                if(selectionPlate.gameObject.activeSelf)
                    selectionPlate.sizeDelta=new Vector2(selection.preferredWidth+26,26);
                overage.text=p.Pack.Load>=PackEconomy.PackCapacity(p.Pack)?Loc.Get("Hud.Full"):"";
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
                if(p.Car>0&&!riding)
                    flightKeys.text+="     "+Loc.Format("Hud.ChangeView",owner.Key(Control.ChangeView));
                if(p.AtWheel&&p.Car>0)flightKeys.text+="     "+Loc.Format("Hud.Horn",owner.Key(Control.Horn));
                void Fit(Text label,float limit)
                {
                    var plate=(RectTransform)label.transform.parent;
                    plate.sizeDelta=new Vector2(Mathf.Clamp(label.GetPreferredValues(label.text).x+26,115,limit),33);
                }
                Fit(flightMeter,405);
                Fit(flightKeys,Mathf.Min(860,owner.Canvas.rect.width-50));
                Active(meters,p.Hook!=0&&p.Bite<=0);
                pull.rectTransform.sizeDelta=new Vector2(256*p.Pull,11);
                tension.rectTransform.sizeDelta=new Vector2(256*p.Tension,9);
                tension.color=p.Tension>.73f?StationUI.C(0xff4b27):StationUI.Amber;
            }
            if(p.Tractor){prompt.anchoredPosition=new Vector2(0,-owner.Canvas.rect.height*.5f+49);}
            else prompt.anchoredPosition=new Vector2(0,-77);
            if(command.text!=hint){
                command.text=hint;
                prompt.sizeDelta=new Vector2(Mathf.Clamp(command.GetPreferredValues(hint,Mathf.Min(900,owner.Canvas.rect.width-80),64).x+32,100,Mathf.Min(930,owner.Canvas.rect.width-48)),p.Tractor?60:38);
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
            bool marked=farm.Mark(w,p);
            if(p.Seat!=0||p.RailSeat!=0||p.Tractor||RescueLines.Guided(p)){
                Active(location,false);Active(focus,false);
                foreach(var tag in tags)Active(tag,false);
                return;
            }
            bool depot=TrainIncursions.CanDispatch(w,p.Pack);
            int slot=!p.Flying&&w.Phase!=Phase.Day?CrewActions.NearbyCar(w,p,1000):0;
            if(!marked&&!p.Flying&&(depot||p.Water==0)&&owner.game.Destination<0)
                Pin(location,(depot?FarmObject.Nearest<RailwayStation>(w,p.Pos):FarmObject.Nearest<Well>(w,p.Pos)).Place(w).Frame.Pos+Vector3.up*(depot?2.35f:2.93f),depot?Loc.Get("Hud.Mail"):Loc.Get("Hud.Well"));
            else if(!marked&&slot!=0&&owner.game.Destination<0&&Vector3.Distance(p.Pos,w.Cars[slot-1].Pos)>4.35f)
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
            var view=(RecipesView)owner.view;
            capacity=view.Capacity;used=view.Used;balance=view.Balance;
            owner.BindButton(view.Garage,Loc.Get("Garage.Title"),owner.GarageScreen.Garage);
            owner.BindButton(view.Hatchery,Loc.Get("Hud.Pens"),owner.HatcheryScreen.ToggleHatchery);
            owner.PackScreen.BuildPack();
            packCost=view.PackCost;
            improve=owner.BindButton(view.Improve,"",()=>owner.game.Craft(Tool.Pack));
            trade=owner.BindButton(view.Trade,"",owner.game.Sell);
            sale=trade.GetComponentInChildren<Text>();
            owner.BindButton(view.Workshop,owner.Key(Control.Planner)+"   "+Loc.Get("Simple.Catalog"),owner.WorkshopScreen.ToggleWorkshop);
            owner.BindButton(view.Office,owner.Key(Control.Office)+"   "+Loc.Get("FarmUI.Title"),()=>owner.Office.Open(OfficeTab.Platform));
            var rules=GameRules.Current;
            string[] desc={Loc.Format("Hud.Heal",rules.Economy.BreadHeal),Loc.Format("Hud.Damage",rules.Combat.SickleUpgradeDamage),
                Loc.Format("Hud.Crops",rules.Economy.FertilizerYield)};
            for(int i=0;i<tools.Length;i++)
            {
                Tool t=tools[i];
                view.Pictures[i].sprite=owner.Stamp((int)t);
                StationUI.BindText(view.ItemNames[i],FarmCommands.Name(t));
                StationUI.BindText(view.Descriptions[i],desc[i]);
                StationUI.BindText(view.Need[i],FarmCommands.Cost(t));
                recipes[i]=owner.BindButton(view.Recipes[i],Loc.Get(t==Tool.Sickle?"Hud.Upgrade":
                    t==Tool.Bread?"Hud.EatNow":"Workshop.Craft"),()=>owner.game.Craft(t));
            }

            for(int i=0;i<2;i++){
                MountKind kind=(MountKind)(i+1);
                var choice=owner.BindButton(((RecipesView)owner.view).Choice[i],"",()=>owner.game.Companion(kind,!SkyFishing.Tamed(owner.game.Play.World,kind)));
                view.Companions[i].sprite=owner.Stamp(Items.Get(i==0?ItemId.Spark:ItemId.Whale).Icon);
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
        void UpdateBag(WorldState w,Worker p)
        {
            int space=PackEconomy.PackCapacity(p.Pack),load=p.Pack.Load;
            capacity.text=load+Loc.Get("Simple.Of")+space;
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
                var kind=(MountKind)(i+1);
                bool trained=SkyFishing.Tamed(w,kind);
                IServerCall request=trained?Requests.Mount(i+1):Requests.Tame(i+1);
                string species=FishBreeding.PetName(kind);
                bool caught=p.Pack[i==0?ItemId.Spark:ItemId.Whale]>0;
                mounts[i].GetComponentInChildren<Text>().text=!trained&&!caught?
                    Loc.Format("Simple.Catch",species):species+"\n"+Loc.Get(trained?"Hud.Mount":"Hud.Tame").Trim();
                EnableRecipe(mounts[i],FarmCommands.Preview(w,p.Id,request));
            }
            order.text=Loc.Format("Hud.Order", w.Orders+1, FarmCommands.Order(w,p.Pack));
            goal.text=p.Flying?Loc.Format("Hud.LandToExit",owner.Key(Control.Interact)):FarmCommands.Goal(w,p.Pack);
        }
    }
}
