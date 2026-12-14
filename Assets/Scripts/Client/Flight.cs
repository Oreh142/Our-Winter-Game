using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class FlightController
    {
        readonly FarmClient client;
        internal FlightController(FarmClient client) => this.client = client;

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
                    client.Teleport(p);client.visual.Impulse(.68f);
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
                else if(client.session.World.Phase==Phase.Night)client.ui.Toast("Леска свободна. Можно забросить снова",1.55f);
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
            int throttle=active?(client.Inputs.Held(Control.Forward)?1:0)-(client.Inputs.Held(Control.Back)?1:0):0;
            int turn=active?(client.Inputs.Held(Control.Right)?1:0)-(client.Inputs.Held(Control.Left)?1:0):0;
            bool brake=active&&client.Inputs.Held(Control.Descend);
            float pedal=throttle>0?(client.Inputs.Held(Control.Sprint)?GameRules.Current.Transport.CarBoostSpeed:GameRules.Current.Transport.CarSpeed):throttle<0?-GameRules.Current.Transport.CarReverse:0;
            if(brake||!active)pedal=0;
            float accel=brake||!active?GameRules.Current.Transport.BrakeDeceleration:pedal*roadSpeed<0?GameRules.Current.Transport.ReverseAcceleration:pedal==0?GameRules.Current.Transport.CoastDeceleration:GameRules.Current.Transport.Acceleration;
            roadSpeed=MoveTowards(roadSpeed,pedal,dt*accel);
            steer=MoveTowards(steer,turn*Lerp(GameRules.Current.Transport.CarParkedSteer,GameRules.Current.Transport.CarFastSteer,Clamp01(Abs(roadSpeed)/GameRules.Current.Transport.SteeringSpeed)),dt*GameRules.Current.Transport.SteeringRate);
            roadLook=DeltaAngle(0,roadLook+look.x);
            if(Abs(look.x)<.005f&&Abs(roadSpeed)>.5f)roadLook=LerpAngle(roadLook,0,1-Exp(-dt*3));
            p.Pitch=Clamp(p.Pitch-look.y,-6,52);
            bank=Lerp(bank,-steer*roadSpeed*.013f,1-Exp(-dt*6));
            float distance=roadSpeed*dt;
            int n=Max(1,CeilToInt(Abs(distance)/GameRules.Current.Transport.CarStepDistance));
            for(int i=0;i<n&&Abs(roadSpeed)>.001f;i++){
                float travel=distance/n;
                float yaw=travel*Tan(steer*Deg2Rad)*Rad2Deg/GameRules.Current.Transport.Wheelbase;
                var dir=Quaternion.Euler(0,p.Yaw+yaw*.5f,0)*Vector3.forward;
                var next=p.Pos+dir*travel;
                next.y=0;
                if(!IslandPlots.Owned(client.session.World,IslandPlots.IslandAt(next))||!FlightSpace.Road(next,p.Yaw+yaw,car)){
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
                Vector2 look=active&&Application.isFocused?Vector2.ClampMagnitude(client.Inputs.Vector(Control.Look),190)*client.Sensitivity:Vector2.zero;
                if(p.Car>0&&!p.Passenger&&CrewActions.Grounded(p)&&p.Pos.y<=.001f&&!(active&&client.Inputs.Held(Control.Jump))){
                    Drive(p,active,look,dt);
                }else{
                    driving=false;steer=0;
                    roadLook=MoveTowardsAngle(roadLook,0,dt*185);
                    float turn=p.Ride==MountKind.Spark?GameRules.Current.Transport.SparkTurn:p.Ride==MountKind.Whale?GameRules.Current.Transport.WhaleTurn:1;
                    p.Yaw=Repeat(p.Yaw+look.x*turn,360);p.Pitch=Clamp(p.Pitch-look.y,-18,53);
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
                        x=(client.Inputs.Held(Control.Right)?1:0)-(client.Inputs.Held(Control.Left)?1:0);
                        z=(client.Inputs.Held(Control.Forward)?1:0)-(client.Inputs.Held(Control.Back)?1:0);
                        y=(client.Inputs.Held(Control.Jump)?1:0)-(client.Inputs.Held(Control.Descend)?1:0);
                    }
                    bank=Lerp(bank,Clamp(-x*10-look.x*2.3f,-15,15),1-Exp(-6*dt));
                    bool fast=active&&client.Inputs.Held(Control.Sprint);
                    float cruise=p.Ride switch{
                        MountKind.Spark=>fast?GameRules.Current.Transport.SparkBoostSpeed:GameRules.Current.Transport.SparkCruiseSpeed,MountKind.Whale=>fast?GameRules.Current.Transport.WhaleBoostSpeed:GameRules.Current.Transport.WhaleCruiseSpeed,_=>p.Hook!=0?GameRules.Current.Transport.FishingCruiseSpeed:fast?GameRules.Current.Transport.AircraftBoostSpeed:GameRules.Current.Transport.AircraftCruiseSpeed
                    };
                    var wanted=Quaternion.Euler(0,p.Yaw,0)*Vector3.ClampMagnitude(new Vector3(x,y*GameRules.Current.Transport.VerticalThrottle,z),1)*cruise;
                    velocity=Vector3.MoveTowards(velocity,wanted,dt*(p.Ride==MountKind.Whale?GameRules.Current.Transport.WhaleAcceleration:p.Ride==MountKind.Spark?GameRules.Current.Transport.SparkAcceleration:GameRules.Current.Transport.AircraftAcceleration));
                    if(!p.Passenger){
                        bool wasHigh=p.Pos.y>.08f;
                        FlightSpace.Move(client.session.World,p,fleet.Vehicle(p.Car),ref velocity,dt);
                        if(p.Car>0&&client.session.World.Tractor.TowCar==p.Car&&p.Pos.y<0){p.Pos.y=0;velocity.y=0;}
                        if(wasHigh&&CrewActions.Grounded(p)){client.visual.Impulse(.31f);client.uiRefresh=0;}
                    }
                }
            }
            bool winding=active&&p.Hook!=0&&client.Inputs.Held(Control.Primary);
            if(winding!=reelHeld){
                reelHeld=winding;
                if(p.Hook!=0)client.session.Do(new FarmCommand{Action=Verb.Reel,Target=winding?1:0});
            }
        }
        internal string AirAim(WorldState w,Worker p)
        {
            FocusFish=0;

            bool ready=Time.unscaledTime>=flightLock;
            if(ready&&(client.Inputs.Pressed(Control.Board)||(SkyFishing.Riding(p)&&client.Inputs.Pressed(Control.Companion)))){SwitchDrive();return "";}
            if(p.Hook==0&&CrewActions.Grounded(p))return p.Passenger&&CrewActions.Driver(w,p.Car)==null?"Ожидание водителя":SkyFishing.Riding(p)?"Пробел   Взлететь":"";
            if(p.Hook==0&&p.Pos.y<0)return "Под островом   ·   Набирайте высоту за краем";
            if(w.Phase!=Phase.Night)return ShowFlightKeys?"Рыба выходит ночью":"";
            if(p.Hook!=0){
                if(client.Inputs.Pressed(Control.Secondary)){
                    client.session.Do(new FarmCommand{Action=Verb.Cancel});return "";
                }
                if(p.Bite>0)return "Ждите поклёвки";
                if(p.Tension>.73f)return "Отпустите ЛКМ!";
                return p.Reeling?"Тяните":"Клюёт!   Зажмите ЛКМ";
            }
            float best=.275f;
            for(int i=1;i<=SkyFishing.SchoolSize;i++){
                if(!SkyFishing.InSky(w,i)||SkyFishing.Angler(w,i)!=null)continue;
                var at=SkyFishing.FishAt(w,i);
                if((at-p.Pos).sqrMagnitude>41*41)continue;
                var v=client.cam.WorldToViewportPoint(at);
                if(v.z<3||v.x<.06f||v.x>.94f||v.y<.16f||v.y>.93f)continue;
                float cost=new Vector2((v.x-.5f)*client.cam.aspect,v.y-.5f).magnitude-(SkyFishing.Giant(i)?.065f:0);
                if(cost<best){best=cost;FocusFish=i;}
            }
            if(FocusFish==0)return "Наведите на рыбу";
            if(ready&&client.Inputs.Pressed(Control.Primary)){
                client.session.Do(new FarmCommand{Action=Verb.Cast,Target=FocusFish});
                client.sound.Cast();client.visual.Impulse(.26f);flightLock=Time.unscaledTime+.17f;
            }
            return "ЛКМ   Забросить   ·   "+SkyFishing.Species(FocusFish);
        }
        void SwitchDrive()
        {
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.45f;
            var p=client.session.Me;
            if(!CrewActions.Grounded(p)||!IslandPlots.Owned(client.session.World,IslandPlots.IslandAt(p.Pos))){
                client.ui.Toast(p.Passenger?"Выход после посадки":p.Pos.y<0||!CrewActions.FlatGround(p.Pos)?
                    "Вернитесь над полем и опуститесь на землю":"Для выхода приземлитесь   ·   Левый Ctrl",1.8f);
                return;
            }
            float yaw=fleet.Vehicle(p.Car)?.eulerAngles.y??p.Yaw;
            if(!FlightSpace.Dismount(p,yaw,out var at)){client.ui.Toast("Мало места для выхода");return;}
            client.session.Do(new FarmCommand{Action=Verb.Flight,Point=at});
        }
        public void Companion(MountKind kind,bool train)
        {
            if(kind==MountKind.Car){client.ui.Toast("Сначала приручите улов в рюкзаке   ·   Tab");return;}
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.28f;
            client.session.Do(new FarmCommand{Action=train?Verb.Tame:Verb.Mount,Target=(int)kind});
            client.uiRefresh=0;
            if(!train&&client.ui.Blocked)client.Resume();
        }
        public void Sell()
        {
            client.session.Do(new FarmCommand{Action=Verb.Sell});client.uiRefresh=0;
        }
    }
}
