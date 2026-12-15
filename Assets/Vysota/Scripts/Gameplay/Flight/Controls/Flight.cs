using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class FlightController : IInteractionMode
    {
        readonly FarmClient client;
        ControlContext IInteractionMode.Context => ControlContext.Vehicle;
        bool IInteractionMode.Inventory => true;
        void IInteractionMode.Enter(FarmClient client,Worker p) => FlightState(p);
        void IInteractionMode.Sync(FarmClient client,Worker p) => FlightState(p);
        void IInteractionMode.Input(FarmClient client,Worker p,float dt,bool play) => Fly(p,dt,play);
        void IInteractionMode.Draw(FarmClient client,Worker p) { client.visual.Chase(p,AirSpeed,bank,fleet.Motor(p.Car),roadLook,p.Car>0&&client.Play.World.Tractor.TowCar==p.Car); }
        string IInteractionMode.Hint(FarmClient client,Worker p) => client.RescueControls.ContextAction(client.Play.World,p);
        void IInteractionMode.Exit(FarmClient client,Worker p) { if(p!=null)FlightState(p); }
        internal FlightController(FarmClient client)
        {
            this.client=client;
            client.Interactions.Register(Access.Flying,this);
        }

        internal SkyFleet fleet;
        internal Vector3 velocity;
        internal bool airborne,reelHeld,wasPassenger;
        internal float bank,flightHint,flightLock,steer,roadLook,roadSpeed;
        bool driving;
        int previousHook,catches;
        bool biting;
        public int FocusFish{get;internal set;}
        public float AirSpeed=>client.session?.Me?.Passenger==true?fleet.Speed(client.session.Me.Car):velocity.magnitude;
        public bool ShowFlightKeys=>flightHint>Time.unscaledTime;
        internal void FlightState(Worker p)
        {
            if(airborne!=p.Flying){
                airborne=p.Flying;velocity=Vector3.zero;bank=client.walk=client.swing=0;
                steer=roadLook=roadSpeed=0;driving=false;
                client.art.HidePreview();
                if(airborne){
                    client.body.enabled=false;
                    flightHint=Time.unscaledTime+8;
                    client.visual.Impulse(.58f);
                }else{
                    client.visual.Impulse(.68f);
                }
                flightLock=Time.unscaledTime+.35f;
                previousHook=0;reelHeld=biting=false;FocusFish=0;catches=p.Landed;
                client.uiRefresh=0;
            }
            if(wasPassenger!=p.Passenger){
                wasPassenger=p.Passenger;velocity=Vector3.zero;
                if(airborne&&!wasPassenger)flightHint=Time.unscaledTime+8;
            }
            if(!p.Flying)return;
            if(p.Hook!=0&&p.Bite<=0&&!biting){client.visual.Impulse(.39f);client.sound.Bite();}
            if(previousHook!=0&&p.Hook==0){
                if(catches!=p.Landed){client.visual.Impulse(.67f);client.sound.Catch();}
                else if(client.session.World.Phase==Phase.Night)client.ui.Toast(Loc.Get("Flight.FreeLine"),1.55f);
                reelHeld=false;
            }
            previousHook=p.Hook;catches=p.Landed;
            biting=p.Hook!=0&&p.Bite<=0;
        }
        // A kinematic bicycle on the ground. Steering changes heading only
        // while rolling and reverses naturally when backing up.
        void Drive(Worker p,bool active,Vector2 look,float dt)
        {
            var car=fleet.Vehicle(p.Car);
            if(!driving){
                roadSpeed=Clamp(Vector3.Dot(velocity,Quaternion.Euler(0,p.Yaw,0)*Vector3.forward),-5,12);
                driving=true;
            }
            Vector2 move=active?client.Inputs.Vector(Control.Move):Vector2.zero;
            bool brake=active&&client.Inputs.Held(Control.Descend);
            float pedal=move.y*(move.y<0?GameRules.Current.Transport.CarReverse:
                client.Inputs.Held(Control.Sprint)?GameRules.Current.Transport.CarBoostSpeed:GameRules.Current.Transport.CarSpeed);
            if(brake||!active)pedal=0;
            float accel=brake||!active?GameRules.Current.Transport.BrakeDeceleration:pedal*roadSpeed<0?GameRules.Current.Transport.ReverseAcceleration:pedal==0?GameRules.Current.Transport.CoastDeceleration:GameRules.Current.Transport.Acceleration;
            roadSpeed=MoveTowards(roadSpeed,pedal,dt*accel);
            steer=MoveTowards(steer,move.x*Lerp(GameRules.Current.Transport.CarParkedSteer,GameRules.Current.Transport.CarFastSteer,Clamp01(Abs(roadSpeed)/GameRules.Current.Transport.SteeringSpeed)),dt*GameRules.Current.Transport.SteeringRate);
            if(client.visual.OnboardView)
            {
                client.visual.LookAround(look,dt,Abs(roadSpeed)>.5f);
                roadLook=0;
            }
            else
            {
                roadLook=DeltaAngle(0,roadLook+look.x);
                if(Abs(look.x)<.005f&&Abs(roadSpeed)>.5f)roadLook=LerpAngle(roadLook,0,1-Exp(-dt*3));
                p.Pitch=Clamp(p.Pitch-look.y,-6,52);
            }
            bank=Lerp(bank,-steer*roadSpeed*.013f,1-Exp(-dt*6));
            float distance=roadSpeed*dt;
            int n=Max(1,CeilToInt(Abs(distance)/GameRules.Current.Transport.CarStepDistance));
            for(int i=0;i<n&&Abs(roadSpeed)>.001f;i++){
                float travel=distance/n;
                float yaw=travel*Tan(steer*Deg2Rad)*Rad2Deg/GameRules.Current.Transport.Wheelbase;
                var dir=Quaternion.Euler(0,p.Yaw+yaw*.5f,0)*Vector3.forward;
                var next=p.Pos+dir*travel;
                next.y=0;
                if(IslandPlots.IslandAt(next)<0||!FlightSpace.Road(client.session.World,next,p.Yaw+yaw,car)){
                    if(Abs(roadSpeed)>2.3f)client.visual.Impulse(Min(.86f,Abs(roadSpeed)*.064f));
                    roadSpeed=0;break;
                }
                p.Pos=next;p.Yaw=Repeat(p.Yaw+yaw,360);
            }
            velocity=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*roadSpeed;
        }
        internal void Fly(Worker p,float dt,bool play)
        {
            bool active=play;
            if(!client.ui.Blocked||client.Mode!=Net.Mode.Solo){
                Vector2 look=active?client.LookDelta(190,dt):Vector2.zero;
                if(p.Car>0&&!p.Passenger&&CrewActions.Grounded(client.session.World,p)&&p.Pos.y<=.001f&&!(active&&client.Inputs.Held(Control.Jump))){
                    Drive(p,active,look,dt);
                }else{
                    driving=false;steer=0;
                    roadLook=MoveTowardsAngle(roadLook,0,dt*185);
                    float turn=p.Ride==MountKind.Spark?GameRules.Current.Transport.SparkTurn:p.Ride==MountKind.Whale?GameRules.Current.Transport.WhaleTurn:1;
                    if(p.Passenger&&client.visual.OnboardView)
                    {
                        // The seat follows the car. Turning the passenger's head never turns the vehicle.
                        client.visual.LookAround(look,dt,false);
                    }
                    else
                    {
                        p.Yaw=Repeat(p.Yaw+look.x*turn,360);
                        if(client.visual.OnboardView)client.visual.LookAround(look,dt,true,true);
                        else p.Pitch=Clamp(p.Pitch-look.y,-18,53);
                    }
                    // A gentle pan follows the fish while the player is winding. Mouse input wins.
                    if(active&&p.Hook!=0&&look.sqrMagnitude<.0001f){
                        Vector3 aim=SkyFishing.FishAt(client.session.World,p.Hook)-p.Pos;
                        float yaw=Atan2(aim.x,aim.z)*Rad2Deg;
                        float pitch=Atan2(2-aim.y,new Vector2(aim.x,aim.z).magnitude)*Rad2Deg;
                        p.Yaw=Repeat(MoveTowardsAngle(p.Yaw,yaw,dt*18),360);
                        p.Pitch=MoveTowards(p.Pitch,Clamp(pitch,-15,45),dt*9);
                    }
                    float x=0,z=0,y=0;
                    if(active&&!p.Passenger){
                        Vector2 move=client.Inputs.Vector(Control.Move);
                        x=move.x;
                        z=move.y;
                        y=(client.Inputs.Held(Control.Jump)?1:0)-(client.Inputs.Held(Control.Descend)?1:0);
                    }
                    bank=Lerp(bank,Clamp(-x*10-look.x*2.3f,-15,15),1-Exp(-6*dt));
                    bool fast=active&&client.Inputs.Held(Control.Sprint);
                    float cruise=p.Ride switch{
                        MountKind.Spark=>fast?GameRules.Current.Transport.SparkBoostSpeed:GameRules.Current.Transport.SparkCruiseSpeed,MountKind.Whale=>fast?GameRules.Current.Transport.WhaleBoostSpeed:GameRules.Current.Transport.WhaleCruiseSpeed,_=>p.Hook!=0?GameRules.Current.Transport.FishingCruiseSpeed:fast?GameRules.Current.Transport.AircraftBoostSpeed:GameRules.Current.Transport.AircraftCruiseSpeed
                    };
                    if(!fast&&client.session.World.Fishery.For(p.Id) is Brood school)
                        cruise=Min(cruise,SchoolFlight.Pace(school)*.94f);
                    var wanted=Quaternion.Euler(0,p.Yaw,0)*Vector3.ClampMagnitude(new Vector3(x,y*GameRules.Current.Transport.VerticalThrottle,z),1)*cruise;
                    velocity=Vector3.MoveTowards(velocity,wanted,dt*(p.Ride==MountKind.Whale?GameRules.Current.Transport.WhaleAcceleration:p.Ride==MountKind.Spark?GameRules.Current.Transport.SparkAcceleration:GameRules.Current.Transport.AircraftAcceleration));
                    if(!p.Passenger){
                        bool wasHigh=p.Pos.y>.08f;
                        FlightSpace.Move(client.session.World,p,fleet.Vehicle(p.Car),ref velocity,dt);
                        if(p.Car>0&&client.session.World.Tractor.TowCar==p.Car&&p.Pos.y<0){p.Pos=new UnityEngine.Vector3(p.Pos.x,0,p.Pos.z);velocity.y=0;}
                        if(wasHigh&&CrewActions.Grounded(client.session.World,p)){client.visual.Impulse(.31f);client.uiRefresh=0;}
                    }
                }
            }
            if(p.AtWheel)
            {
                p.SteeringAngle=driving?steer:-bank*2;
                if(active&&client.Inputs.Pressed(Control.Horn))client.session.Rpc.Honk();
            }
            bool winding=active&&p.Hook!=0&&client.Inputs.Held(Control.Primary);
            if(winding!=reelHeld){
                reelHeld=winding;
                if(p.Hook!=0)client.session.Rpc.Reel(winding);
            }
        }
        internal string AirAim(WorldState w,Worker p)
        {
            FocusFish=0;

            bool ready=Time.unscaledTime>=flightLock;
            if(ready&&CrewActions.Grounded(client.session.World,p)&&client.Inputs.Pressed(Control.Interact)){SwitchDrive();return "";}
            if(p.Hook==0&&CrewActions.Grounded(client.session.World,p))return p.Passenger&&CrewActions.Driver(w,p.Car)==null?Loc.Get("Flight.WaitDriver"):SkyFishing.Riding(p)?client.Binding(Control.Jump)+Loc.Get("Flight.TakeOff"):"";
            if(w.Fishery.For(p.Id)!=null)
            {
                if(client.Inputs.Pressed(Control.Secondary))client.ui.Office.Open(OfficeTab.Fish,w.Fishery.For(p.Id).Facility);
                return Loc.Format("Coop.GuideLight",client.Binding(Control.Sprint),client.Binding(Control.Office));
            }
            if(p.Hook==0&&p.Pos.y<0)return Loc.Get("Flight.BelowIsland");
            if(w.Phase!=Phase.Night)return ShowFlightKeys?Loc.Get("Fishing.AtNight"):"";
            if(p.Hook!=0){
                if(client.Inputs.Pressed(Control.Secondary)){
                    client.session.Rpc.Cancel();return "";
                }
                if(p.Bite>0)return Loc.Get("Fishing.WaitBite");
                if(p.Tension>.73f)return Loc.Get("Fishing.Release")+client.Binding(Control.Primary)+"!";
                return p.Reeling?Loc.Get("Fishing.Pull"):Loc.Get("Fishing.Bite")+client.Binding(Control.Primary);
            }
            float best=.275f;
            for(int i=1;i<=SkyFishing.SchoolSize;i++){
                if(!SkyFishing.InSky(w,i)||CarHorn.Fleeing(w,i)||SkyFishing.Angler(w,i)!=null)continue;
                var at=SkyFishing.FishAt(w,i);
                if((at-p.Pos).sqrMagnitude>41*41)continue;
                var v=client.cam.WorldToViewportPoint(at);
                if(v.z<3||v.x<.06f||v.x>.94f||v.y<.16f||v.y>.93f)continue;
                float cost=new Vector2((v.x-.5f)*client.cam.aspect,v.y-.5f).magnitude-(SkyFishing.Giant(i)?.065f:0);
                if(cost<best){best=cost;FocusFish=i;}
            }
            if(FocusFish==0)return Loc.Get("Fishing.Aim");
            if(ready&&client.Inputs.Pressed(Control.Primary)){
                client.session.Rpc.Cast(FocusFish);
                client.sound.Cast();client.visual.Impulse(.26f);flightLock=Time.unscaledTime+.17f;
            }
            return client.Binding(Control.Primary)+Loc.Get("Fishing.Cast")+SkyFishing.Species(FocusFish);
        }
        void SwitchDrive()
        {
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.45f;
            var p=client.session.Me;
            if(!CrewActions.Grounded(client.session.World,p)||IslandPlots.IslandAt(p.Pos)<0){
                client.ui.Toast(p.Passenger?Loc.Get("Flight.ExitAfterLanding"):p.Pos.y<0||!CrewActions.FlatGround(client.session.World,p.Pos)?
                    Loc.Get("Flight.AboveField"):Loc.Get("Flight.LandToExit")+client.Binding(Control.Descend),1.8f);
                return;
            }
            float yaw=fleet.Vehicle(p.Car)?.eulerAngles.y??p.Yaw;
            if(!FlightSpace.Dismount(client.session.World,p,yaw,out var at)){client.ui.Toast(Loc.Get("Flight.ExitBlocked"));return;}
            client.session.Rpc.Flight(0, at);
        }
        public void Companion(MountKind kind,bool train)
        {
            if(kind==MountKind.Car){client.ui.Toast(Loc.Get("Flight.TameCatch"));return;}
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.28f;
            client.session.Do(train?Requests.Tame((int)kind):Requests.Mount((int)kind));
            client.uiRefresh=0;
            if(!train&&client.ui.Blocked)client.Resume();
        }
        public void Sell()
        {
            client.session.Rpc.Sell();client.uiRefresh=0;
        }
    }
}
