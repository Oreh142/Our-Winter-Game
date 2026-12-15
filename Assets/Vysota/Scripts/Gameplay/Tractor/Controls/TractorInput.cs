using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class TractorController : IInteractionMode
    {
        readonly FarmClient client;
        ControlContext IInteractionMode.Context => ControlContext.Vehicle;
        bool IInteractionMode.Inventory => true;
        void IInteractionMode.Enter(FarmClient client,Worker p) => TractorStateChanged(p);
        void IInteractionMode.Sync(FarmClient client,Worker p) {}
        void IInteractionMode.Input(FarmClient client,Worker p,float dt,bool play) => RideTractor(p,dt,play);
        void IInteractionMode.Draw(FarmClient client,Worker p) {  }
        string IInteractionMode.Hint(FarmClient client,Worker p) => client.RescueControls.ContextAction(client.Play.World,p);
        void IInteractionMode.Exit(FarmClient client,Worker p) { if(p!=null)TractorStateChanged(p); }
        internal TractorController(FarmClient client)
        {
            this.client=client;
            client.Interactions.Register(Access.Tractor,this);
            client.Interactions.Register<TractorState>((w,p,target,hit)=>
                client.Interactions.Offer(w,p,Requests.Tractor(default),Control.Interact));
        }

        TractorRig tractor;
        internal TractorDrive gearbox;
        Func<Vector3,float,bool> tractorRoad;
        readonly RaycastHit[] tractorCast=new RaycastHit[16];
        float tractorLock, tractorLook, tractorPitch, tractorCam, cameraHold,workView;
        public float TractorSpeed=>Abs(gearbox?.Speed??0);

        float couplingView;
        internal void DisposeTractor()
        {
            tractor?.Dispose();
            tractor=null;
            gearbox=null;
            tractorRoad=null;
            tractorLock=couplingView=0;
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
                tractorLook=cameraHold=workView=couplingView=0;
                client.body.enabled=false;
                client.visual.Impulse(.31f);
            }
            else
            {
                gearbox=null;
            }
        }

        bool OnTractorRoad(Vector3 at,float yaw)
        {
            int island=IslandPlots.IslandAt(at);
            return island==0 && FlightSpace.Road(client.session.World,at,yaw,tractor?.Root);
        }

        internal void RideTractor(Worker p,float dt,bool play)
        {
            if(gearbox==null) TractorStateChanged(p);
            if(gearbox==null || client.ui.Blocked&&client.Mode==Net.Mode.Solo) return;
            bool active=play;
            if(active&&client.Inputs.Pressed(Control.Interact)&&Time.unscaledTime>=tractorLock)
            {
                tractorLock=Time.unscaledTime+.32f;
                if(gearbox.Flying) client.ui.Toast(Loc.Get("Worker.WaitLanding"));
                else if(!FlightSpace.Dismount(client.session.World,p,p.Yaw,out var at)) client.ui.Toast(Loc.Get("Flight.ExitBlocked"));
                else {client.session.Rpc.Tractor(at);return;}
            }
            if(active)
            {
                var look=client.LookDelta(212,dt);
                if(client.visual.OnboardView)client.visual.LookAround(look,dt,TractorSpeed>1);
                else
                {
                    tractorLook=DeltaAngle(0,tractorLook+look.x);
                    tractorPitch=Clamp(tractorPitch-look.y,-2,49);
                    if(Abs(look.x)>.08f) cameraHold=.75f;
                }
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
            var stunt=gearbox.Step(p,dt,pedal,turn,shift,handbrake,jump,tractorRoad,client.session.World);
            if(gearbox.Impact>0) client.visual.Impulse(gearbox.Impact*.72f);
            if(aloft!=gearbox.Flying) client.visual.Impulse(aloft?.51f:.18f);
            if(stunt==TractorTrick.None) return;
            client.session.Rpc.Trick((int)stunt);
            client.uiRefresh=0;
        }

        internal void TractorView(WorldState w,Worker p,float dt)
        {
            if(!w.Works.HasTractor){if(tractor!=null)DisposeTractor();return;}
            tractor??=new TractorRig(client.level);
            var tow=w.Tractor.TowCar;
            float vibration=p!=null&&p.Tractor&&client.visual.OnboardView?GameConfig.Active.Camera.CabinVibration*client.Motion:1;
            tractor.Tick(w,p,gearbox,tow==0?null:client.FlightControls.fleet.Vehicle(tow),dt,vibration);
            if(p==null || !p.Tractor || gearbox==null) return;
            // Use the direction of travel through a drift. A full trick rotation
            // belongs to the model only, never to the chase camera.
            float aim=gearbox.Heading-.66f*gearbox.Slip;
            tractorCam=LerpAngle(tractorCam,aim,1-Exp(-dt*8));
            float fast=Clamp01(TractorSpeed/16f);
            float tilt=gearbox.Slip*.076f*client.Motion;
            float impact=(gearbox.Bounce*.086f+gearbox.Impact*.12f)*client.Motion;
            // The following camera would look through the roof when backing into the open bay.
            bool backing=client.Inputs.Vector(Control.Move).y<-.25f;
            bool docking=(backing||couplingView>0)&&Machinery.Bay(w,p,out _,couplingView>0)!=null;
            couplingView=MoveTowards(couplingView,docking?1:0,dt*1.65f);
            bool equipped=docking||w.Works.Tool!=Implement.None||w.Works.Puller==p.Id;
            workView=MoveTowards(workView,equipped?1:0,dt*2.6f);
            if(client.visual.OnboardView)
            {
                client.visual.MountedCamera(tractor.CabinFrame,tractor.DriverCoat);
                return;
            }
            float side=SmoothStep(0,1,couplingView);
            var rotation=Quaternion.Euler(Min(66,tractorPitch+workView*14),tractorCam+tractorLook+side*117,tilt);
            var anchor=p.Pos+Vector3.up*(1.21f-p.Pos.y*.27f-impact);
            anchor-=Quaternion.Euler(0,gearbox.Heading,0)*Vector3.forward*(side*1.35f);
            Vector3 back=rotation*Vector3.back;
            float distance=6.22f+.94f*fast+2.91f*workView-side*1.65f;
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
            if(!play || !w.Works.HasTractor || p==null || p.Hp<=0 || p.Seat!=0 || p.RailSeat!=0 ||
                p.DropSpeed>0 || p.WellId!=0 || p.HookedBy!=0) return "";
            bool bay=Machinery.Bay(w,p,out bool aligned)!=null;
            string hitch=bay?(aligned?Loc.Format("Coop.Couple",client.Binding(Control.Wagon)):Loc.Get("Works.Reverse")):"";
            if(p.Tractor)
            {
                string Key(Control key)=>client.Binding(key);
                var a=w.Works;
                string drive=a.Lowered?Loc.Format("Simple.WorkingBrake",Key(Control.Secondary)):
                    Loc.Format("Simple.TractorMove",Key(Control.Sprint),Key(Control.Secondary),Key(Control.Jump));
                string controls=Loc.Format("Hud.ChangeView",Key(Control.ChangeView))+"     "+
                    Loc.Format("Simple.Driving",Key(Control.Interact),Key(Control.Cycle));
                if(a.Tool!=Implement.None)
                    controls+="     "+Key(Control.Lower)+"  "+Loc.Get(a.Lowered?"Simple.Lift":"Simple.Drop");
                if(bay)controls+="     "+hitch;
                else if(a.Puller==p.Id||Hauling.NearCart(w,p)&&
                    FarmCommands.Evaluate(w,p.Id,Hauling.Request(w,HaulAction.Hitch)).Allowed)
                    controls+="     "+Key(Control.Wagon)+"  "+Loc.Get(a.Puller==p.Id?"Cargo.Detach":"Cargo.Pull");
                if(a.BinCount+a.Bin[3]>0||a.Puller==p.Id&&a.CartCount+a.Cart[3]>0)
                    controls+=Loc.Format("Simple.Tip",Key(Control.Unload));
                return drive+"\n"+controls;
            }
            if(bay)return hitch;
            var t=w.Tractor;
            if(p.Flying)
            {
                if(p.Car<=0 || p.Passenger || p.Hook!=0 || t.TowCar!=0&&t.TowCar!=p.Car) return "";
                if(t.TowCar==0 && (p.Pos-t.Pos).sqrMagnitude>122f) return "";
                var cmd=Requests.Tow(default);
                var (ok,text)=FarmCommands.Evaluate(w,p.Id,cmd);
                if(!ok && t.TowCar==0) return "";
                if(client.Inputs.Pressed(Control.Secondary) && Time.unscaledTime>=tractorLock)
                {
                    tractorLock=Time.unscaledTime+.32f;
                    if(!ok){client.ui.Toast(text);return text;}
                    if(t.TowCar!=0)
                    {
                        if(!TractorActions.TractorLanding(w,p.Car,p.Pos,p.Yaw,out var at) ||
                           !FlightSpace.Road(client.session.World,at,p.Yaw,tractor?.Root))
                        {
                            client.ui.Toast(Loc.Get("Tractor.SlingBlocked"));
                            return text;
                        }
                        cmd.landing=at;
                    }
                    client.session.Do(cmd);
                    client.visual.Impulse(.31f);
                    client.sound.Click();
                    client.uiRefresh=0;
                }
                return ok?client.Binding(Control.Secondary)+"    "+text:text;
            }
            return "";
        }
    }
}
