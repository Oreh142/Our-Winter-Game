using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;

namespace Vysota.Net
{
    // IDs scope calls to a network object. Only explicitly registered methods can be invoked.
    public sealed class RpcBus
    {
        public const ushort Protocol=0x560D;
        readonly Dictionary<(uint,ushort), Action<ulong,byte[]>> routes=new();

        public void Register<T>(uint key, ushort method, Action<ulong,T> receive)
        {
            routes.Add((key,method),(sender,bytes) => receive(sender,(T)Wire.Decode(typeof(T),bytes,8)));
        }
        public void Register(uint objectId,object receiver,Side side)
        {
            foreach(var m in receiver.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
            {
                var a=m.GetCustomAttribute<RpcAttribute>();
                if(a==null||a.Receiver!=side)continue;
                var args=m.GetParameters();
                if(args.Length!=2||args[0].ParameterType!=typeof(ulong))throw new InvalidOperationException(m.Name);
                routes.Add((objectId,a.Id),(peer,data) =>
                    m.Invoke(receiver,new object[] {peer, Wire.Decode(args[1].ParameterType,data,8)}));
            }
        }
        public static byte[] Frame<T>(uint objectId,ushort method,T data)
        {
            var payload = data is IRpcMessage rpc ? Wire.Encode(rpc.GetType(),rpc) : Wire.Encode(data);
            if (payload.Length > Wire.MaxBytes - 8) throw new InvalidDataException("Слишком большой пакет");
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
            h(sender,bytes);
        }
    }
}
