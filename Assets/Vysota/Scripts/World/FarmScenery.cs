using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Vysota
{
    [DisallowMultipleComponent]
    public sealed class FarmScenery : MonoBehaviour
    {
        readonly Dictionary<Type,SceneryPart[]> groups=new();
        internal SceneryPart[] Parts { get; private set; }
        public FarmLayout Layout { get; private set; }

        public T[] All<T>() where T:SceneryPart
        {
            if(!groups.TryGetValue(typeof(T),out var values))
                groups.Add(typeof(T),values=Parts.OfType<T>().ToArray());
            return (T[])values;
        }
        public T One<T>() where T:SceneryPart
        {
            var group=All<T>();
            if(group.Length!=1)throw new InvalidOperationException($"{name} · {typeof(T).Name} × {group.Length}");
            return group[0];
        }

        public void Prepare()
        {
            if(Layout!=null)return;
            var layout=new FarmLayout();
            Parts=GetComponentsInChildren<SceneryPart>(true)
                .OrderBy(p=>p.PriorityOrder)
                .ThenBy(p=>p.transform.position.x).ThenBy(p=>p.transform.position.z)
                .ThenBy(p=>p.transform.position.y).ToArray();
            groups.Clear();
            foreach(var part in Parts)part.Collect(layout);
            layout.Validate();
            Layout=layout;
        }
    }
}
