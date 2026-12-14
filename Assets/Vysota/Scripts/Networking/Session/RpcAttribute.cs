using System;

namespace Vysota.Net
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RpcAttribute : Attribute
    {
        public readonly ushort Id;
        public readonly Side Receiver;
        public RpcAttribute(ushort id, Side receiver){Id=id;Receiver=receiver;}
    }
}
