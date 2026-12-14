using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Vysota.Net
{
    // Bounded value trees. No type names from the wire, no polymorphic object materialization.
    public static class Wire
    {
        public const int MaxBytes=384*1024;
        static readonly Dictionary<Type,FieldInfo[]> Cache=new Dictionary<Type,FieldInfo[]>();
        internal static string Name(FieldInfo field) =>
            field.GetCustomAttribute<ReplicatedAttribute>()?.Key ?? field.Name.TrimStart('_');

        internal static FieldInfo[] Fields(Type t)
        {
            if(Cache.TryGetValue(t,out var result)) return result;
            var fields=t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            var tagged=fields.Where(f=>f.IsDefined(typeof(NetworkAttribute))).ToArray();
            if (typeof(ReplicaNode).IsAssignableFrom(t))
                result = fields.Where(f => f.IsDefined(typeof(ReplicatedAttribute)) || f.IsDefined(typeof(EntityIdAttribute)))
                    .OrderBy(Name, StringComparer.Ordinal).ToArray();
            else if(tagged.Length!=0)
            {
                if(tagged.GroupBy(f=>f.GetCustomAttribute<NetworkAttribute>().Order).Any(g=>g.Count()>1))
                    throw new InvalidDataException(t.Name+" duplicate field ID");
                result=tagged.OrderBy(f=>f.GetCustomAttribute<NetworkAttribute>().Order).ToArray();
            }
            else result=fields.Where(f=>f.IsPublic&&!f.IsNotSerialized).OrderBy(f=>f.Name,StringComparer.Ordinal).ToArray();
            if ((result.Length == 0 && !typeof(IRpcMessage).IsAssignableFrom(t)) || t.IsAbstract || t.IsInterface)
                throw new NotSupportedException(t.FullName);
            return Cache[t]=result;
        }
        public static byte[] Encode<T>(T value) => Encode(typeof(T),value);
        public static byte[] Encode(Type type, object value)
        {
            using var s=new MemoryStream(256);
            using var b=new BinaryWriter(s);
            Write(b,type,value,0);
            if(s.Length>MaxBytes) throw new InvalidDataException("Слишком большой пакет");
            return s.ToArray();
        }
        public static IServerCall RoundTrip(IServerCall call) =>
            (IServerCall)Decode(call.GetType(), Encode(call.GetType(),call), 0);
        public static T Decode<T>(byte[] data) => (T)Decode(typeof(T),data,0);
        public static object Decode(Type t,byte[] data,int start,bool legacy=false)
        {
            if(data.Length>MaxBytes) throw new InvalidDataException();
            using var s=new MemoryStream(data,start,data.Length-start,false);
            using var b=new BinaryReader(s);
            object o=Read(b,t,0,legacy);
            if(s.Position!=s.Length) throw new InvalidDataException("Лишние данные");
            return o;
        }
        internal static void Write(BinaryWriter b,Type t,object o,int d)
        {
            if(d>32) throw new InvalidDataException("Cyclic object?");
            if(t==typeof(int)){b.Write((int)o);return;}
            if(t==typeof(ulong)){b.Write((ulong)o);return;}
            if(t==typeof(float)){b.Write((float)o);return;}
            if(t==typeof(bool)){b.Write((bool)o);return;}
            if(t==typeof(byte)){b.Write((byte)o);return;}
            if(t==typeof(short)){b.Write((short)o);return;}
            if(t==typeof(ushort)){b.Write((ushort)o);return;}
            if(t==typeof(uint)){b.Write((uint)o);return;}
            if(t==typeof(double)){b.Write((double)o);return;}
            if(t==typeof(long)){b.Write((long)o);return;}
            if(t==typeof(ItemStack)){WriteStack(b,(ItemStack)o);return;}
            if(t==typeof(Vector3)){var v=(Vector3)o;b.Write(v.x);b.Write(v.y);b.Write(v.z);return;}
            if(t.IsEnum){var u=Enum.GetUnderlyingType(t); Write(b,u,Convert.ChangeType(o,u),d+1);return;}
            if(!t.IsValueType){b.Write(o!=null); if(o==null)return;}
            if(t==typeof(Inventory))
            {
                var bag=(Inventory)o;
                b.Write(bag.Tier);
                b.Write((byte)Inventory.Size);
                for(int i=0;i<Inventory.Size;i++)WriteStack(b,bag[i]);
                b.Write((byte)bag.ActiveSlot);
                return;
            }
            if(t==typeof(string)){b.Write((string)o);return;}
            if(t==typeof(byte[])){var a=(byte[])o;b.Write(a.Length);b.Write(a);return;}
            if(o is TrackedInts counters)
            {
                b.Write((ushort)counters.Count);
                foreach(int value in counters)b.Write(value);
                return;
            }
            if(o is IList list)
            {
                if(list.Count>16384) throw new InvalidDataException();
                b.Write((ushort)list.Count);
                var e=t.IsArray?t.GetElementType():t.GetGenericArguments()[0];
                foreach(var x in list) Write(b,e,x,d+1);
                return;
            }
            foreach(var f in Fields(t)) Write(b,f.FieldType,f.GetValue(o),d+1);
        }
        internal static void WriteStack(BinaryWriter b, ItemStack stack)
        {
            b.Write((ushort)stack.Id);
            if(stack.Empty)return;
            b.Write(stack.Count);
            b.Write(stack.Level);
        }
        internal static ItemStack ReadStack(BinaryReader b)
        {
            var id=(ItemId)b.ReadUInt16();
            return id==ItemId.None ? default : new ItemStack(id,b.ReadInt32(),b.ReadInt32());
        }

        internal static object Read(BinaryReader b,Type t,int d,bool legacy=false)
        {
            if(d>32) throw new InvalidDataException();
            if(t==typeof(int))return b.ReadInt32();
            if(t==typeof(ulong))return b.ReadUInt64();
            if(t==typeof(float))return b.ReadSingle();
            if(t==typeof(bool))return b.ReadBoolean();
            if(t==typeof(byte))return b.ReadByte();
            if(t==typeof(short))return b.ReadInt16();
            if(t==typeof(ushort))return b.ReadUInt16();
            if(t==typeof(uint))return b.ReadUInt32();
            if(t==typeof(double))return b.ReadDouble();
            if(t==typeof(long))return b.ReadInt64();
            if(t==typeof(ItemStack))return ReadStack(b);
            if(t==typeof(Vector3))return new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
            if(t.IsEnum)return Enum.ToObject(t,Read(b,Enum.GetUnderlyingType(t),d+1,legacy));
            if(!t.IsValueType&&!b.ReadBoolean())return null;
            if(t==typeof(Inventory))
            {
                int tier=b.ReadInt32();
                if(b.ReadByte()!=Inventory.Size)throw new InvalidDataException("Неверный размер рюкзака");
                Span<ItemStack> slots=stackalloc ItemStack[Inventory.Size];
                for(int i=0;i<slots.Length;i++)slots[i]=ReadStack(b);
                return Inventory.Restore(tier,slots,b.ReadByte());
            }
            if(t==typeof(string))return b.ReadString();
            if(t==typeof(byte[])){
                int n=b.ReadInt32();
                if(n<0||n>b.BaseStream.Length-b.BaseStream.Position)throw new InvalidDataException();
                return b.ReadBytes(n);
            }
            if(t==typeof(TrackedInts))
            {
                var counters=new TrackedInts(b.ReadUInt16());
                for(int i=0;i<counters.Length;i++)counters[i]=b.ReadInt32();
                counters.ClearChanges();
                return counters;
            }
            if(typeof(IList).IsAssignableFrom(t))
            {
                int n=b.ReadUInt16();
                if(n>16384)throw new InvalidDataException();
                var e=t.IsArray?t.GetElementType():t.GetGenericArguments()[0];
                var list=t.IsArray?(IList)Array.CreateInstance(e,n):(IList)Activator.CreateInstance(t);
                for(int i=0;i<n;i++){
                    var item=Read(b,e,d+1,legacy);
                    if(t.IsArray)list[i]=item;else list.Add(item);
                }
                return list;
            }
            object result=Activator.CreateInstance(t);
            var fields=legacy && result is ReplicaNode ? LegacyFields.For(t) : Fields(t);
            foreach(var f in fields)f.SetValue(result,Read(b,f.FieldType,d+1,legacy));
            return result;
        }
    }
}
