using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed partial class FarmGame
    {
        bool guided,pullingCrew;
        float driftYaw,driftPitch;
        Vector3 driftEye;
        public int Destination=>destination;
        int destination=-1,lastRank=-1;
        public void Navigate(int island){
            destination=destination==island?-1:island;
            Resume();
        }
        void GuideState(Worker p){
            bool tether=p.HookedBy!=0||p.DropSpeed>0;
            if(tether==guided)return;
            guided=tether;walk=swing=0;uiRefresh=0;
            art.HidePreview();art.HideHands=false;
            if(guided){
                if(ui.Blocked)Resume();
                body.enabled=false;driftYaw=p.Yaw;driftPitch=19;
                driftEye=p.Pos;
                sound.Cast();visual.Impulse(.6f);
            }else{
                if(p.Hp>0)p.Pos=FlightSpace.Landing(p.Pos);
                Teleport(p);
                visual.Impulse(.7f);sound.Grab();
            }
        }
        void GuideInput(Worker p,Keyboard k,bool play){
            if(!play||k==null)return;
            var m=Mouse.current;
            if(m!=null&&Application.isFocused){
                var delta=Vector2.ClampMagnitude(m.delta.ReadValue(),180)*Sensitivity;
                driftYaw+=delta.x;driftPitch=Clamp(driftPitch-delta.y,-67,77);
            }
            if(p.HookedBy!=0&&k.spaceKey.wasPressedThisFrame){
                session.Do(new FarmCommand{Action=Verb.Struggle});sound.Creak();visual.Impulse(.34f);
            }
        }
        void GuideView(Worker p){
            driftEye=Vector3.Lerp(driftEye,p.Pos,1-Exp(-Time.deltaTime*26));
            cam.transform.SetPositionAndRotation(driftEye+Vector3.up*1.55f,
                Quaternion.Euler(driftPitch,driftYaw,Sin(Time.time*6)*Motion*4));
            cam.fieldOfView=Lerp(cam.fieldOfView,73+p.DropSpeed*.47f*Motion,.16f);
        }
        Worker CrewTarget(WorldState w,Worker p){
            Worker target=null;
            float cost=.11f;
            foreach(var q in w.Workers){
                if(q==p||!Farm.Catchable(q)||(q.Pos-p.Pos).sqrMagnitude>34*34)continue;
                var point=q.Pos+Vector3.up;
                var v=cam.WorldToViewportPoint(point);
                if(v.z<.4f)continue;
                float d=new Vector2((v.x-.5f)*cam.aspect,v.y-.5f).magnitude;
                if(d>=cost)continue;
                // A wall on the ground hides a friend. When mounted, start at the rider.
                var origin=p.Pos+Vector3.up*(p.Flying?2.46f:1.55f);
                if(Physics.Linecast(origin,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                target=q;cost=d;
            }
            return target;
        }
        string ContextAction(WorldState w,Worker p)
        {
            var building=TablePlacement(w,p);
            if(building!=null)return building;
            var placement=PenHint(w,p);
            if(placement!=null)return placement;
            if(p.RailSeat!=0)return RailHint(w,p);
            if(p.WellId!=0)return "";
            if(p.HookedBy!=0)return "Пробел   Вырывайтесь!    "+p.Struggles+" / "+Farm.EscapeTaps;
            if(p.DropSpeed>0)return "";
            var k=Keyboard.current;var m=Mouse.current;
            if(k==null||m==null)return "";
            if(p.Car>0&&!Farm.Grounded(p)&&k.xKey.wasPressedThisFrame){
                session.Do(new FarmCommand{Action=Verb.Jump});return "";
            }
            if(p.Snag!=0){
                art.HidePreview();
                if(m.rightButton.wasPressedThisFrame||k.cKey.wasPressedThisFrame){
                    session.Do(new FarmCommand{Action=Verb.Cancel});return "";
                }
                bool reel=m.leftButton.isPressed;
                if(reel!=pullingCrew||session.Host&&p.Reeling!=reel){
                    pullingCrew=reel;session.Do(new FarmCommand{Action=Verb.Reel,Target=reel?1:0});
                }
                return "ЛКМ   Подтягивать    ПКМ   Отпустить     "+CeilToInt(8-p.LineTime)+" с";
            }
            pullingCrew=false;
            if(p.Flying&&p.Hook==0&&w.Workers.Count>1){
                var q=CrewTarget(w,p);
                if(q!=null){
                    if(k.cKey.wasPressedThisFrame){
                        session.Do(new FarmCommand{Action=Verb.Snag,Peer=q.Id});sound.Cast();return "";
                    }
                    if(!k.fKey.wasPressedThisFrame&&!k.eKey.wasPressedThisFrame&&!k.qKey.wasPressedThisFrame&&
                       !k.tKey.wasPressedThisFrame&&!m.leftButton.isPressed&&!m.rightButton.wasPressedThisFrame)
                        return "C   Закинуть леску    •    "+q.Name;
                }
            }
            bool wasFlying=p.Flying;
            string tractorHint=TractorHint(w,p,true);
            if(p.Tractor||!wasFlying&&tractorHint.Length>0)return tractorHint;
            if(!wasFlying&&TreeAim(w,p) is string treeHint)return treeHint;
            if(!wasFlying)return Aim(w,p);
            string fishing=AirAim(w,p);
            if(tractorHint.Length!=0&&p.Hook==0)return tractorHint;
            int id=Farm.IslandAt(p.Pos);
            if(id>0&&!Farm.Owned(w,id)&&p.Pos.y<10&&p.Hook==0)return "M    Купить участок   •   "+Farm.IslandName(id);
            return fishing;
        }
    }
}
