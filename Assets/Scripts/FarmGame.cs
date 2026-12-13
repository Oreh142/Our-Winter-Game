using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using Vysota.Net;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame : MonoBehaviour
    {
        Camera cam;
        Visuals visual;
        readonly FarmSound sound=new();
        StationUI ui;
        Transform scenery;
        FarmArt art;
        FarmLevel level;
        IObjectResolver root;
        Session session;
        CharacterController body;
        Vector3 stride;
        WorldState backdrop,loaded;
        float walk,swing,fall,autoSave,attackLock,uiRefresh,suppressInput;
        int hp,notice,seed;
        Tool selected;
        bool closing,wasDead;
        public float Motion{get;private set;}
        public float Sensitivity{get;private set;}
        public float Music{get;private set;}
        public float Effects{get;private set;}
        public Mode Mode{get;private set;}
        public Session Play=>session;
        public Tool Selected=>selected;
        public Camera View=>cam;

        void Awake()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=90;
            Application.runInBackground=true;
            cam=Camera.main;
            VoiceOn=PlayerPrefs.GetInt("owg.mic",1)==1;
            Sensitivity=PlayerPrefs.GetFloat("look",.13f);
            Music=PlayerPrefs.GetFloat("music",.65f);
            Effects=PlayerPrefs.GetFloat("sfx",.8f);
            sound.Build(gameObject);
            sound.Volume(Music,Effects);
            ui=new StationUI(this);
            visual=new Visuals(cam,ui.Canvas);
            Motion=visual.Motion=PlayerPrefs.GetFloat("motion",.8f);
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
            DisposeTractor();ResetPenTool();ResetTableTool();ResetSproutTool();voice.Stop();sentSpeech=false;ui.HideWell();usingWell=0;guided=false;
            backrooms?.Dispose();backrooms=null;
            if(scenery){scenery.gameObject.SetActive(false);fleet.Dispose();art.Dispose();level.Dispose();Destroy(scenery.gameObject);}
            scenery=new GameObject("Архипелаг").transform;
            level=new FarmLevel();level.Build(worldSeed,scenery);
            art=new FarmArt();art.Build(scenery,cam);
            fleet=new SkyFleet(scenery){Eyes=cam};
            Physics.SyncTransforms();
        }
        void Lobby()
        {
            body.enabled=false;
            destination=-1;lastRank=-1;
            railSeat=seat=0;seenFall=railLock=0;airborne=false;velocity=Vector3.zero;flightLock=0;FocusFish=0;
            loaded=null;selected=Tool.Rye;walk=swing=fall=attackLock=0;
            seed=UnityEngine.Random.Range(100000,1000000);
            backdrop=Farm.Create(1978);
            foreach(var s in backdrop.Sites)if(s.Kind==SiteKind.Plot){s.Watered=true;s.Growth=1;}
            Scene(backdrop.Seed);
            fleet.Tick(backdrop,null,0,0,0);
            visual.Title();visual.Seasons(backdrop,null,0);ui.Home();
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        public void ResetSproutTool(){if(level!=null)level.Planting=false;chopping=false;}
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
            ui.Hud();Resume();
            bool fan=PlayerPrefs.GetInt("vysota.fan",session.Me.Fan?1:0)!=0;
            if(fan!=session.Me.Fan)session.Do(new FarmCommand{Action=Verb.Skin,Target=fan?1:0});
        }
        void Teleport(Worker p)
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
        void OnApplicationQuit(){if(!closing)Save();closing=true;}
        void OnDestroy()
        {
            voice.Stop();DisposeTractor();backrooms?.Dispose();root?.Dispose();fleet?.Dispose();art?.Dispose();level?.Dispose();visual?.Dispose();ui?.Dispose();
            sound.Dispose();
        }
        void Update()
        {
            if(closing)return;
            float dt=Min(Time.deltaTime,.12f);
            var k=Keyboard.current;
            if(k!=null&&k.escapeKey.wasPressedThisFrame&&usingWell==0)ui.Back();
            if(session!=null&&!(Mode==Mode.Solo&&ui.Blocked))session.Tick(dt);
            if(session?.Failure!=null){var msg=session.Failure;End(false);ui.Toast(msg);return;}
            if(session!=null&&loaded==null&&session.Me!=null)Ready();
            if(loaded==null){
                visual.Title();visual.Seasons(backdrop,null,dt);level.Tick(Daylight.Postcard,0);
                art.Tick(backdrop,0,Tool.Rye,0,0);
                level.Grove(backdrop,dt,art);
                sound.Motor(false,0,false);sound.Tick(null,null,0);
                return;
            }
            var w=session.World;var p=session.Me;
            if(p==null)return;
            if(w.NoticeId!=notice){notice=w.NoticeId;ui.Toast(w.Notice,4.2f);}
            if(lastRank>=0&&lastRank!=w.Career.Level)ui.Toast("Бригада   •   Уровень "+w.Career.Level+"    P   Навыки",4);
            lastRank=w.Career.Level;
            UpdateVoice(p);
            FlightState(p);
            BenchState(p);
            RailState(p);
            TractorStateChanged(p);
            WellState(w,p);
            GuideState(p);
            if(hp>p.Hp)visual.Hit();
            hp=p.Hp;
            if(wasDead&&hp>0)Teleport(p);
            wasDead=hp<=0;
            if(session.Host&&(autoSave-=dt)<=0){Save();autoSave=25;}
            if(k!=null&&p.Hp>0&&p.RailSeat==0&&!Farm.Guided(p)){
                if(k.bKey.wasPressedThisFrame)ui.ToggleHatchery();
                if(k.tabKey.wasPressedThisFrame)ui.ToggleCraft();
                if(k.hKey.wasPressedThisFrame)ui.ToggleGarage();
                if(k.mKey.wasPressedThisFrame)ui.ToggleAtlas(false);
                if(k.pKey.wasPressedThisFrame)ui.ToggleAtlas(true);
            }
            bool play=!ui.Blocked&&p.Hp>0&&Time.unscaledTime>suppressInput;
            if(play&&!Farm.Guided(p)&&p.FallTime==0&&k!=null&&k.f2Key.wasPressedThisFrame)art.HideHands=!art.HideHands;
            if((ui.Blocked||p.Hp<=0)&&art.HideHands)art.HideHands=false;
            ui.SetVisible(!art.HideHands&&p.FallTime<=0&&p.WellId==0);
            if(p.WellId!=0)Pump(p,k,Mouse.current,dt);
            else if(guided)GuideInput(p,k,play);
            else if(p.Tractor)RideTractor(p,k,Mouse.current,dt,play);
            else if(p.RailSeat!=0)RailInput(p,k,Mouse.current,play);
            else if(p.Seat!=0)BenchInput(p,k,Mouse.current,play);
            else if(p.Flying)Fly(p,k,Mouse.current,dt,play);
            else if(play&&k!=null&&Mouse.current!=null)Move(p,k,Mouse.current,dt);
            else {walk=0;stride=Vector3.zero;}
            if(swing>0){swing+=dt*(art.Pouring?1.31f:w.Incursion>0?2.85f:2.10f);if(swing>=1)swing=0;}
            attackLock-=dt;
            visual.Light(w.Time,false,w.Incursion>0||Farm.Incoming(w));
            visual.Seasons(w,p,Mode==Mode.Solo&&ui.Blocked?0:dt);
            visual.Impacts(w,p);
            float elapsed=Mode==Mode.Solo&&ui.Blocked?0:dt;
            Farm.SyncCars(w);
            level.Islands(w);
            level.PumpWells(w,elapsed);
            level.Pens(w,elapsed);
            level.Tick(w.Time,w.Dispatch,w.Orders,elapsed,session.Host,Farm.Incoming(w)||w.Incursion>0);
            fleet.Tick(w,p,elapsed,bank,velocity.magnitude,steer);
            RailView(w,p);
            TractorView(w,p,elapsed);
            if(p.RailSeat==0&&!p.Tractor&&p.WellId==0){
                if(guided)GuideView(p);
                else if(p.Seat!=0)visual.Portrait((p.Seat+1)/2,photoYaw,photoPitch,photoDistance);
                else if(p.Flying)visual.Chase(p,AirSpeed,bank,fleet.Vehicle(p.Car),roadLook,p.Car>0&&w.Tractor.TowCar==p.Car);
                else visual.Eye(p,walk,swing);
            }
            sound.Train(level.TrainPosition,level.Rail.Speed,p,w);
            art.Tick(w,session.LocalId,selected,walk,swing);
            level.Grove(w,elapsed,art);
            level.HideSprout();
            sound.Tick(w,p,walk);
            sound.Motor(p.Tractor||p.Flying&&!Farm.Riding(p),p.Tractor?TractorSpeed:AirSpeed,p.Reeling);
            string hint=play&&p.Seat==0?ContextAction(w,p):"";
            if(!play||art.HideHands)art.HidePreview();
            uiRefresh-=dt;
            if(uiRefresh<=0){uiRefresh=.073f;ui.Refresh(w,p,hint);}
            ui.PackTick();ui.LedgerTick(w,p);ui.HatcheryTick(w);ui.TuningTick(w);ui.WorkshopTick(w);
            ui.Animate(w,p);
            if(play&&p.Seat!=0&&k!=null&&k.f3Key.wasPressedThisFrame)Photograph();
        }
        void Move(Worker p,Keyboard k,Mouse m,float dt)
        {
            Vector2 delta=Application.isFocused?Vector2.ClampMagnitude(m.delta.ReadValue(),315)*Sensitivity:Vector2.zero;
            p.Yaw=Repeat(p.Yaw+delta.x,360);
            p.Pitch=Clamp(p.Pitch-delta.y,-83,82);
            Vector3 dir=new Vector3((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),0,(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));
            bool action=session.World.Incursion>0||Farm.Incoming(session.World);
            float speed=k.leftShiftKey.isPressed?(action?6.45f:5.35f):(action?3.8f:2.94f);
            dir=Quaternion.Euler(0,p.Yaw,0)*dir.normalized*speed;
            if(body.isGrounded)fall=-2;
            if(k.spaceKey.wasPressedThisFrame&&body.isGrounded){fall=5;visual.Impulse(.21f);}
            fall=Max(-22,fall-14.6f*dt);
            var old=body.transform.position;
            stride=Vector3.MoveTowards(stride,dir,dt*(action?44:dir.sqrMagnitude<.1f?26:17));
            body.Move((stride+Vector3.up*fall)*dt);
            if(body.isGrounded&&fall< -4.6f)visual.Impulse(Min(.92f,-fall*.084f));
            var pos=body.transform.position;
            if(!Farm.Owned(session.World,Farm.IslandAt(pos))||pos.y< -1){
                p.Pos=pos.y< -1?new Vector3(0,0,-4):old;
                Teleport(p);
            }else p.Pos=pos;
            walk=MoveTowards(walk,stride.magnitude/6,dt*7);
            int n=(int)selected;
            if(Abs(m.scroll.y.ReadValue())>.01f)n=(n+(m.scroll.y.ReadValue()>0?4:1))%5;
            for(int i=0;i<5;i++)if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)n=i;
            if(n!=(int)selected)Select((Tool)n);
        }
        public void Select(Tool t)
        {
            selected=t;ui.Pulse((int)t);sound.Click();uiRefresh=0;
        }
        public void Craft(Tool t)
        {
            Perform(new FarmCommand{Action=Verb.Craft,Tool=t});
        }
        void Perform(FarmCommand command)
        {
            var w=session.World;
            bool ok=Farm.Preview(w,session.LocalId,command);
            var target=Farm.FindSite(w,command.Target);
            var kind=target?.Kind;
            bool pour=ok&&command.Action==Verb.Use&&(kind==SiteKind.Plot&&!target.Watered||kind==SiteKind.Sprinkler);
            sound.Action(command,kind,ok);
            if(command.Action==Verb.Attack)visual.Impulse(ok?.61f:.12f);
            else if(ok&&command.Action!=Verb.Craft)visual.Impulse(pour?.075f:command.Tool==Tool.Sprinkler||command.Tool==Tool.Beacon?.43f:.23f);
            session.Do(command);
            if(command.Action!=Verb.Craft&&(ok||command.Action==Verb.Attack)){
                swing=.001f;
                var point=target?.Pos??Vector3.zero;
                art.UseTool(command,pour,kind==SiteKind.Sprinkler?point+Vector3.up*.44f:point);
            }
            uiRefresh=0;
        }
        string Aim(WorldState w,Worker p)
        {
            var k=Keyboard.current;var m=Mouse.current;
            var tr=cam.transform;
            if(k==null||m==null)return "";
            if(k.gKey.wasPressedThisFrame){Companion(Farm.Favourite(w,p),false);return "";}
            bool rail=Farm.ClosestBar(w,p)>0;
            if(rail&&k.fKey.wasPressedThisFrame&&Time.unscaledTime>=railLock){
                railLock=Time.unscaledTime+.28f;
                session.Do(new FarmCommand{Action=Verb.Rail});
                return "";
            }
            const string grab="F   Зацепиться за поезд";
            var point=tr.position+tr.forward*5.4f;
            var cmd=new FarmCommand{Point=point,Tool=selected};
            bool hit=Physics.Raycast(tr.position,tr.forward,out var r,5.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            if(hit){
                cmd.Point=r.point;cmd.Target=art.Target(r.collider);
                int landmark=level.Landmark(r.collider);
                if(landmark!=0)cmd.Target=landmark;
                if(cmd.Target==0&&r.collider.name!="Ground")hit=false;
            }
            int bench=level.Bench(r.collider);
            if(bench!=0)return BenchAim(w,p,bench,r.point.x,k,m);
            var pen=level.Pen(r.collider);
            if(pen!=MountKind.Car){
                art.HidePreview();
                string species=pen==MountKind.Spark?"Искра":"Китолёт";
                if(!Farm.Tamed(w,pen))return species+"   ·   B   Приручить улов";
                if(Farm.AtHome(w,pen)==0)return "Все в полёте   ·   B   Загоны";
                if(k.eKey.wasPressedThisFrame||m.rightButton.wasPressedThisFrame)Companion(pen,false);
                return "E   Оседлать   ·   "+species;
            }
            int slot=fleet.Bay(r.collider);
            if(slot==0&&(k.fKey.wasPressedThisFrame||k.qKey.wasPressedThisFrame))slot=NearbyCar(w,p);
            if(slot!=0)return CarAim(w,p,slot,k,m);
            var b=Farm.FindBeast(w,cmd.Target);
            if(m.leftButton.isPressed&&attackLock<=0&&p.AttackCd<=0){
                var atk=cmd;atk.Action=Verb.Attack;
                if(b==null||b.Kind!=BeastKind.Leviathan)atk.Point=point;
                Perform(atk);attackLock=.34f;
            }
            if(!hit||b!=null)art.HidePreview();
            if(!hit)return rail?grab:"";
            if(b!=null)return $"ЛКМ   {Farm.Name(b.Kind)}   {b.Hp}/{b.MaxHp}";
            var s=Farm.FindSite(w,cmd.Target);
            if(s==null){
                var tile=Farm.Snap(cmd.Point);
                foreach(var item in w.Sites)
                    if((item.Pos-tile).sqrMagnitude<.01f){s=item;cmd.Target=item.Id;break;}
            }
            if(s?.Kind==SiteKind.Workbench){art.HidePreview();return TableHint(w,p,s);}
            bool valid=Farm.Preview(w,p.Id,cmd);
            if(s==null&&(Farm.Snap(cmd.Point)-p.Pos).sqrMagnitude<20)art.Preview(cmd,valid);
            else art.HidePreview();
            string hint=s==null&&!valid&&cmd.Tool<Tool.Sprinkler?"":(valid?"E   /   ":"")+Farm.Hint(w,p.Id,cmd);
            if(k.eKey.wasPressedThisFrame||m.rightButton.wasPressedThisFrame)
                {if(s?.Kind==SiteKind.Well)session.Do(cmd);else Perform(cmd);}
            else if(k.rKey.wasPressedThisFrame&&s!=null){cmd.Action=Verb.Remove;Perform(cmd);}
            return rail?(hint.Length==0?grab:hint+"     "+grab):hint;
        }
    }
}
