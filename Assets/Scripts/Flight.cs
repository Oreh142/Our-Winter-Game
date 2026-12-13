using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        SkyFleet fleet;
        Vector3 velocity;
        bool airborne,reelHeld;
        float bank,flightHint,flightLock;
        int previousHook,catches;
        bool biting;
        public int FocusFish{get;private set;}
        public float AirSpeed=>velocity.magnitude;
        public bool ShowFlightKeys=>flightHint>Time.unscaledTime;
        void FlightState(Worker p)
        {
            if(airborne!=p.Flying){
                airborne=p.Flying;velocity=Vector3.zero;bank=walk=swing=0;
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
        void Fly(Worker p,Keyboard k,Mouse m,float dt,bool play)
        {
            bool active=play&&k!=null&&m!=null;
            bool rising=Farm.Rising(p);
            if(!ui.Blocked||Mode!=Net.Mode.Solo){
                if(rising){
                    p.Pos.y=MoveTowards(p.Pos.y,12,dt*(Farm.Riding(p)?8:6.4f));
                    velocity=Vector3.zero;
                }
                Vector2 look=active&&Application.isFocused?Vector2.ClampMagnitude(m.delta.ReadValue(),190)*Sensitivity:Vector2.zero;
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
                if(active&&!rising){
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
                if(!rising){
                    p.Pos+=velocity*dt;
                    var xz=Vector2.ClampMagnitude(new Vector2(p.Pos.x,p.Pos.z),Farm.Riding(p)?48:38);
                    p.Pos=new Vector3(xz.x,Clamp(p.Pos.y,12,p.Ride==MountKind.Whale?45:34),xz.y);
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
            if(Farm.Rising(p))return "Взлёт";
            if(Farm.Riding(p))return "";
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
            session.Do(new FarmCommand{Action=Verb.Flight});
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
