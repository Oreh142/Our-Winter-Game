using UnityEngine;
using Vysota.Net;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmClient
    {
        public void Tick()
        {
            if(closing)return;
            float dt=Min(Time.deltaTime,.12f);
            if(!wheelOpen&&Inputs.Pressed(Control.Pause)&&!Interactions.CapturesPause)ui.Back();
            Inputs.SetMenuPointer(ui.Blocked);
            ui.UpdatePointer();
            if(session!=null&&!(Mode==Mode.Solo&&ui.PausesSolo))session.Tick(dt);
            if(session?.Failure!=null){
                var msg=session.Failure;
                if(!session.Host && loaded==null)StopJoin(msg);
                else {End(false);ui.Toast(msg);}
                return;
            }
            if(session!=null&&loaded==null&&session.Me!=null)Ready();
            if(loaded==null){
                Inputs.SetContext(ControlContext.UI);
                visual.Title();visual.Seasons(backdrop,null,dt);level.Tick(backdrop,0,true,true);
                art.Tick(backdrop,0,0,0);
                Trees.Grove(backdrop,dt,art);
                sound.Motor(false,0,false);sound.Tick(null,null,0);
                return;
            }
            var w=session.World;var p=session.Me;
            if(p==null){Inputs.SetContext(ControlContext.UI);return;}
            if(w.NoticeId!=notice){notice=w.NoticeId;ui.Toast(w.Notice,4.2f);}
            if(RescueControls.lastRank>=0&&RescueControls.lastRank!=w.Career.Level)ui.Toast(Loc.Get("Crew.LevelUp")+w.Career.Level+Loc.Get("Crew.SkillsMenu"),4);
            RescueControls.lastRank=w.Career.Level;
            UpdateVoice(p);
            Interactions.Sync(w,p);
            RescueControls.GuideState(p);
            SyncInputContext(p);
            bool choosing=EmoteInput(w,p,!ui.Blocked&&Time.unscaledTime>suppressInput,hp>p.Hp);
            if(!choosing)WorksControls.Input(w,p,hp>p.Hp);
            if(hp>p.Hp)visual.Hit();
            hp=p.Hp;
            if(wasDead&&hp>0)Teleport(p);
            wasDead=hp<=0;
            if(!choosing&&p.Hp>0&&(Interactions.Mode?.Inventory??true)&&!RescueLines.Guided(p)&&Inputs.Pressed(Control.Inventory))ui.HudScreen.ToggleCraft();
            SyncInputContext(p);
            bool play=!ui.Blocked&&p.Hp>0&&Time.unscaledTime>suppressInput;
            visual.UpdateVehicleView(p,play&&Inputs.Pressed(Control.ChangeView));
            if(p.Hp<=0)art.HideHands=false;
            ui.HudScreen.SetVisible(!p.OnBus&&!art.HideHands&&p.FallTime<=0&&!Interactions.CapturesPause);
            bool acting=choosing||CrewEmotes.Playing(p);
            Interactions.BeginFrame(play&&!acting,p);
            if(RescueControls.guided)RescueControls.GuideInput(p,play);
            else if(Interactions.Mode!=null)Interactions.Mode.Input(this,p,dt,play);
            else if(play&&Inputs!=null)Move(p,dt,choosing);
            else {walk=0;stride=Vector3.zero;}
            var bag=p.Pack;
            if(lastSlot!=bag.ActiveSlot||lastItem!=bag.Held.Id)
            {
                Interactions.Cancel();
                lastSlot=bag.ActiveSlot;lastItem=bag.Held.Id;
                swing=0;uiRefresh=0;
                art.CancelGrip();
                ui.HudScreen.Pulse(lastSlot);
            }
            if(swing>0){swing+=dt*(art.Pouring?1.31f:w.Incursion>0?2.85f:2.10f);if(swing>=1)swing=0;}
            attackLock-=dt;
            visual.Light(w.Time,false,w.Incursion>0||TrainIncursions.Incoming(w));
            visual.Seasons(w,p,Mode==Mode.Solo&&ui.PausesSolo?0:dt);
            visual.Impacts(w,p);
            float elapsed=Mode==Mode.Solo&&ui.PausesSolo?0:dt;
            CrewActions.SyncCars(w,session.Host);
            level.Tick(w,elapsed,session.Host);
            FlightControls.fleet.Tick(w,p,elapsed,FlightControls.bank,FlightControls.velocity.magnitude);
            Interactions.AfterInput(w,p);
            TractorControls.TractorView(w,p,elapsed);
            bool onFoot=!RescueControls.guided&&Interactions.Mode==null;
            if(RescueControls.guided)RescueControls.GuideView(p);
            else Interactions.Mode?.Draw(this,p);
            art.Tick(w,session.LocalId,walk,swing);
            Trees.Grove(w,elapsed,art);
            // The photo and the save see the same, freshly drawn sites and vehicles.
            if(session.Host&&(autoSave-=dt)<=0){Save(true);autoSave=25;}
            // Forestry resolves its own action phase in Grove. Aim with the pose drawn this frame.
            if(onFoot)
            {
                if(CrewEmotes.Playing(p))visual.EmoteCamera(p,body,walk);
                else visual.Eye(p,walk,art.GripView);
            }
            Trees.HideSprout();
            sound.Tick(w,p,walk);
            sound.Motor(p.Tractor||p.Flying&&!SkyFishing.Riding(p),p.Tractor?TractorControls.TractorSpeed:FlightControls.AirSpeed,p.Reeling);
            string hint=play&&!acting?(Interactions.Mode?.Hint(this,p)??RescueControls.ContextAction(w,p)):"";
            WorksControls.FinishFrame();
            ui.HudScreen.HoldProgress(Interactions.Progress);
            art.ApplyGrip();
            if(!play||acting||art.HideHands)art.HidePreview();
            uiRefresh-=dt;
            if(uiRefresh<=0){uiRefresh=.073f;ui.HudScreen.Refresh(w,p,hint);}
            ui.Office.Tick();
            ui.PackScreen.PackTick();ui.NavigationScreen.LedgerTick(w,p);ui.HatcheryScreen.HatcheryTick(w);ui.TuningScreen.TuningTick(w);ui.WorkshopScreen.WorkshopTick(w);
            ui.HudScreen.Animate(w,p);
            SyncInputContext(p);
        }
        void SyncInputContext(Worker p)
        {
            var context = ui.Blocked || p.Hp <= 0 ? ControlContext.UI :
                RescueControls.guided ? ControlContext.Vehicle : Interactions.Mode?.Context??ControlContext.Character;
            Inputs.SetContext(context);
            Inputs.SetMenuPointer(ui.Blocked);
        }
        void Move(Worker p,float dt,bool choosing)
        {
            Vector2 delta=choosing?Vector2.zero:LookDelta(315,dt);
            p.Yaw=Repeat(p.Yaw+delta.x,360);
            p.Pitch=Clamp(p.Pitch-delta.y,-83,82);
            Vector2 move=Inputs.Vector(Control.Move);
            Vector3 dir=new Vector3(move.x,0,move.y);
            bool action=session.World.Incursion>0||TrainIncursions.Incoming(session.World);
            float speed=Inputs.Held(Control.Sprint)?(action?GameRules.Current.Workers.RunCombat:GameRules.Current.Workers.Run):(action?GameRules.Current.Workers.WalkCombat:GameRules.Current.Workers.Walk);
            dir=Quaternion.Euler(0,p.Yaw,0)*Vector3.ClampMagnitude(dir,1)*speed;
            if(body.isGrounded)fall=-2;
            if(Inputs.Pressed(Control.Jump)&&body.isGrounded){fall=GameRules.Current.Workers.JumpSpeed;visual.Impulse(.21f);}
            fall=Max(-GameRules.Current.Workers.FallCap,fall-GameRules.Current.Workers.Gravity*dt);
            var old=body.transform.position;
            stride=Vector3.MoveTowards(stride,dir,dt*(action?44:dir.sqrMagnitude<.1f?26:17));
            body.Move((stride+Vector3.up*fall)*dt+VacuumCombat.Pull(session.World,p,dt));
            if(body.isGrounded&&fall< -4.6f)visual.Impulse(Min(.92f,-fall*.084f));
            var pos=body.transform.position;
            if(IslandPlots.IslandAt(pos)<0||pos.y< -1){
                p.Pos=pos.y< -1?new Vector3(0,0,-4):old;
                Teleport(p);
            }else p.Pos=pos;
            walk=MoveTowards(walk,stride.magnitude/6,dt*7);
            if(choosing)return;
            int key=Inputs.BeltKey();
            if(key>=0){SelectCell(key);return;}
            float wheel=Inputs.Vector(Control.Scroll).y;
            int step=(Inputs.Pressed(Control.NextSlot)?1:0)-(Inputs.Pressed(Control.PreviousSlot)?1:0);
            if(step==0&&Abs(wheel)>.01f)step=wheel>0?-1:1;
            if(step!=0)
            {
                // Wheel ticks can be faster than the guest receives authoritative snapshots.
                int current=Time.unscaledTime<scrollUntil?scrollSlot:p.Pack.ActiveSlot;
                SelectCell((current+Inventory.Hotbar+step)%Inventory.Hotbar);
            }
        }
    }
}
