using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class RescueController
    {
        readonly FarmClient client;
        internal RescueController(FarmClient client) => this.client = client;

        internal bool guided,pullingCrew;
        float driftYaw,driftPitch;
        Vector3 driftEye;
        public int Destination=>destination;
        internal int destination=-1,lastRank=-1;
        public void Navigate(int island){
            destination=destination==island?-1:island;
            client.Resume();
        }
        internal void GuideState(Worker p){
            bool tether=p.HookedBy!=0||p.DropSpeed>0;
            if(tether==guided)return;
            guided=tether;client.walk=client.swing=0;client.uiRefresh=0;
            client.art.HidePreview();client.art.HideHands=false;
            if(guided){
                if(client.ui.Blocked)client.Resume();
                client.body.enabled=false;driftYaw=p.Yaw;driftPitch=19;
                driftEye=p.Pos;
                client.sound.Cast();client.visual.Impulse(.6f);
            }else{
                if(p.Hp>0)p.Pos=FlightSpace.Landing(p.Pos);
                client.Teleport(p);
                client.visual.Impulse(.7f);client.sound.Grab();
            }
        }
        internal void GuideInput(Worker p,bool play){
            if(!play)return;
            if(Application.isFocused){
                var delta=Vector2.ClampMagnitude(client.Inputs.Vector(Control.Look),180)*client.Sensitivity;
                driftYaw+=delta.x;driftPitch=Clamp(driftPitch-delta.y,-67,77);
            }
            if(p.HookedBy!=0&&client.Inputs.Pressed(Control.Jump)){
                client.session.Do(new FarmCommand{Action=Verb.Struggle});client.sound.Creak();client.visual.Impulse(.34f);
            }
        }
        internal void GuideView(Worker p){
            driftEye=Vector3.Lerp(driftEye,p.Pos,1-Exp(-Time.deltaTime*26));
            client.cam.transform.SetPositionAndRotation(driftEye+Vector3.up*1.55f,
                Quaternion.Euler(driftPitch,driftYaw,Sin(Time.time*6)*client.Motion*4));
            client.cam.fieldOfView=Lerp(client.cam.fieldOfView,GameConfig.Active.Camera.Fall+p.DropSpeed*.47f*client.Motion,.16f);
        }
        Worker CrewTarget(WorldState w,Worker p){
            Worker target=null;
            float cost=.11f;
            foreach(var q in w.Workers){
                if(q==p||!RescueLines.Catchable(q)||(q.Pos-p.Pos).sqrMagnitude>34*34)continue;
                var point=q.Pos+Vector3.up;
                var v=client.cam.WorldToViewportPoint(point);
                if(v.z<.4f)continue;
                float d=new Vector2((v.x-.5f)*client.cam.aspect,v.y-.5f).magnitude;
                if(d>=cost)continue;
                // A wall on the ground hides a friend. When mounted, start at the rider.
                var origin=p.Pos+Vector3.up*(p.Flying?2.46f:1.55f);
                if(Physics.Linecast(origin,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                target=q;cost=d;
            }
            return target;
        }
        internal string ContextAction(WorldState w,Worker p)
        {
            var building=client.WorkshopControls.TablePlacement(w,p);
            if(building!=null)return building;
            var placement=client.HatcheryControls.PenHint(w,p);
            if(placement!=null)return placement;
            if(p.RailSeat!=0)return TrainController.RailHint(w,p);
            if(p.WellId!=0)return "";
            if(p.HookedBy!=0)return "Пробел   Вырывайтесь!    "+p.Struggles+" / "+RescueLines.EscapeTaps;
            if(p.DropSpeed>0)return "";

            if(p.Car>0&&!CrewActions.Grounded(p)&&client.Inputs.Pressed(Control.BailOut)){
                client.session.Do(new FarmCommand{Action=Verb.Jump});return "";
            }
            if(p.Snag!=0){
                client.art.HidePreview();
                if(client.Inputs.Pressed(Control.Secondary)||client.Inputs.Pressed(Control.CastLine)){
                    client.session.Do(new FarmCommand{Action=Verb.Cancel});return "";
                }
                bool reel=client.Inputs.Held(Control.Primary);
                if(reel!=pullingCrew||client.session.Host&&p.Reeling!=reel){
                    pullingCrew=reel;client.session.Do(new FarmCommand{Action=Verb.Reel,Target=reel?1:0});
                }
                return "ЛКМ   Подтягивать    ПКМ   Отпустить     "+CeilToInt(8-p.LineTime)+" с";
            }
            pullingCrew=false;
            if(p.Flying&&p.Hook==0&&w.Workers.Count>1){
                var q=CrewTarget(w,p);
                if(q!=null){
                    if(client.Inputs.Pressed(Control.CastLine)){
                        client.session.Do(new FarmCommand{Action=Verb.Snag,Peer=q.Id});client.sound.Cast();return "";
                    }
                    if(!client.Inputs.Pressed(Control.Board)&&!client.Inputs.Pressed(Control.Interact)&&!client.Inputs.Pressed(Control.AlternateSeat)&&
                       !client.Inputs.Pressed(Control.Tow)&&!client.Inputs.Held(Control.Primary)&&!client.Inputs.Pressed(Control.Secondary))
                        return "C   Закинуть леску    •    "+q.Name;
                }
            }
            bool wasFlying=p.Flying;
            string tractorHint=client.TractorControls.TractorHint(w,p,true);
            if(p.Tractor||!wasFlying&&tractorHint.Length>0)return tractorHint;
            if(!wasFlying&&client.GroveControls.TreeAim(w,p) is string treeHint)return treeHint;
            if(!wasFlying)return client.Aim(w,p);
            string fishing=client.FlightControls.AirAim(w,p);
            if(tractorHint.Length!=0&&p.Hook==0)return tractorHint;
            int id=IslandPlots.IslandAt(p.Pos);
            if(id>0&&!IslandPlots.Owned(w,id)&&p.Pos.y<10&&p.Hook==0)return "M    Купить участок   •   "+IslandPlots.IslandName(id);
            return fishing;
        }
    }
}
