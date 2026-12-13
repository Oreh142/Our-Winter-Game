using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        TractorRig tractor;
        TractorDrive gearbox;
        Func<Vector3,float,bool> tractorRoad;
        readonly RaycastHit[] tractorCast=new RaycastHit[16];
        float tractorLock, tractorLook, tractorPitch, tractorCam, cameraHold;
        public float TractorSpeed=>Abs(gearbox?.Speed??0);

        void DisposeTractor()
        {
            tractor?.Dispose();
            tractor=null;
            gearbox=null;
            tractorRoad=null;
            tractorLock=0;
        }

        void TractorStateChanged(Worker p)
        {
            if((gearbox!=null)==p.Tractor) return;
            walk=swing=0;
            tractorLock=Time.unscaledTime+.31f;
            art.HidePreview();
            uiRefresh=0;
            if(p.Tractor)
            {
                gearbox=new TractorDrive(p.Yaw);
                tractorCam=p.Yaw;
                tractorPitch=17;
                tractorLook=cameraHold=0;
                body.enabled=false;
                visual.Impulse(.31f);
            }
            else
            {
                gearbox=null;
                if(!p.Flying&&p.RailSeat==0&&p.Seat==0) Teleport(p);
            }
        }

        bool OnTractorRoad(Vector3 at,float yaw)
        {
            int island=Farm.IslandAt(at);
            return Farm.Owned(session.World,island) && FlightSpace.Road(at,yaw,tractor?.Root);
        }

        void RideTractor(Worker p,Keyboard k,Mouse m,float dt,bool play)
        {
            if(gearbox==null) TractorStateChanged(p);
            if(gearbox==null || ui.Blocked&&Mode==Net.Mode.Solo) return;
            bool active=play&&k!=null;
            if(active&&k.eKey.wasPressedThisFrame&&Time.unscaledTime>=tractorLock)
            {
                tractorLock=Time.unscaledTime+.32f;
                if(gearbox.Flying) ui.Toast("Дождитесь приземления");
                else if(!FlightSpace.Dismount(p,p.Yaw,out var at)) ui.Toast("Мало места для выхода");
                else {session.Do(new FarmCommand {Action=Verb.Tractor,Point=at});return;}
            }
            if(active&&m!=null&&Application.isFocused)
            {
                var look=Vector2.ClampMagnitude(m.delta.ReadValue(),212)*Sensitivity;
                tractorLook=DeltaAngle(0,tractorLook+look.x);
                tractorPitch=Clamp(tractorPitch-look.y,-2,49);
                if(Abs(look.x)>.08f) cameraHold=.75f;
            }
            cameraHold=Max(0,cameraHold-dt);
            if(cameraHold<=0 && TractorSpeed>1) tractorLook=LerpAngle(tractorLook,0,1-Exp(-dt*3));
            int turn=active?(k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0):0;
            int pedal=active?(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0):0;
            bool shift=active&&(k.leftShiftKey.isPressed||k.rightShiftKey.isPressed);
            bool handbrake=!active||k.spaceKey.isPressed;
            bool jump=active&&k.qKey.wasPressedThisFrame;
            tractorRoad??=OnTractorRoad;
            bool aloft=gearbox.Flying;
            var stunt=gearbox.Step(p,dt,pedal,turn,shift,handbrake,jump,tractorRoad);
            if(gearbox.Impact>0) visual.Impulse(gearbox.Impact*.72f);
            if(aloft!=gearbox.Flying) visual.Impulse(aloft?.51f:.18f);
            if(stunt==TractorTrick.None) return;
            session.Do(new FarmCommand{Action=Verb.Trick,Target=(int)stunt});
            uiRefresh=0;
        }

        void TractorView(WorldState w,Worker p,float dt)
        {
            tractor??=new TractorRig(scenery);
            var tow=w.Tractor.TowCar;
            tractor.Tick(w,p,gearbox,tow==0?null:fleet.Vehicle(tow),dt);
            if(p==null || !p.Tractor || gearbox==null) return;
            // Use the direction of travel through a drift. A full trick rotation
            // belongs to the model only, never to the chase camera.
            float aim=gearbox.Heading-.66f*gearbox.Slip;
            tractorCam=LerpAngle(tractorCam,aim,1-Exp(-dt*8));
            float fast=Clamp01(TractorSpeed/16f);
            float tilt=gearbox.Slip*.076f*Motion;
            float impact=(gearbox.Bounce*.086f+gearbox.Impact*.12f)*Motion;
            var rotation=Quaternion.Euler(tractorPitch,tractorCam+tractorLook,tilt);
            var anchor=p.Pos+Vector3.up*(1.21f-p.Pos.y*.27f-impact);
            Vector3 back=rotation*Vector3.back;
            float distance=6.22f+.94f*fast;
            int hits=Physics.SphereCastNonAlloc(anchor,.19f,back,tractorCast,distance,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<hits;i++)
            {
                var hit=tractorCast[i];
                if(hit.transform!=tractor.Root && hit.distance>1.1f) distance=Min(distance,Max(1.92f,hit.distance-.17f));
            }
            var eye=anchor+back*distance;
            eye.y=Max(.48f,eye.y);
            cam.transform.SetPositionAndRotation(eye,rotation);
            cam.fieldOfView=Lerp(cam.fieldOfView,62+fast*7*Motion,1-Exp(-dt*7));
        }

        string TractorHint(WorldState w,Worker p,bool play)
        {
            if(!play || p==null || p.Hp<=0 || p.Seat!=0 || p.RailSeat!=0 ||
                p.DropSpeed>0 || p.WellId!=0 || p.HookedBy!=0) return "";
            if(p.Tractor) return "E  Выйти    Shift  Газ    Пробел  Занос    Q  Прыжок";
            var k=Keyboard.current;
            if(k==null) return "";
            var t=w.Tractor;
            if(p.Flying)
            {
                if(p.Car<=0 || p.Passenger || p.Hook!=0 || t.TowCar!=0&&t.TowCar!=p.Car) return "";
                if(t.TowCar==0 && (p.Pos-t.Pos).sqrMagnitude>122f) return "";
                var cmd=new FarmCommand{Action=Verb.Tow};
                var text=Farm.TractorAction(w,p,cmd,false,out bool ok);
                if(!ok && t.TowCar==0) return "";
                if(k.tKey.wasPressedThisFrame && Time.unscaledTime>=tractorLock)
                {
                    tractorLock=Time.unscaledTime+.32f;
                    if(!ok){ui.Toast(text);return text;}
                    if(t.TowCar!=0)
                    {
                        if(!Farm.TractorLanding(w,p.Car,p.Pos,p.Yaw,out var at) ||
                           !FlightSpace.Road(at,p.Yaw,tractor?.Root))
                        {
                            ui.Toast("Под стропами тесно. Сместитесь над свободным местом");
                            return text;
                        }
                        cmd.Point=at;
                    }
                    session.Do(cmd);
                    visual.Impulse(.31f);
                    sound.Click();
                    uiRefresh=0;
                }
                return text;
            }
            if(tractor==null || t.TowCar!=0 || (p.Pos-t.Pos).sqrMagnitude>Farm.TractorReach*Farm.TractorReach) return "";
            var view=cam.transform;
            if(!Physics.Raycast(view.position,view.forward,out var hit,5,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)||hit.transform!=tractor.Root) return "";
            art.HidePreview();
            var ride=new FarmCommand{Action=Verb.Tractor};
            var hint=Farm.TractorAction(w,p,ride,false,out bool free);
            if(free&&Time.unscaledTime>=tractorLock&&(k.eKey.wasPressedThisFrame||
                Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame))
            {
                tractorLock=Time.unscaledTime+.31f;
                session.Do(ride);
            }
            return hint;
        }
    }
}
