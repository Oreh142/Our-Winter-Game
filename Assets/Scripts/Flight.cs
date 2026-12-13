using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        SkyFleet fleet;
        Vector3 velocity;
        bool airborne,reelHeld,wasPassenger;
        float bank,flightHint,flightLock,steer,roadLook,roadSpeed;
        bool driving;
        int previousHook,catches;
        bool biting;
        public int FocusFish{get;private set;}
        public float AirSpeed=>session?.Me?.Passenger==true?fleet.Speed(session.Me.Car):velocity.magnitude;
        public bool ShowFlightKeys=>flightHint>Time.unscaledTime;
        void FlightState(Worker p)
        {
            if(airborne!=p.Flying){
                airborne=p.Flying;velocity=Vector3.zero;bank=walk=swing=0;
                steer=roadLook=roadSpeed=0;driving=false;
                art.HidePreview();
                if(airborne){
                    body.enabled=false;
                    flightHint=Time.unscaledTime+8;
                    visual.Impulse(.58f);
                }else{
                    Teleport(p);visual.Impulse(.68f);
                }
                flightLock=Time.unscaledTime+.35f;
                previousHook=0;reelHeld=biting=false;FocusFish=0;catches=p.Landed;
                uiRefresh=0;
            }
            if(wasPassenger!=p.Passenger){
                wasPassenger=p.Passenger;velocity=Vector3.zero;
                if(airborne&&!wasPassenger)flightHint=Time.unscaledTime+8;
            }
            if(!p.Flying)return;
            if(p.Hook!=0&&p.Bite<=0&&!biting){visual.Impulse(.39f);sound.Bite();}
            if(previousHook!=0&&p.Hook==0){
                if(catches!=p.Landed){visual.Impulse(.67f);sound.Catch();}
                else if(session.World.Phase==Phase.Night)ui.Toast("Леска свободна. Можно забросить снова",1.55f);
                reelHeld=false;
            }
            previousHook=p.Hook;catches=p.Landed;
            biting=p.Hook!=0&&p.Bite<=0;
        }
        // A kinematic bicycle on the ground. Steering changes heading only
        // while rolling and reverses naturally when backing up.
        void Drive(Worker p,Keyboard k,bool active,Vector2 look,float dt)
        {
            var car=fleet.Vehicle(p.Car);
            if(!driving){
                roadSpeed=Clamp(Vector3.Dot(velocity,Quaternion.Euler(0,p.Yaw,0)*Vector3.forward),-5,12);
                driving=true;
            }
            int throttle=active?(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0):0;
            int turn=active?(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0):0;
            bool brake=active&&k.leftCtrlKey.isPressed;
            float pedal=throttle>0?(k.leftShiftKey.isPressed?13:8.4f):throttle<0?-4.6f:0;
            if(brake||!active)pedal=0;
            float accel=brake||!active?17:pedal*roadSpeed<0?13:pedal==0?4.7f:6.1f;
            roadSpeed=MoveTowards(roadSpeed,pedal,dt*accel);
            steer=MoveTowards(steer,turn*Lerp(36,19,Clamp01(Abs(roadSpeed)/13)),dt*111);
            roadLook=DeltaAngle(0,roadLook+look.x);
            if(Abs(look.x)<.005f&&Abs(roadSpeed)>.5f)roadLook=LerpAngle(roadLook,0,1-Exp(-dt*3));
            p.Pitch=Clamp(p.Pitch-look.y,-6,52);
            bank=Lerp(bank,-steer*roadSpeed*.013f,1-Exp(-dt*6));
            float distance=roadSpeed*dt;
            int n=Max(1,CeilToInt(Abs(distance)/.24f));
            for(int i=0;i<n&&Abs(roadSpeed)>.001f;i++){
                float travel=distance/n;
                float yaw=travel*Tan(steer*Deg2Rad)*Rad2Deg/2.454f;
                var dir=Quaternion.Euler(0,p.Yaw+yaw*.5f,0)*Vector3.forward;
                var next=p.Pos+dir*travel;
                next.y=0;
                if(!Farm.Owned(session.World,Farm.IslandAt(next))||!FlightSpace.Road(next,p.Yaw+yaw,car)){
                    if(Abs(roadSpeed)>2.3f)visual.Impulse(Min(.86f,Abs(roadSpeed)*.064f));
                    roadSpeed=0;break;
                }
                p.Pos=next;p.Yaw=Repeat(p.Yaw+yaw,360);
            }
            velocity=Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*roadSpeed;
        }
        void Fly(Worker p,Keyboard k,Mouse m,float dt,bool play)
        {
            bool active=play&&k!=null&&m!=null;
            if(!ui.Blocked||Mode!=Net.Mode.Solo){
                Vector2 look=active&&Application.isFocused?Vector2.ClampMagnitude(m.delta.ReadValue(),190)*Sensitivity:Vector2.zero;
                if(p.Car>0&&!p.Passenger&&Farm.Grounded(p)&&p.Pos.y<=.001f&&!(active&&k.spaceKey.isPressed)){
                    Drive(p,k,active,look,dt);
                }else{
                    driving=false;steer=0;
                    roadLook=MoveTowardsAngle(roadLook,0,dt*185);
                    float turn=p.Ride==MountKind.Spark?1.12f:p.Ride==MountKind.Whale?.86f:1;
                    p.Yaw=Repeat(p.Yaw+look.x*turn,360);p.Pitch=Clamp(p.Pitch-look.y,-18,53);
                    // A gentle pan follows the fish while the player is winding. Mouse input wins.
                    if(active&&p.Hook!=0&&look.sqrMagnitude<.0001f){
                        Vector3 aim=Farm.FishAt(session.World,p.Hook)-p.Pos;
                        float yaw=Atan2(aim.x,aim.z)*Rad2Deg;
                        float pitch=Atan2(2-aim.y,new Vector2(aim.x,aim.z).magnitude)*Rad2Deg;
                        p.Yaw=Repeat(MoveTowardsAngle(p.Yaw,yaw,dt*18),360);
                        p.Pitch=MoveTowards(p.Pitch,Clamp(pitch,-15,45),dt*9);
                    }
                    float x=0,z=0,y=0;
                    if(active&&!p.Passenger){
                        x=(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0);
                        z=(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0);
                        y=(k.spaceKey.isPressed?1:0)-(k.leftCtrlKey.isPressed?1:0);
                    }
                    bank=Lerp(bank,Clamp(-x*10-look.x*2.3f,-15,15),1-Exp(-6*dt));
                    bool fast=active&&k.leftShiftKey.isPressed;
                    float cruise=p.Ride switch{
                        MountKind.Spark=>fast?23:15,MountKind.Whale=>fast?18:10,_=>p.Hook!=0?5:fast?19:12
                    };
                    var wanted=Quaternion.Euler(0,p.Yaw,0)*Vector3.ClampMagnitude(new Vector3(x,y*.68f,z),1)*cruise;
                    velocity=Vector3.MoveTowards(velocity,wanted,dt*(p.Ride==MountKind.Whale?14:p.Ride==MountKind.Spark?31:21));
                    if(!p.Passenger){
                        bool wasHigh=p.Pos.y>.08f;
                        FlightSpace.Move(session.World,p,fleet.Vehicle(p.Car),ref velocity,dt);
                        if(p.Car>0&&session.World.Tractor.TowCar==p.Car&&p.Pos.y<0){p.Pos.y=0;velocity.y=0;}
                        if(wasHigh&&Farm.Grounded(p)){visual.Impulse(.31f);uiRefresh=0;}
                    }
                }
            }
            bool winding=active&&p.Hook!=0&&m.leftButton.isPressed;
            if(winding!=reelHeld){
                reelHeld=winding;
                if(p.Hook!=0)session.Do(new FarmCommand{Action=Verb.Reel,Target=winding?1:0});
            }
        }
        string AirAim(WorldState w,Worker p)
        {
            var k=Keyboard.current;var m=Mouse.current;
            FocusFish=0;
            if(k==null||m==null)return "";
            bool ready=Time.unscaledTime>=flightLock;
            if(ready&&(k.fKey.wasPressedThisFrame||(Farm.Riding(p)&&k.gKey.wasPressedThisFrame))){SwitchDrive();return "";}
            if(p.Hook==0&&Farm.Grounded(p))return p.Passenger&&Farm.Driver(w,p.Car)==null?"Ожидание водителя":Farm.Riding(p)?"Пробел   Взлететь":"";
            if(p.Hook==0&&p.Pos.y<0)return "Под островом   ·   Набирайте высоту за краем";
            if(w.Phase!=Phase.Night)return ShowFlightKeys?"Рыба выходит ночью":"";
            if(p.Hook!=0){
                if(m.rightButton.wasPressedThisFrame){
                    session.Do(new FarmCommand{Action=Verb.Cancel});return "";
                }
                if(p.Bite>0)return "Ждите поклёвки";
                if(p.Tension>.73f)return "Отпустите ЛКМ!";
                return p.Reeling?"Тяните":"Клюёт!   Зажмите ЛКМ";
            }
            float best=.275f;
            for(int i=1;i<=Farm.SchoolSize;i++){
                if(!Farm.InSky(w,i)||Farm.Angler(w,i)!=null)continue;
                var at=Farm.FishAt(w,i);
                if((at-p.Pos).sqrMagnitude>41*41)continue;
                var v=cam.WorldToViewportPoint(at);
                if(v.z<3||v.x<.06f||v.x>.94f||v.y<.16f||v.y>.93f)continue;
                float cost=new Vector2((v.x-.5f)*cam.aspect,v.y-.5f).magnitude-(Farm.Giant(i)?.065f:0);
                if(cost<best){best=cost;FocusFish=i;}
            }
            if(FocusFish==0)return "Наведите на рыбу";
            if(ready&&m.leftButton.wasPressedThisFrame){
                session.Do(new FarmCommand{Action=Verb.Cast,Target=FocusFish});
                sound.Cast();visual.Impulse(.26f);flightLock=Time.unscaledTime+.17f;
            }
            return "ЛКМ   Забросить   ·   "+Farm.Species(FocusFish);
        }
        void SwitchDrive()
        {
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.45f;
            var p=session.Me;
            if(!Farm.Grounded(p)||!Farm.Owned(session.World,Farm.IslandAt(p.Pos))){
                ui.Toast(p.Passenger?"Выход после посадки":p.Pos.y<0||!Farm.FlatGround(p.Pos)?
                    "Вернитесь над полем и опуститесь на землю":"Для выхода приземлитесь   ·   Левый Ctrl",1.8f);
                return;
            }
            float yaw=fleet.Vehicle(p.Car)?.eulerAngles.y??p.Yaw;
            if(!FlightSpace.Dismount(p,yaw,out var at)){ui.Toast("Мало места для выхода");return;}
            session.Do(new FarmCommand{Action=Verb.Flight,Point=at});
        }
        public void Companion(MountKind kind,bool train)
        {
            if(kind==MountKind.Car){ui.Toast("Сначала приручите улов в рюкзаке   ·   Tab");return;}
            if(Time.unscaledTime<flightLock)return;
            flightLock=Time.unscaledTime+.28f;
            session.Do(new FarmCommand{Action=train?Verb.Tame:Verb.Mount,Target=(int)kind});
            uiRefresh=0;
            if(!train&&ui.Blocked)Resume();
        }
        public void Sell()
        {
            session.Do(new FarmCommand{Action=Verb.Sell});uiRefresh=0;
        }
    }
}
