using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using Vysota.Net;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmClient : IStationActions, IDisposable
    {
        internal readonly CrewController CrewControls;
        internal readonly FlightController FlightControls;
        internal readonly GroveController GroveControls;
        internal readonly HatcheryController HatcheryControls;
        internal readonly RescueController RescueControls;
        internal readonly TractorController TractorControls;
        internal readonly TrainController TrainControls;
        internal readonly WellController WellControls;
        internal readonly WorkshopController WorkshopControls;
        public string PhotoFolder => CrewControls.PhotoFolder;
        public void OpenPhotos() => CrewControls.OpenPhotos();
        public void Skin(bool fan) => CrewControls.Skin(fan);
        public int FocusFish => FlightControls.FocusFish;
        public float AirSpeed => FlightControls.AirSpeed;
        public bool ShowFlightKeys => FlightControls.ShowFlightKeys;
        public void Companion(MountKind kind,bool train) => FlightControls.Companion(kind,train);
        public void Sell() => FlightControls.Sell();
        public void ResetPenTool() => HatcheryControls.ResetPenTool();
        public void BeginPenTool(MountKind kind) => HatcheryControls.BeginPenTool(kind);
        public int Destination => RescueControls.Destination;
        public void Navigate(int island) => RescueControls.Navigate(island);
        public float TractorSpeed => TractorControls.TractorSpeed;
        public void ResetTableTool() => WorkshopControls.ResetTableTool();
        public void StartTable(int type) => WorkshopControls.StartTable(type);
        readonly FarmGame owner;
        public GameInput Inputs { get; private set; }
        internal Camera cam;
        internal Visuals visual;
        internal readonly FarmSound sound=new();
        internal StationUI ui;
        internal Transform scenery;
        internal FarmArt art;
        internal FarmLevel level;
        IObjectResolver root;
        internal Session session;
        internal CharacterController body;
        Vector3 stride;
        WorldState backdrop,loaded;
        internal float walk,swing,fall,autoSave,attackLock,uiRefresh,suppressInput;
        int hp,notice,seed;
        int lastSlot=-1, scrollSlot;
        ItemId lastItem;
        float scrollUntil;
        bool closing,wasDead;
        public float Motion{get;private set;}
        public float Sensitivity{get;private set;}
        public float Music{get;private set;}
        public float Effects{get;private set;}
        public Mode Mode{get;private set;}
        public Session Play=>session;
        public Camera View=>cam;

        public FarmClient(FarmGame owner, InputActionAsset controls, UIRootView uiPrefab)
        {
            this.owner = owner;
            CrewControls = new CrewController(this);
            FlightControls = new FlightController(this);
            GroveControls = new GroveController(this);
            HatcheryControls = new HatcheryController(this);
            RescueControls = new RescueController(this);
            TractorControls = new TractorController(this);
            TrainControls = new TrainController(this);
            WellControls = new WellController(this);
            WorkshopControls = new WorkshopController(this);
            Inputs = new GameInput(controls);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=90;
            Application.runInBackground=true;
            cam=Camera.main;
            VoiceOn=PlayerPrefs.GetInt("owg.mic",1)==1;
            Sensitivity=PlayerPrefs.GetFloat("look",GameConfig.Active.Camera.Sensitivity);
            Music=PlayerPrefs.GetFloat("music",GameConfig.Active.Audio.Music);
            Effects=PlayerPrefs.GetFloat("sfx",GameConfig.Active.Audio.Effects);
            sound.Build(owner.gameObject);
            sound.Volume(Music,Effects);
            ui=new StationUI(this,uiPrefab);
            visual=new Visuals(cam,ui.WorldSurface);
            Motion=visual.Motion=PlayerPrefs.GetFloat("motion",GameConfig.Active.Camera.Motion);
            CreateBody();
            Lobby();
#if VYSOTA_QA
            BeginTest();
#endif
        }
        void CreateBody()
        {
            var go=new GameObject("Работник");
            go.layer=2; // Ignore Raycast. Never pick our own capsule while walking or turning.
            body=go.AddComponent<CharacterController>();
            body.enabled=false;body.radius=.31f;body.height=1.82f;
            body.center=new Vector3(0,.915f,0);body.stepOffset=.29f;body.skinWidth=.025f;body.minMoveDistance=0;
        }
        void Scene(int worldSeed)
        {
            TractorControls.DisposeTractor();HatcheryControls.ResetPenTool();WorkshopControls.ResetTableTool();ResetSproutTool();voice.Stop();sentSpeech=false;ui.WellScreen.HideWell();WellControls.usingWell=0;RescueControls.guided=false;
            TrainControls.backrooms?.Dispose();TrainControls.backrooms=null;
            if(scenery){scenery.gameObject.SetActive(false);FlightControls.fleet.Dispose();art.Dispose();level.Dispose();UnityEngine.Object.Destroy(scenery.gameObject);}
            scenery=new GameObject("Архипелаг").transform;
            level=new FarmLevel();level.Build(worldSeed,scenery);
            art=new FarmArt();art.Build(scenery,cam);
            FlightControls.fleet=new SkyFleet(scenery){Eyes=cam};
            Physics.SyncTransforms();
        }
        void Lobby()
        {
            body.enabled=false;
            RescueControls.destination=-1;RescueControls.lastRank=-1;
            TrainControls.railSeat=CrewControls.seat=0;TrainControls.seenFall=TrainControls.railLock=0;FlightControls.airborne=false;FlightControls.velocity=Vector3.zero;FlightControls.flightLock=0;FlightControls.FocusFish=0;
            loaded=null;lastSlot=-1;scrollUntil=0;walk=swing=fall=attackLock=0;
            seed=UnityEngine.Random.Range(100000,1000000);
            backdrop=Farm.Create(1978);
            foreach(var s in backdrop.Sites)if(s.Kind==SiteKind.Plot){s.Watered=true;s.Growth=1;}
            Scene(backdrop.Seed);
            FlightControls.fleet.Tick(backdrop,null,0,0,0);
            visual.Title();visual.Seasons(backdrop,null,0);ui.Home();
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        public void ResetSproutTool(){GroveControls.chopping=false;level?.HideSprout();}
        public void Click()=>sound.Click();
        public void Setting(int index,float value)
        {
            if(index==0)Music=Clamp01(value);
            if(index==1)Effects=Clamp01(value);
            if(index==3){Motion=visual.Motion=Clamp01(value);PlayerPrefs.SetFloat("motion",Motion);}
            if(index==2)Sensitivity=Clamp(value,.03f,.33f);
            sound.Volume(Music,Effects);
            PlayerPrefs.SetFloat("music",Music);PlayerPrefs.SetFloat("sfx",Effects);PlayerPrefs.SetFloat("look",Sensitivity);
            PlayerPrefs.Save();
        }
        public void Begin(Mode mode,bool host,bool resume,string address="")
        {
            if(session!=null)return;
            try{
                var world=host?(resume?FarmSave.Load():Farm.Create(seed)):null;
                Mode=mode;
                root=Session.Build(mode);session=root.Resolve<Session>();
                session.Feedback=text=>ui.Toast(text);
                session.Start(host,address.Trim(),world);
                if(host)Ready();else ui.Wait();
            }catch(Exception ex){End(false);ui.Toast(ex.GetBaseException().Message);}
        }
        void Ready()
        {
            loaded=session.World;
            Scene(loaded.Seed);
            notice=loaded.NoticeId;hp=session.Me.Hp;
            wasDead=hp<=0;
            Teleport(session.Me);
            visual.Eye(session.Me,0,0);
            autoSave=25;
            ui.HudScreen.Hud();Resume();
            bool fan=PlayerPrefs.GetInt("vysota.fan",session.Me.Fan?1:0)!=0;
            if(fan!=session.Me.Fan)session.Do(new FarmCommand{Action=Verb.Skin,Target=fan?1:0});
        }
        internal void Teleport(Worker p)
        {
            body.enabled=false;body.transform.position=p.Pos+Vector3.up*.025f;body.enabled=true;
            fall=0;stride=Vector3.zero;
        }
        public void Resume()
        {
            suppressInput=Time.unscaledTime+.15f;
            ui.CloseSheet();
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
        }
        public void Save()
        {
            #if VYSOTA_QA
            if(!string.IsNullOrEmpty(output))return;
#endif
            if(session==null||!session.Host||loaded==null)return;
            try{FarmSave.Save(session.World);}
            catch(Exception e){ui.Toast("Не удалось сохранить смену   "+e.Message);}
        }
        public void End(bool save=true)
        {
            if(save)Save();
            root?.Dispose();root=null;session=null;
            Lobby();
        }
        public void Quit()
        {
            Save();closing=true; Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
        }
        public void Close(){if(!closing)Save();closing=true;}
        public void Dispose()
        {
            voice.Stop();TractorControls.DisposeTractor();TrainControls.backrooms?.Dispose();root?.Dispose();FlightControls.fleet?.Dispose();art?.Dispose();level?.Dispose();visual?.Dispose();ui?.Dispose();
            Inputs?.Dispose();
            sound.Dispose();
        }
        public void Tick()
        {
            if(closing)return;
            float dt=Min(Time.deltaTime,.12f);
            if(Inputs.Pressed(Control.Pause)&&(session?.Me?.WellId??0)==0)ui.Back();
            if(session!=null&&!(Mode==Mode.Solo&&ui.Blocked))session.Tick(dt);
            if(session?.Failure!=null){var msg=session.Failure;End(false);ui.Toast(msg);return;}
            if(session!=null&&loaded==null&&session.Me!=null)Ready();
            if(loaded==null){
                Inputs.SetContext(ControlContext.UI);
                visual.Title();visual.Seasons(backdrop,null,dt);level.Tick(Daylight.Postcard,0);
                art.Tick(backdrop,0,0,0);
                level.Grove(backdrop,dt,art);
                sound.Motor(false,0,false);sound.Tick(null,null,0);
                return;
            }
            var w=session.World;var p=session.Me;
            if(p==null){Inputs.SetContext(ControlContext.UI);return;}
            if(w.NoticeId!=notice){notice=w.NoticeId;ui.Toast(w.Notice,4.2f);}
            if(RescueControls.lastRank>=0&&RescueControls.lastRank!=w.Career.Level)ui.Toast("Бригада   •   Уровень "+w.Career.Level+"    P   Навыки",4);
            RescueControls.lastRank=w.Career.Level;
            UpdateVoice(p);
            FlightControls.FlightState(p);
            CrewControls.BenchState(p);
            TrainControls.RailState(p);
            TractorControls.TractorStateChanged(p);
            WellControls.WellState(w,p);
            RescueControls.GuideState(p);
            SyncInputContext(p);
            if(hp>p.Hp)visual.Hit();
            hp=p.Hp;
            if(wasDead&&hp>0)Teleport(p);
            wasDead=hp<=0;
            if(session.Host&&(autoSave-=dt)<=0){Save();autoSave=25;}
            if(p.Hp>0&&p.WellId==0&&p.RailSeat==0&&!RescueLines.Guided(p)){
                if(Inputs.Pressed(Control.Hatchery))ui.HatcheryScreen.ToggleHatchery();
                if(Inputs.Pressed(Control.Inventory))ui.HudScreen.ToggleCraft();
                if(Inputs.Pressed(Control.Garage))ui.GarageScreen.ToggleGarage();
                if(Inputs.Pressed(Control.Atlas))ui.NavigationScreen.ToggleAtlas(false);
                if(Inputs.Pressed(Control.Ledger))ui.NavigationScreen.ToggleAtlas(true);
            }
            SyncInputContext(p);
            bool play=!ui.Blocked&&p.Hp>0&&Time.unscaledTime>suppressInput;
            if(play&&!RescueLines.Guided(p)&&p.FallTime==0&&Inputs.Pressed(Control.HideHUD))art.HideHands=!art.HideHands;
            if((ui.Blocked||p.Hp<=0)&&art.HideHands)art.HideHands=false;
            ui.HudScreen.SetVisible(!art.HideHands&&p.FallTime<=0&&p.WellId==0);
            if(p.WellId!=0){if(!ui.Blocked&&p.Hp>0)WellControls.Pump(p,dt);}
            else if(RescueControls.guided)RescueControls.GuideInput(p,play);
            else if(p.Tractor)TractorControls.RideTractor(p,dt,play);
            else if(p.RailSeat!=0)TrainControls.RailInput(p,play);
            else if(p.Seat!=0)CrewControls.BenchInput(p,play);
            else if(p.Flying)FlightControls.Fly(p,dt,play);
            else if(play&&Inputs!=null)Move(p,dt);
            else {walk=0;stride=Vector3.zero;}
            var bag=p.Pack;
            if(lastSlot!=bag.ActiveSlot||lastItem!=bag.Held.Id)
            {
                lastSlot=bag.ActiveSlot;lastItem=bag.Held.Id;
                swing=0;uiRefresh=0;
                art.CancelGrip();
                ui.HudScreen.Pulse(lastSlot);
            }
            if(swing>0){swing+=dt*(art.Pouring?1.31f:w.Incursion>0?2.85f:2.10f);if(swing>=1)swing=0;}
            attackLock-=dt;
            visual.Light(w.Time,false,w.Incursion>0||TrainIncursions.Incoming(w));
            visual.Seasons(w,p,Mode==Mode.Solo&&ui.Blocked?0:dt);
            visual.Impacts(w,p);
            float elapsed=Mode==Mode.Solo&&ui.Blocked?0:dt;
            CrewActions.SyncCars(w);
            level.Islands(w);
            level.PumpWells(w,elapsed);
            level.Pens(w,elapsed);
            level.Tick(w.Time,w.Dispatch,w.Orders,elapsed,session.Host,TrainIncursions.Incoming(w)||w.Incursion>0);
            FlightControls.fleet.Tick(w,p,elapsed,FlightControls.bank,FlightControls.velocity.magnitude,FlightControls.steer);
            TrainControls.RailView(w,p);
            TractorControls.TractorView(w,p,elapsed);
            if(p.RailSeat==0&&!p.Tractor&&p.WellId==0){
                if(RescueControls.guided)RescueControls.GuideView(p);
                else if(p.Seat!=0)visual.Portrait((p.Seat+1)/2,CrewControls.photoYaw,CrewControls.photoPitch,CrewControls.photoDistance);
                else if(p.Flying)visual.Chase(p,FlightControls.AirSpeed,FlightControls.bank,FlightControls.fleet.Vehicle(p.Car),FlightControls.roadLook,p.Car>0&&w.Tractor.TowCar==p.Car);
                else visual.Eye(p,walk,swing);
            }
            sound.Train(level.TrainPosition,level.Rail.Speed,p,w);
            art.Tick(w,session.LocalId,walk,swing);
            level.Grove(w,elapsed,art);
            level.HideSprout();
            sound.Tick(w,p,walk);
            sound.Motor(p.Tractor||p.Flying&&!SkyFishing.Riding(p),p.Tractor?TractorControls.TractorSpeed:FlightControls.AirSpeed,p.Reeling);
            string hint=play&&p.Seat==0?RescueControls.ContextAction(w,p):"";
            art.ApplyGrip();
            if(!play||art.HideHands)art.HidePreview();
            uiRefresh-=dt;
            if(uiRefresh<=0){uiRefresh=.073f;ui.HudScreen.Refresh(w,p,hint);}
            ui.PackScreen.PackTick();ui.NavigationScreen.LedgerTick(w,p);ui.HatcheryScreen.HatcheryTick(w);ui.TuningScreen.TuningTick(w);ui.WorkshopScreen.WorkshopTick(w);
            ui.HudScreen.Animate(w,p);
            if(play&&p.Seat!=0&&Inputs.Pressed(Control.Photo))CrewControls.Photograph();
            SyncInputContext(p);
        }
        void SyncInputContext(Worker p)
        {
            var context = ui.Blocked || p.Hp <= 0 || p.WellId != 0 ? ControlContext.UI :
                RescueLines.Guided(p) || p.Tractor || p.RailSeat != 0 || p.Flying ? ControlContext.Vehicle :
                ControlContext.Character;
            Inputs.SetContext(context);
        }
        void Move(Worker p,float dt)
        {
            Vector2 delta=Application.isFocused?Vector2.ClampMagnitude(Inputs.Vector(Control.Look),315)*Sensitivity:Vector2.zero;
            p.Yaw=Repeat(p.Yaw+delta.x,360);
            p.Pitch=Clamp(p.Pitch-delta.y,-83,82);
            Vector3 dir=new Vector3((Inputs.Held(Control.Right)?1:0)-(Inputs.Held(Control.Left)?1:0),0,(Inputs.Held(Control.Forward)?1:0)-(Inputs.Held(Control.Back)?1:0));
            bool action=session.World.Incursion>0||TrainIncursions.Incoming(session.World);
            float speed=Inputs.Held(Control.Sprint)?(action?GameRules.Current.Workers.RunCombat:GameRules.Current.Workers.Run):(action?GameRules.Current.Workers.WalkCombat:GameRules.Current.Workers.Walk);
            dir=Quaternion.Euler(0,p.Yaw,0)*dir.normalized*speed;
            if(body.isGrounded)fall=-2;
            if(Inputs.Pressed(Control.Jump)&&body.isGrounded){fall=GameRules.Current.Workers.JumpSpeed;visual.Impulse(.21f);}
            fall=Max(-GameRules.Current.Workers.FallCap,fall-GameRules.Current.Workers.Gravity*dt);
            var old=body.transform.position;
            stride=Vector3.MoveTowards(stride,dir,dt*(action?44:dir.sqrMagnitude<.1f?26:17));
            body.Move((stride+Vector3.up*fall)*dt);
            if(body.isGrounded&&fall< -4.6f)visual.Impulse(Min(.92f,-fall*.084f));
            var pos=body.transform.position;
            if(!IslandPlots.Owned(session.World,IslandPlots.IslandAt(pos))||pos.y< -1){
                p.Pos=pos.y< -1?new Vector3(0,0,-4):old;
                Teleport(p);
            }else p.Pos=pos;
            walk=MoveTowards(walk,stride.magnitude/6,dt*7);
            float wheel=Inputs.Vector(Control.Scroll).y;
            int next=-1;
            if(Abs(wheel)>.01f)
            {
                // Wheel ticks can be faster than the guest receives authoritative snapshots.
                int current=Time.unscaledTime<scrollUntil?scrollSlot:p.Pack.ActiveSlot;
                next=(current+Inventory.Hotbar+(wheel>0?-1:1))%Inventory.Hotbar;
            }
            for(int i=0;i<Inventory.Hotbar;i++)if(Inputs.SlotPressed(i))next=i;
            if(next>=0)SelectCell(next);
            if(Inputs.Pressed(Control.PlantTree))Select(Tool.Sapling);
        }

        public void SelectCell(int index, int shortcut=-1)
        {
            var bag=session.Me.Pack;
            var cmd=shortcut<0?PackInventory.QuickSelect(bag,index):
                shortcut==index?PackInventory.Select(index):PackInventory.Equip(bag,index,shortcut);
            if(!FarmCommands.Preview(session.World,session.LocalId,cmd))return;
            scrollSlot=cmd.Action==Verb.SelectSlot?cmd.Target:cmd.Target>>8;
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
            Perform(new FarmCommand{Action=Verb.Craft,Tool=t});
        }
        void Perform(FarmCommand command)
        {
            var w=session.World;
            bool ok=FarmCommands.Preview(w,session.LocalId,command);
            var target=WorldQuery.FindSite(w,command.Target);
            var kind=target?.Kind;
            bool pour=ok&&command.Action==Verb.Use&&session.Me.Pack.Held.Id==ItemId.WateringCan&&kind is SiteKind.Plot or SiteKind.Sprinkler;
            sound.Action(command,kind,ok);
            if(command.Action==Verb.Attack){attackLock=ok?.34f:.35f;visual.Impulse(ok?.61f:.12f);}
            else if(ok&&command.Action!=Verb.Craft)visual.Impulse(pour?.075f:command.Tool==Tool.Sprinkler||command.Tool==Tool.Beacon?.43f:.23f);
            session.Do(command);
            if(command.Action!=Verb.Craft&&(ok||command.Action==Verb.Attack)){
                swing=.001f;
                var point=target?.Pos??Vector3.zero;
                art.UseTool(command,pour,kind==SiteKind.Sprinkler?point+Vector3.up*.44f:point);
            }
            uiRefresh=0;
        }
        internal string Aim(WorldState w,Worker p)
        {
            var tr=cam.transform;

            if(Inputs.Pressed(Control.Companion)){FlightControls.Companion(SkyFishing.Favourite(w,p),false);return "";}
            bool rail=TrainRiders.ClosestBar(w,p)>0;
            if(rail&&Inputs.Pressed(Control.Board)&&Time.unscaledTime>=TrainControls.railLock){
                TrainControls.railLock=Time.unscaledTime+.28f;
                session.Do(new FarmCommand{Action=Verb.Rail});
                return "";
            }
            const string grab="F   Зацепиться за поезд";
            var point=tr.position+tr.forward*5.4f;
            var cmd=new FarmCommand{Point=point,Tool=PackInventory.ToolFor(p.Pack.Held.Id)};
            bool hit=Physics.Raycast(tr.position,tr.forward,out var r,5.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if(hit){
                cmd.Point=r.point;cmd.Target=art.Target(r.collider);
                int landmark=level.Landmark(r.collider);
                if(landmark!=0)cmd.Target=landmark;
                if(cmd.Target==0&&r.collider.name!="Ground")hit=false;
            }
            int bench=level.Bench(r.collider);
            if(bench!=0)return CrewControls.BenchAim(w,p,bench,r.point.x);
            var pen=level.Pen(r.collider);
            if(pen!=MountKind.Car){
                art.HidePreview();
                string species=pen==MountKind.Spark?"Искра":"Китолёт";
                if(!SkyFishing.Tamed(w,pen))return species+"   ·   B   Приручить улов";
                if(FishBreeding.AtHome(w,pen)==0)return "Все в полёте   ·   B   Загоны";
                if(Inputs.Pressed(Control.Interact)||Inputs.Pressed(Control.Secondary))FlightControls.Companion(pen,false);
                return "E   Оседлать   ·   "+species;
            }
            int slot=FlightControls.fleet.Bay(r.collider);
            if(slot==0&&(Inputs.Pressed(Control.Board)||Inputs.Pressed(Control.AlternateSeat)))slot=CrewActions.NearbyCar(w,p);
            if(slot!=0)return CrewControls.CarAim(w,p,slot);
            var b=WorldQuery.FindBeast(w,cmd.Target);
            var direct=WorldQuery.FindSite(w,cmd.Target);
            bool reap=direct?.Kind==SiteKind.Plot&&direct.Growth>=1&&cmd.Tool==Tool.Sickle;
            if(!reap&&Inputs.Held(Control.Primary)&&attackLock<=0&&p.AttackCd<=0&&cmd.Tool==Tool.Sickle){
                var atk=cmd;atk.Action=Verb.Attack;
                if(b==null||b.Kind!=BeastKind.Leviathan)atk.Point=point;
                Perform(atk);
            }
            if(!hit||b!=null)art.HidePreview();
            if(!hit)return rail?grab:"";
            if(b!=null&&cmd.Tool!=Tool.Sickle)return PackInventory.Need(p.Pack,ItemId.Sickle);
            if(b!=null)return $"ЛКМ   {FarmCommands.Name(b.Kind)}   {b.Hp}/{b.MaxHp}";
            var s=WorldQuery.FindSite(w,cmd.Target);
            if(s==null){
                var tile=WorldQuery.Snap(cmd.Point);
                foreach(var item in w.Sites)
                    if((item.Pos-tile).sqrMagnitude<.01f){s=item;cmd.Target=item.Id;break;}
            }
            if(s?.Kind==SiteKind.Workbench){art.HidePreview();return WorkshopControls.TableHint(w,p,s);}
            if(s==null&&!PackInventory.Placeable(cmd.Tool))
            {
                art.HidePreview();
                return rail?grab:"";
            }
            var decision=FarmCommands.Evaluate(w,p.Id,cmd);
            bool valid=decision.Allowed;
            if(s==null&&(WorldQuery.Snap(cmd.Point)-p.Pos).sqrMagnitude<20)art.Preview(cmd,valid);
            else art.HidePreview();
            bool harvest=s?.Kind==SiteKind.Plot&&s.Growth>=1;
            bool cut=harvest||s?.Kind==SiteKind.Stump;
            string hint=(valid?(cut?"ЛКМ   ·   ":"ПКМ / E   ·   "):"")+decision.Hint;
            if(Inputs.Pressed(Control.Interact)||(cut?Inputs.Pressed(Control.Primary):Inputs.Pressed(Control.Secondary)))
                {if(s?.Kind==SiteKind.Well)session.Do(cmd);else Perform(cmd);}
            else if(Inputs.Pressed(Control.Remove)&&s!=null){cmd.Action=Verb.Remove;Perform(cmd);}
            return rail?(hint.Length==0?grab:hint+"     "+grab):hint;
        }
    }
}
