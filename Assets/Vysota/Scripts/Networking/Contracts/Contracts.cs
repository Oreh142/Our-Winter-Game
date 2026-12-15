using System;

namespace Vysota
{
    // Keys are local to the declaring type. Pin the original key when renaming a member.
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ServerRpcAttribute : Attribute
    {
        public string Key { get; set; }
        public Access Access { get; set; } = Access.Ground;
        public bool Batch { get; set; }
    }

    [Flags]
    public enum Access
    {
        Ground = 1, Flying = 2, Bench = 4, Tractor = 8, Rail = 16, Well = 32,
        Line = 64, Hooked = 128, Falling = 256, Interacting = 512, Bus = 1024,
        Mobile = Ground | Flying, Crew = Mobile | Bench, Free = Crew | Tractor,
        Alive = Free | Rail | Well | Line | Hooked | Falling | Interacting
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ClientRpcAttribute : Attribute
    {
        public string Key { get; set; }
    }

    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ReplicatedEntityAttribute : Attribute
    {
        public string Key { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class ReplicatedAttribute : Attribute
    {
        public string Key { get; set; }
    }

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class EntityIdAttribute : Attribute { }

    // Only the generated properties write these bits. They are never serialized.
    [Serializable]
    public abstract class ReplicaNode
    {
        [field: NonSerialized] public ulong DirtyFields { get; private set; }
        protected void Mark(int bit) => DirtyFields |= 1UL << bit;
        public void ClearChanges() => DirtyFields = 0;
    }
}
