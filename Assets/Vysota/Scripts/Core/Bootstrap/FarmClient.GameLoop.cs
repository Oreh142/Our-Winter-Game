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
            if(Inputs.Pressed(Control.Pause)&&(session?.Me?.WellId??0)==0)ui.Back();
            Inputs.SetMenuPointer(ui.Blocked);
            ui.UpdatePointer();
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
            if(RescueControls.lastRank>=0&&RescueControls.lastRank!=w.Career.Level)ui.Toast("Бригада   •   Уровень "+w.Career.Level+"    ·    Навыки в меню паузы",4);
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
            if(p.Hp>0&&p.WellId==0&&p.RailSeat==0&&!RescueLines.Guided(p)&&Inputs.Pressed(Control.Inventory))ui.HudScreen.ToggleCraft();
            SyncInputContext(p);
            bool play=!ui.Blocked&&p.Hp>0&&Time.unscaledTime>suppressInput;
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
            CrewActions.SyncCars(w,session.Host);
            level.PumpWells(w,elapsed);
            level.Pens(w,elapsed);
            level.Tick(w.Time,w.Dispatch,w.Orders,elapsed,session.Host,TrainIncursions.Incoming(w)||w.Incursion>0);
            FlightControls.fleet.Tick(w,p,elapsed,FlightControls.bank,FlightControls.velocity.magnitude,FlightControls.steer);
            TrainControls.RailView(w,p);
            TractorControls.TractorView(w,p,elapsed);
            bool onFoot=false;
            if(p.RailSeat==0&&!p.Tractor&&p.WellId==0){
                if(RescueControls.guided)RescueControls.GuideView(p);
                else if(p.Seat!=0)visual.Portrait((p.Seat+1)/2,CrewControls.photoYaw,CrewControls.photoPitch,CrewControls.photoDistance);
                else if(p.Flying)visual.Chase(p,FlightControls.AirSpeed,FlightControls.bank,FlightControls.fleet.Vehicle(p.Car),FlightControls.roadLook,p.Car>0&&w.Tractor.TowCar==p.Car);
                else onFoot=true;
            }
            sound.Train(level.TrainPosition,level.Rail.Speed,p,w);
            art.Tick(w,session.LocalId,walk,swing);
            level.Grove(w,elapsed,art);
            // Forestry resolves its own action phase in Grove. Aim with the pose drawn this frame.
            if(onFoot)visual.Eye(p,walk,art.GripView);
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
            if(play&&p.Seat!=0&&Inputs.Pressed(Control.Primary))CrewControls.Photograph();
            SyncInputContext(p);
        }
        void SyncInputContext(Worker p)
        {
            var context = ui.Blocked || p.Hp <= 0 || p.WellId != 0 ? ControlContext.UI :
                RescueLines.Guided(p) || p.Tractor || p.RailSeat != 0 || p.Flying ? ControlContext.Vehicle :
                ControlContext.Character;
            Inputs.SetContext(context);
            Inputs.SetMenuPointer(ui.Blocked);
        }
        void Move(Worker p,float dt)
        {
            Vector2 delta=LookDelta(315,dt);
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
            body.Move((stride+Vector3.up*fall)*dt);
            if(body.isGrounded&&fall< -4.6f)visual.Impulse(Min(.92f,-fall*.084f));
            var pos=body.transform.position;
            if(IslandPlots.IslandAt(pos)<0||pos.y< -1){
                p.Pos=pos.y< -1?new Vector3(0,0,-4):old;
                Teleport(p);
            }else p.Pos=pos;
            walk=MoveTowards(walk,stride.magnitude/6,dt*7);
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
