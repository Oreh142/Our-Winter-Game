using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    internal readonly struct InteractionOffer
    {
        public readonly int Key;
        public readonly Control Button;
        public readonly InteractionGesture Gesture;
        public readonly IServerCall Request;
        public readonly RpcResult Decision;
        public InteractionOffer(WorldState world,Worker player,int key,Control button,InteractionGesture gesture,IServerCall request)
        {
            Key=key;Button=button;Gesture=gesture;Request=request;
            Decision=FarmCommands.Evaluate(world,player.Id,request);
        }
    }

    // One focus for the entire frame. Changing focus never synthesizes another button press.
    internal sealed partial class InteractionController
    {
        readonly FarmClient client;
        internal delegate string Handler(WorldState world,Worker player,InteractionTarget target,RaycastHit hit);
        readonly Dictionary<Type,Handler> handlers=new();
        internal void Register<T>(Handler handler) => handlers.Add(typeof(T),handler);
        internal InteractionController(FarmClient client) => this.client=client;

        InteractionTarget focus;
        ItemId item;
        int cell;
        Control? captured;
        int capturedAction;
        float start;
        bool consumed;
        public float Progress { get; private set; }

        internal void Cancel()
        {
            captured=null;
            Progress=0;
            focus=default;
        }
        internal void BeginFrame(bool enabled,Worker player)
        {
            consumed=false;
            Progress=0;
            if(!enabled||player.Pack.ActiveSlot!=cell||player.Pack.Held.Id!=item||
               captured.HasValue&&!client.Inputs.Held(captured.Value))Cancel();
            cell=player.Pack.ActiveSlot;
            item=player.Pack.Held.Id;
        }
        void Select(InteractionTarget target)
        {
            if(focus.Id!=target.Id||focus.Zone!=target.Zone||focus.Source!=target.Source||focus.Slot!=target.Slot)
                Cancel();
            focus=target;
        }

        internal bool Trigger(Control button,InteractionGesture gesture,bool allowed,int key=0)
        {
            if(consumed)return false;
            if(client.Inputs.Pressed(button))
            {
                if(gesture==InteractionGesture.Press)return consumed=allowed;
                if(!allowed)return false;
                captured=button;capturedAction=key;start=Time.unscaledTime;
            }
            if(captured!=button||capturedAction!=key||gesture==InteractionGesture.Press)return false;
            if(gesture==InteractionGesture.Hold)
            {
                if(!allowed){captured=null;return false;}
                Progress=Mathf.Clamp01((Time.unscaledTime-start)/GameConfig.Active.Camera.InteractionHold);
                if(Progress<1)return false;
                captured=null;
            }
            return consumed=allowed;
        }

        internal string Offer(WorldState w,Worker p,IServerCall request,Control button,int key=0,
            InteractionGesture gesture=InteractionGesture.Press)
        {
            var offer=new InteractionOffer(w,p,key,button,gesture,request);
            if(Trigger(offer.Button,offer.Gesture,offer.Decision.Allowed,offer.Key))
            {
                client.session.Do(offer.Request);
                client.uiRefresh=0;
            }
            string prefix=gesture==InteractionGesture.Hold?Loc.Get("Input.Hold"):"";
            return (offer.Decision.Allowed?prefix+client.Binding(button)+"   ·   ":"")+offer.Decision.Hint;
        }

        static Control Button(InteractionButton button) => button switch
        {
            InteractionButton.Primary=>Control.Primary,
            InteractionButton.Secondary=>Control.Secondary,
            _=>Control.Interact
        };

        string Actions(WorldState w,Worker p,InteractionZone zone)
        {
            var state=FarmObject.Find(w,zone.Owner.ObjectId)?.State;
            if(state==null)return "";
            string hint="";
            bool capturedStillOffered=false;
            foreach(var action in zone.Actions)
            {
                if(!state.Available(action.Key))continue;
                var button=Button(action.Button);
                if(captured==button&&capturedAction==action.Key)capturedStillOffered=true;
                var text=Offer(w,p,zone.Request(action.Key),button,action.Key,action.Gesture);
                if(text.Length!=0)hint+=hint.Length==0?text:"     "+text;
            }
            if(captured.HasValue&&!capturedStillOffered&&Progress==0&&start<Time.unscaledTime)captured=null;
            return hint;
        }

        InteractionTarget Nearby(WorldState world,Worker player)
        {
            InteractionTarget chosen=default;
            float best=float.PositiveInfinity;
            int priority=int.MinValue;
            foreach(var candidate in client.level.Nearby)
            {
                if(!candidate.Active)continue;
                var zone=candidate.Zone;
                int rank=zone?zone.Priority:0;
                if(rank<priority)continue;
                Vector3 point=candidate.Center;
                float range=CrewActions.BoardReach;
                if(zone)
                {
                    var obj=FarmObject.Find(world,candidate.Id);
                    var place=obj.Place(world);
                    var binding=place.Binding(zone.Key,zone.Actions[0].Key);
                    point=obj.State.Target(world,candidate.Id,place,binding);
                    range=place.Reach(binding);
                }
                var delta=point-player.Pos;
                float distance=delta.x*delta.x+delta.z*delta.z;
                if(distance>range*range||rank==priority&&(distance>best||distance==best&&
                    (candidate.Id>chosen.Id||candidate.Id==chosen.Id&&candidate.Slot>=chosen.Slot)))continue;
                // A moving anchor (e.g. the train footboard) is for range. Preview checks
                // the visible handrail collider above it, including any intervening fence.
                if(!zone&&!client.level.Clear(player,point,candidate.Hit,null))continue;
                if(zone)
                {
                    bool allowed=false;
                    foreach(var action in zone.Actions)
                        if(FarmCommands.Preview(world,player.Id,zone.Request(action.Key))){allowed=true;break;}
                    if(!allowed)continue;
                }
                chosen=candidate;priority=rank;best=distance;
            }
            return chosen;
        }

        internal string Aim(WorldState world,Worker player)
        {
            var eye=client.cam.transform;
            bool hit=Physics.Raycast(eye.position,eye.forward,out var ray,client.level.AimReach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide);
            var target=client.level.Target(ray.collider);
            if(hit&&ray.distance>5.4f&&(!target.Zone||ray.distance>target.Zone.Range))
            {
                hit=false;ray=default;target=default;
            }
            bool ground=hit&&ray.collider.name=="Ground";
            if(!target.Active)
            {
                target=default;
                if(!ground||!PackInventory.Placeable(PackInventory.ToolFor(player.Pack.Held.Id))&&player.Pack.Held.Id!=ItemId.Sapling)
                    target=Nearby(world,player);
            }
            Select(target);
            client.art.HidePreview();
            if(target.Zone)return Actions(world,player,target.Zone);
            if(target.Source!=null&&handlers.TryGetValue(target.Source,out var handle))
                return handle(world,player,target,ray)??"";
            if(player.Pack.Held.Id==ItemId.Sapling)
                return client.GroveControls.TreeAction(world,player,ray,0)??"";
            return client.FieldAction(world,player,target,ray);
        }
    }
}
