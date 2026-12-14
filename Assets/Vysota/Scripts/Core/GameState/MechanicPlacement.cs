using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vysota
{
    [ReplicatedEntity]
    public sealed partial class MechanicPoint
    {
        [Replicated] private string _Key;
        [Replicated] private FarmAnchor _Local;
    }

    // Only the immutable configuration is shared by sessions. Runtime state belongs to FarmObject.
    [ReplicatedEntity]
    public sealed partial class MechanicPlacement
    {
        [Replicated] private uint _Kind;
        [Replicated] private FarmAnchor _Frame;
        [Replicated] private float _Radius;
        [Replicated] private FarmMechanic _Settings;
        [Replicated] private List<MechanicPoint> _Points=new();
        [Replicated] private List<InteractionBinding> _Bindings=new();

        public static MechanicPlacement For<T>(FarmAnchor at,float radius,T settings=null) where T:FarmMechanic,new()
        {
            settings??=new T();
            var place=new MechanicPlacement { Kind=settings.Kind,Frame=at,Radius=radius,Settings=settings };
            settings.DefaultBindings(place.Bindings);
            return place;
        }

        public void AddPoint(string key,Vector3 position,float yaw=0) =>
            Points.Add(new MechanicPoint {Key=key,Local=FarmAnchor.At(Frame.Local(position),yaw-Frame.Yaw)});

        public FarmAnchor Point(string key)
        {
            var point=Points.Find(p=>p.Key==key)?.Local??throw new InvalidOperationException("Missing point "+key);
            return FarmAnchor.At(Frame.World(point.Pos),Frame.Yaw+point.Yaw);
        }

        public InteractionBinding Binding(int zone,int action)
        {
            foreach(var binding in Bindings)
                if(binding.Zone==zone&&binding.Action==action)return binding;
            return null;
        }
        public float Reach(InteractionBinding binding) =>
            binding.Range>0?binding.Range:WorldQuery.Reach+(Settings.Landmark?0:Radius);

        internal bool Covers(Vector3 at,float margin) => Settings.Covers(this,at,margin);

        internal void Validate()
        {
            if(Settings==null||Settings.Kind!=Kind||Frame==null||!Farm.Finite(Frame.Yaw)||!Farm.Finite(Radius)||
                Radius<0||Points==null||Bindings==null)throw new InvalidOperationException("Invalid object settings");
            var keys=new HashSet<string>();
            foreach(var point in Points)
                if(point?.Local==null||string.IsNullOrEmpty(point.Key)||!keys.Add(point.Key)||
                    !Farm.Finite(point.Local.Pos.sqrMagnitude)||!Farm.Finite(point.Local.Yaw))
                    throw new InvalidOperationException("Invalid or duplicate point "+point?.Key);
            var actions=new HashSet<(int,int)>();
            foreach(var binding in Bindings)
            {
                if(binding==null||binding.Zone<=0||!actions.Add((binding.Zone,binding.Action))||
                    !Farm.Finite(binding.Range)||binding.Range<0||!Farm.Finite(binding.Offset.sqrMagnitude)||
                    !Settings.Supports(binding.Action)||!Settings.ValidSlot(this,binding))
                    throw new InvalidOperationException("Invalid interaction zone at "+Frame.Pos);
            }
            Settings.Validate(this);
        }
    }

    [ReplicatedEntity]
    public sealed partial class InteractionBinding
    {
        [Replicated] private int _Zone,_Action,_Slot;
        [Replicated] private float _Range;
        [Replicated] private Vector3 _Offset;
        public static InteractionBinding At(int action,int zone=1,int slot=0,float range=0) =>
            new() {Action=action,Zone=zone,Slot=slot,Range=range};
    }
}
