using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class TractorController
    {
        readonly FarmClient client;
        internal TractorController(FarmClient client) => this.client = client;

        TractorRig tractor;
        internal TractorDrive gearbox;
        Func<Vector3,float,bool> tractorRoad;
        readonly RaycastHit[] tractorCast=new RaycastHit[16];
        float tractorLock, tractorLook, tractorPitch, tractorCam, cameraHold;
        public float TractorSpeed=>Abs(gearbox?.Speed??0);

        internal void DisposeTractor()
        {
            tractor?.Dispose();
            tractor=null;
            gearbox=null;
            tractorRoad=null;
            tractorLock=0;
        }

        internal void TractorStateChanged(Worker p)
        {
            if((gearbox!=null)==p.Tractor) return;
            client.walk=client.swing=0;
            tractorLock=Time.unscaledTime+.31f;
            client.art.HidePreview();
            client.uiRefresh=0;
            if(p.Tractor)
            {
                gearbox=new TractorDrive(p.Yaw);
                tractorCam=p.Yaw;
                tractorPitch=17;
                tractorLook=cameraHold=0;
                client.body.enabled=false;
                client.visual.Impulse(.31f);
            }
            else
            {
                gearbox=null;
                if(!p.Flying&&p.RailSeat==0&&p.Seat==0) client.Teleport(p);
            }
        }

        bool OnTractorRoad(Vector3 at,float yaw)
        {
            int island=IslandPlots.IslandAt(at);
            return IslandPlots.Owned(client.session.World,island) && FlightSpace.Road(at,yaw,tractor?.Root);
        }

        internal void RideTractor(Worker p,float dt,bool play)
        {
            if(gearbox==null) TractorStateChanged(p);
            if(gearbox==null || client.ui.Blocked&&client.Mode==Net.Mode.Solo) return;
            bool active=play;
            if(active&&client.Inputs.Pressed(Control.Interact)&&Time.unscaledTime>=tractorLock)
            {
                tractorLock=Time.unscaledTime+.32f;
                if(gearbox.Flying) client.ui.Toast("Дождитесь приземления");
                else if(!FlightSpace.Dismount(p,p.Yaw,out var at)) client.ui.Toast("Мало места для выхода");
                else {client.session.Do(new FarmCommand {Action=Verb.Tractor,Point=at});return;}
            }
            if(active)
            {
                var look=client.LookDelta(212,dt);
                tractorLook=DeltaAngle(0,tractorLook+look.x);
                tractorPitch=Clamp(tractorPitch-look.y,-2,49);
                if(Abs(look.x)>.08f) cameraHold=.75f;
            }
            cameraHold=Max(0,cameraHold-dt);
            if(cameraHold<=0 && TractorSpeed>1) tractorLook=LerpAngle(tractorLook,0,1-Exp(-dt*3));
            Vector2 move=active?client.Inputs.Vector(Control.Move):Vector2.zero;
            int turn=Abs(move.x)>.25f?(int)Sign(move.x):0;
            int pedal=Abs(move.y)>.25f?(int)Sign(move.y):0;
            bool shift=active&&client.Inputs.Held(Control.Sprint);
            bool handbrake=!active||client.Inputs.Held(Control.Secondary);
            bool jump=active&&client.Inputs.Pressed(Control.Jump);
            tractorRoad??=OnTractorRoad;
            bool aloft=gearbox.Flying;
            var stunt=gearbox.Step(p,dt,pedal,turn,shift,handbrake,jump,tractorRoad);
            if(gearbox.Impact>0) client.visual.Impulse(gearbox.Impact*.72f);
            if(aloft!=gearbox.Flying) client.visual.Impulse(aloft?.51f:.18f);
            if(stunt==TractorTrick.None) return;
            client.session.Do(new FarmCommand{Action=Verb.Trick,Target=(int)stunt});
            client.uiRefresh=0;
        }

        internal void TractorView(WorldState w,Worker p,float dt)
        {
            tractor??=new TractorRig(client.scenery);
            var tow=w.Tractor.TowCar;
            tractor.Tick(w,p,gearbox,tow==0?null:client.FlightControls.fleet.Vehicle(tow),dt);
            if(p==null || !p.Tractor || gearbox==null) return;
            // Use the direction of travel through a drift. A full trick rotation
            // belongs to the model only, never to the chase camera.
            float aim=gearbox.Heading-.66f*gearbox.Slip;
            tractorCam=LerpAngle(tractorCam,aim,1-Exp(-dt*8));
            float fast=Clamp01(TractorSpeed/16f);
            float tilt=gearbox.Slip*.076f*client.Motion;
            float impact=(gearbox.Bounce*.086f+gearbox.Impact*.12f)*client.Motion;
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
            client.cam.transform.SetPositionAndRotation(eye,rotation);
            client.cam.fieldOfView=Lerp(client.cam.fieldOfView,GameConfig.Active.Camera.Tractor+fast*7*client.Motion,1-Exp(-dt*7));
        }

        internal string TractorHint(WorldState w,Worker p,bool play)
        {
            if(!play || p==null || p.Hp<=0 || p.Seat!=0 || p.RailSeat!=0 ||
                p.DropSpeed>0 || p.WellId!=0 || p.HookedBy!=0) return "";
            if(p.Tractor) return $"{client.Binding(Control.Interact)}  Выйти    {client.Binding(Control.Sprint)}  Газ    {client.Binding(Control.Secondary)}  Занос    {client.Binding(Control.Jump)}  Прыжок";
            var t=w.Tractor;
            if(p.Flying)
            {
                if(p.Car<=0 || p.Passenger || p.Hook!=0 || t.TowCar!=0&&t.TowCar!=p.Car) return "";
                if(t.TowCar==0 && (p.Pos-t.Pos).sqrMagnitude>122f) return "";
                var cmd=new FarmCommand{Action=Verb.Tow};
                var text=TractorActions.TractorAction(w,p,cmd,false,out bool ok);
                if(!ok && t.TowCar==0) return "";
                if(client.Inputs.Pressed(Control.Secondary) && Time.unscaledTime>=tractorLock)
                {
                    tractorLock=Time.unscaledTime+.32f;
                    if(!ok){client.ui.Toast(text);return text;}
                    if(t.TowCar!=0)
                    {
                        if(!TractorActions.TractorLanding(w,p.Car,p.Pos,p.Yaw,out var at) ||
                           !FlightSpace.Road(at,p.Yaw,tractor?.Root))
                        {
                            client.ui.Toast("Под стропами тесно. Сместитесь над свободным местом");
                            return text;
                        }
                        cmd.Point=at;
                    }
                    client.session.Do(cmd);
                    client.visual.Impulse(.31f);
                    client.sound.Click();
                    client.uiRefresh=0;
                }
                return ok?client.Binding(Control.Secondary)+"   ·   "+text:text;
            }
            if(tractor==null || t.TowCar!=0 || (p.Pos-t.Pos).sqrMagnitude>TractorActions.TractorReach*TractorActions.TractorReach) return "";
            var view=client.cam.transform;
            if(!Physics.Raycast(view.position,view.forward,out var hit,5,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide)||hit.transform!=tractor.Root) return "";
            client.art.HidePreview();
            var ride=new FarmCommand{Action=Verb.Tractor};
            var hint=TractorActions.TractorAction(w,p,ride,false,out bool free);
            if(free&&Time.unscaledTime>=tractorLock&&client.Inputs.Pressed(Control.Interact))
            {
                tractorLock=Time.unscaledTime+.31f;
                client.session.Do(ride);
            }
            return free?client.Binding(Control.Interact)+"   За руль трактора":hint;
        }
    }
}
