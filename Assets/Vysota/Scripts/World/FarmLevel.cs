using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Vysota
{
    public sealed class FarmLevel : IDisposable
    {
        readonly Dictionary<Collider,InteractionTarget> targets=new();
        internal readonly Dictionary<int,MechanicView> Views=new();
        internal readonly List<InteractionTarget> Nearby=new();
        readonly FarmScenery scenery;
        internal readonly Transform Root;
        public readonly FarmSound Sound;
        public readonly ulong LocalId;
        internal float AimReach { get; private set; }=5.4f;
        float decorClock=-1;
        int bound;

        public FarmLevel(FarmScenery scenery,Transform session,WorldState world,ulong localId=0,FarmSound sound=null)
        {
            this.scenery=scenery;LocalId=localId;Sound=sound;
            Root=session;
            try
            {
                foreach(var part in scenery.Parts)
                {
                    bound++;
                    part.Bind(this,world);
                }
            }
            catch { Dispose(); throw; }
        }

        internal T[] All<T>() where T:SceneryPart => scenery.All<T>();
        internal T One<T>() where T:SceneryPart => scenery.One<T>();
        internal void Register(MechanicView owner)
        {
            Views.Add(owner.ObjectId,owner);
            foreach(var zone in owner.Zones)
            {
                AimReach=Max(AimReach,zone.Range);
                foreach(var hit in zone.Hits)
                {
                    if(targets.ContainsKey(hit))throw new InvalidOperationException("Collider already assigned to another zone - "+hit.name);
                    targets.Add(hit,new InteractionTarget(typeof(MechanicView),owner.ObjectId,zone.Slot,hit,zone));
                }
                if(zone.Nearby)Nearby.Add(new InteractionTarget(typeof(MechanicView),owner.ObjectId,zone.Slot,null,zone));
            }
        }

        internal void RegisterResident(Collider hit,InteractionZone zone) =>
            targets.Add(hit,new InteractionTarget(typeof(MechanicView),zone.Owner.ObjectId,zone.Slot,hit,zone));

        internal void Register<T>(Collider hit,int id,int slot=0,bool nearby=false,Type type=null)
        {
            var target=new InteractionTarget(typeof(T),id,slot,hit,type:type);
            targets.Add(hit,target);
            if(nearby)Nearby.Add(target);
        }
        internal void Unregister(Collider hit)
        {
            if(!targets.Remove(hit))return;
            for(int i=Nearby.Count-1;i>=0;i--)if(Nearby[i].Hit==hit)Nearby.RemoveAt(i);
        }
        internal InteractionTarget Target(Collider hit) =>
            hit && targets.TryGetValue(hit,out var target)?target:default;

        // Both point selection and host validation use the first solid obstruction.
        internal bool Visible(Worker player,Type type,int owner,int zone,Vector3 point)
        {
            if(type==typeof(FarmObject))
            {
                if(!Views.TryGetValue(owner,out var view))return false;
                InteractionZone part=null;
                foreach(var candidate in view.Zones)
                    if(candidate.Key==zone){part=candidate;break;}
                if(!part||!part.isActiveAndEnabled)return false;
                if(part.Hits.Length!=0 && view is not FishYardView)
                {
                    foreach(var collider in part.Hits)
                        if(collider.enabled&&collider.gameObject.activeInHierarchy&&
                           Clear(player,collider.bounds.center,collider,part))return true;
                    return false;
                }
            }
            if(!Physics.Linecast(player.Pos+Vector3.up*1.55f,point,out var block,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
            var target=Target(block.collider);
            return target.Id==owner&&target.OwnerType==type;
        }
        internal bool Clear(Worker player,Vector3 point,Collider allowed,InteractionZone zone)
        {
            if(!Physics.Linecast(player.Pos+Vector3.up*1.55f,point,out var block,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return true;
            return block.collider==allowed || zone && Target(block.collider).Zone==zone;
        }

        public void Tick(WorldState world,float dt,bool host,bool title=false)
        {
            if(!Root || bound==0)return;
            float seconds=title?Daylight.Postcard:world.Time;
            LevelLighting.Update(seconds);
            // Smooth only visual time between snapshots. Gameplay follows the host.
            if(host || decorClock<0 || Abs(seconds-decorClock)>1f)decorClock=seconds;
            else decorClock=Lerp(decorClock+dt,seconds,dt*4f);
            foreach(var part in scenery.Parts)part.Tick(world,decorClock,dt,host);
        }

        public void Dispose()
        {
            while(bound>0)scenery.Parts[--bound].Dispose();
            targets.Clear();Views.Clear();Nearby.Clear();
            Shader.SetGlobalVector("_VysotaAmbient",Vector4.zero);
        }
    }
}
