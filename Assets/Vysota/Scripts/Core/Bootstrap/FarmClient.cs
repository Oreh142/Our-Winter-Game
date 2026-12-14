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
        internal Vector2 LookDelta(float mouseLimit, float dt) =>
            Inputs.CameraDelta(mouseLimit, Sensitivity, GameConfig.Active.Camera.StickLookSpeed, dt);
        internal string Binding(Control control) => Inputs.Label(control);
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
            Inputs = new GameInput(controls, GameConfig.Active.Camera.MenuCursorSpeed);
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
        }
        void CreateBody()
        {
            var go=new GameObject("Работник");
            go.layer=2; // Ignore Raycast. Never pick our own capsule while walking or turning.
            body=go.AddComponent<CharacterController>();
            body.enabled=false;body.radius=.31f;body.height=1.82f;
            body.center=new Vector3(0,.915f,0);body.stepOffset=.29f;body.skinWidth=.025f;body.minMoveDistance=0;
        }
        void Scene()
        {
            TractorControls.DisposeTractor();HatcheryControls.ResetPenTool();WorkshopControls.ResetTableTool();ResetSproutTool();voice.Stop();sentSpeech=false;ui.WellScreen.HideWell();WellControls.usingWell=0;RescueControls.guided=false;
            TrainControls.backrooms?.Dispose();TrainControls.backrooms=null;
            if(scenery){scenery.gameObject.SetActive(false);FlightControls.fleet.Dispose();art.Dispose();level.Dispose();UnityEngine.Object.Destroy(scenery.gameObject);}
            scenery=new GameObject("Объекты сессии").transform;
            level=new FarmLevel(owner.Scenery,scenery);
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
            backdrop=Farm.Create(1978,owner.Scenery.TreePositions());
            foreach(var s in backdrop.Sites)if(s.Kind==SiteKind.Plot){s.Watered=true;s.Growth=1;}
            Scene();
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
                var world=host?(resume?FarmSave.Load():Farm.Create(seed,owner.Scenery.TreePositions())):null;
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
            Scene();
            notice=loaded.NoticeId;hp=session.Me.Hp;
            wasDead=hp<=0;
            Teleport(session.Me);
            visual.Eye(session.Me,0);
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
    }
}
