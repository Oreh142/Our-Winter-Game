using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace Vysota.Net
{
    // An annotated type is opt-in. Plain data types use all public fields in ordinal order.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class NetworkAttribute : Attribute
    {
        public readonly int Order;
        public NetworkAttribute(int order) => Order=order;
    }

    // Bounded value trees. No type names from the wire, no polymorphic object materialization.
    public static class Wire
    {
        public const int MaxBytes=384*1024;
        static readonly Dictionary<Type,FieldInfo[]> Cache=new Dictionary<Type,FieldInfo[]>();
        static FieldInfo[] Fields(Type t)
        {
            if(Cache.TryGetValue(t,out var result)) return result;
            var fields=t.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            var tagged=fields.Where(f=>f.IsDefined(typeof(NetworkAttribute))).ToArray();
            if(tagged.Length!=0)
            {
                if(tagged.GroupBy(f=>f.GetCustomAttribute<NetworkAttribute>().Order).Any(g=>g.Count()>1))
                    throw new InvalidDataException(t.Name+" duplicate field ID");
                result=tagged.OrderBy(f=>f.GetCustomAttribute<NetworkAttribute>().Order).ToArray();
            }
            else result=fields.Where(f=>f.IsPublic&&!f.IsNotSerialized).OrderBy(f=>f.Name,StringComparer.Ordinal).ToArray();
            if(result.Length==0||t.IsAbstract||t.IsInterface) throw new NotSupportedException(t.FullName);
            return Cache[t]=result;
        }
        public static byte[] Encode<T>(T value)
        {
            using var s=new MemoryStream(256);
            using var b=new BinaryWriter(s);
            Write(b,typeof(T),value,0);
            if(s.Length>MaxBytes) throw new InvalidDataException("Слишком большой пакет");
            return s.ToArray();
        }
        public static T Decode<T>(byte[] data) => (T)Decode(typeof(T),data,0);
        public static object Decode(Type t,byte[] data,int start) => Decode(t,data,start,0);
        public static T DecodeV0B<T>(byte[] data) => (T)Decode(typeof(T),data,0,11);
        static object Decode(Type t,byte[] data,int start,int format)
        {
            if(data.Length>MaxBytes) throw new InvalidDataException();
            using var s=new MemoryStream(data,start,data.Length-start,false);
            using var b=new BinaryReader(s);
            object o=Read(b,t,0,format);
            if(s.Position!=s.Length) throw new InvalidDataException("Лишние данные");
            return o;
        }
        static void Write(BinaryWriter b,Type t,object o,int d)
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
        static void WriteStack(BinaryWriter b, ItemStack stack)
        {
            b.Write((ushort)stack.Id);
            if(stack.Empty)return;
            b.Write(stack.Count);
            b.Write(stack.Level);
        }
        static ItemStack ReadStack(BinaryReader b)
        {
            var id=(ItemId)b.ReadUInt16();
            return id==ItemId.None ? default : new ItemStack(id,b.ReadInt32(),b.ReadInt32());
        }

        // Old saves stored the public fields in ordinal order.
        static readonly HashSet<string> oldWorker=new(){ "AttackCd","Hp","HurtCd","Id","Name","Pitch","Pos","Respawn","Water","Yaw" };
        static readonly HashSet<string> oldFarm=new(){ "Beasts","BossOrder","Bosses","Day","Dispatch","Fertilizer","Harvest","Iron","Kills","Money",
            "NextId","Notice","NoticeId","Orders","Phase","Seed","Seeds","SickleLevel","Sites","Time","Wave","Wood","Workers" };
        public static WorldState DecodeOldFarm(byte[] data,int format)
        {
            if(data.Length>MaxBytes)throw new InvalidDataException();
            using var s=new MemoryStream(data,false);
            using var b=new BinaryReader(s);
            var state=(LegacyFarm)Read(b,typeof(LegacyFarm),0,format);
            if(state==null||s.Position!=s.Length)throw new InvalidDataException("Ошибка старого сохранения");
            return state.Convert();
        }
        static object Read(BinaryReader b,Type t,int d,int legacy=0)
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
                int tier=b.ReadInt32(), count=b.ReadByte();
                if(count>Inventory.Size)throw new InvalidDataException("Слишком много ячеек");
                Span<ItemStack> slots=stackalloc ItemStack[Inventory.Size];
                slots.Clear();
                for(int i=0;i<count;i++)slots[i]=ReadStack(b);
                if(legacy!=11)return Inventory.Restore(tier,slots,b.ReadByte());
                if(count!=24)throw new InvalidDataException("Старая сетка рюкзака повреждена");
                var bag=Inventory.Restore(tier,slots);
                if(!bag.TryAdd(ItemId.WateringCan))throw new InvalidDataException("Не удалось добавить лейку");
                bag.TrySelect(bag.Find(ItemId.Sickle));
                return bag;
            }
            if(t==typeof(string))return b.ReadString();
            if(t==typeof(byte[])){
                int n=b.ReadInt32();
                if(n<0||n>b.BaseStream.Length-b.BaseStream.Position)throw new InvalidDataException();
                return b.ReadBytes(n);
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
            foreach(var f in Fields(t)){
                if(legacy is >0 and <=10&&t==typeof(Worker)&&f.Name==nameof(Worker.Pack))continue;
                if(legacy is >0 and <=8){
                    if(t==typeof(LegacyFarm)&&f.Name is nameof(LegacyFarm.Saplings) or nameof(LegacyFarm.Workshop))continue;
                    if(t==typeof(Site)&&f.Name is nameof(Site.Tank) or nameof(Site.Table) or nameof(Site.Cuts))continue;
                    if(t==typeof(Beast)&&f.Name==nameof(Beast.Storm))continue;
                    if(t==typeof(Worker)&&f.Name==nameof(Worker.Bumped))continue;
                }
                if(legacy is >0 and <=7){
                    if(t==typeof(LegacyFarm)&&f.Name==nameof(LegacyFarm.Nursery))continue;
                    if(t==typeof(ParkedCar)&&f.Name is "Style" or "BaseIsland")continue;
                    if(t==typeof(Worker)&&f.Name is "Speaking" or "SlideFrom" or "SlideLeft")continue;
                }
                if(legacy is >0 and <=6){
                    if(t==typeof(ParkedCar)&&f.Name is not ("Pos" or "Yaw"))continue;
                    if(t==typeof(Worker)&&f.Name is "Tractor" or "WellId" or "Depth" or "FullBucket" or "Snag" or "HookedBy" or "Struggles" or "Grace" or "LineTime" or "DropSpeed")continue;
                    if(t==typeof(LegacyFarm)&&f.Name is "Slots" or "Islands" or "Tractor" or "Career")continue;
                }
                if(legacy!=0 && legacy<=5 && ((t==typeof(LegacyFarm)&&f.Name==nameof(LegacyFarm.Cars)) ||
                    (t==typeof(Worker)&&f.Name is nameof(Worker.Seat) or nameof(Worker.Car) or nameof(Worker.RailSeat) or nameof(Worker.FallTime) or nameof(Worker.Passenger) or nameof(Worker.Fan))))continue;
                if(legacy==4&&((t==typeof(LegacyFarm)&&(f.Name==nameof(LegacyFarm.Incursion)||f.Name==nameof(LegacyFarm.Tamed)))||
                    (t==typeof(Worker)&&f.Name==nameof(Worker.Ride))))continue;
                if(legacy==3&&((t==typeof(LegacyFarm)&&!oldFarm.Contains(f.Name))||(t==typeof(Worker)&&!oldWorker.Contains(f.Name))))continue;
                f.SetValue(result,Read(b,f.FieldType,d+1,legacy));
            }
            return result;
        }
    }
}
