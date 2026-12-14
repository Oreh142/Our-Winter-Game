using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;

namespace Vysota.Net
{
    public enum Side { Host, Client }
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RpcAttribute : Attribute
    {
        public readonly ushort Id;
        public readonly Side Receiver;
        public RpcAttribute(ushort id, Side receiver){Id=id;Receiver=receiver;}
    }

    // IDs scope calls to a network object. Only explicitly registered methods can be invoked.
    public sealed class RpcBus
    {
        public const ushort Protocol=0x560C;
        readonly Dictionary<(uint,ushort), (object target,MethodInfo method,Type payload)> routes=new();
        public void Register(uint objectId,object receiver,Side side)
        {
            foreach(var m in receiver.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
            {
                var a=m.GetCustomAttribute<RpcAttribute>();
                if(a==null||a.Receiver!=side)continue;
                var args=m.GetParameters();
                if(args.Length!=2||args[0].ParameterType!=typeof(ulong))throw new InvalidOperationException(m.Name);
                routes.Add((objectId,a.Id),(receiver,m,args[1].ParameterType));
            }
        }
        public static byte[] Frame<T>(uint objectId,ushort method,T data)
        {
            var payload=Wire.Encode(data);
            using var s=new MemoryStream(8+payload.Length);
            using var b=new BinaryWriter(s);
            b.Write(Protocol);b.Write(objectId);b.Write(method);b.Write(payload);
            return s.ToArray();
        }
        public void Receive(ulong sender,byte[] bytes)
        {
            if(bytes.Length<8||BitConverter.ToUInt16(bytes,0)!=Protocol)throw new InvalidDataException("Версии игры различаются");
            var key=(BitConverter.ToUInt32(bytes,2),BitConverter.ToUInt16(bytes,6));
            if(!routes.TryGetValue(key,out var h))throw new InvalidDataException("Неизвестный RPC");
            h.method.Invoke(h.target,new object[]{sender,Wire.Decode(h.payload,bytes,8)});
        }
    }
}
