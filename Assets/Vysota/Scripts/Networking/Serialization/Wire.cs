using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Vysota.Net
{
    // Bounded value trees. A mechanic tag can select only a factory compiled into this build.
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
            if ((result.Length == 0 && !typeof(IRpcMessage).IsAssignableFrom(t) && !typeof(FarmMechanic).IsAssignableFrom(t)) || t.IsAbstract || t.IsInterface)
                throw new NotSupportedException(t.FullName);
            return Cache[t]=result;
        }
        public static byte[] Encode<T>(T value) => Encode(typeof(T),value);
        public static byte[] Encode(Type type, object value)
        {
            using var s=new MemoryStream(256);
            using var b=new BinaryWriter(s);
            Write(b,type,value,0);
            if(s.Length>MaxBytes) throw new InvalidDataException(Loc.Get("Net.PacketTooLarge"));
            return s.ToArray();
        }
        public static IServerCall RoundTrip(IServerCall call) =>
            (IServerCall)Decode(call.GetType(), Encode(call.GetType(),call), 0);
        public static T Decode<T>(byte[] data) => (T)Decode(typeof(T),data,0);
        public static T DecodeLegacy<T>(byte[] data,int version) => (T)Decode(typeof(T),data,0,version);
        public static object Decode(Type t,byte[] data,int start,int legacy=0)
        {
            if(data.Length>MaxBytes) throw new InvalidDataException();
            using var s=new MemoryStream(data,start,data.Length-start,false);
            using var b=new BinaryReader(s);
            object o=Read(b,t,0,legacy);
            if(s.Position!=s.Length) throw new InvalidDataException(Loc.Get("Net.ExtraData"));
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
            if(t==typeof(FarmMechanic))
            {
                var state=(FarmMechanic)o;
                b.Write(state.Kind);
                b.Write(state.StateSchema);
                t=state.GetType();
            }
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

        static FarmLayout ReadLayout(BinaryReader b,int d,int version)
        {
            List<T> List<T>() => (List<T>)Read(b,typeof(List<T>),d+1,version);
            var bays=List<FarmAnchor>();
            var benches=List<BenchSpot>();
            var objects=version==14?new List<MechanicPlacement>():List<MechanicPlacement>();
            var stations=List<FarmAnchor>();
            var wells=List<FarmAnchor>();
            var yards=List<HomeYard>();
            var layout=new FarmLayout();
            layout.Objects.AddRange(benches.Where(v=>v.Lookout).Select(Bench.Place));
            layout.Objects.AddRange(bays.Select(ParkingBay.Place));
            layout.Objects.AddRange(wells.Select(Well.Place));
            layout.Objects.AddRange(stations.Select(RailwayStation.Place));
            layout.Objects.AddRange(benches.Where(v=>!v.Lookout).Select(Bench.Place));
            layout.Objects.AddRange(yards.Select(FishYard.Place));
            layout.Objects.AddRange(objects);
            return layout;
        }

        static Worker ReadWorker(BinaryReader b,int d,int version)
        {
            var worker=new Worker();
            var fields=Fields(typeof(Worker)).Where(f=>!Name(f).StartsWith("Activity",StringComparison.Ordinal)
                &&Name(f)!="OwnerId"&&Name(f)!=nameof(Worker.Steering)
                &&Name(f)!=nameof(Worker.Emote)&&Name(f)!=nameof(Worker.EmoteTime)).ToDictionary(Name);
            var retired=new Dictionary<string,Type> {
                {"Flying",typeof(bool)},{"Tractor",typeof(bool)},{"Seat",typeof(int)},
                {"RailSeat",typeof(int)},{"RailDepot",typeof(int)},{"WellId",typeof(int)}
            };
            foreach(string key in fields.Keys.Concat(retired.Keys).OrderBy(n=>n,StringComparer.Ordinal))
            {
                if(fields.TryGetValue(key,out var field))field.SetValue(worker,Read(b,field.FieldType,d+1,version));
                else Read(b,retired[key],d+1,version);
            }
            // A previous shift never keeps a player attached to furniture or a moving vehicle.
            worker.Depth=worker.FallTime=worker.SlideLeft=0;
            worker.SlideFrom=0;worker.FullBucket=worker.Passenger=false;worker.Car=0;
            if(Mathf.Abs(worker.Pos.y)>.08f)worker.Pos=Farm.Spawn;
            return worker;
        }

        internal static object Read(BinaryReader b,Type t,int d,int legacy=0)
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
            if(t.IsEnum)return Enum.ToObject(t,Read(b,Enum.GetUnderlyingType(t),d+1));
            if(!t.IsValueType&&!b.ReadBoolean())return null;
            if(t==typeof(Inventory))
            {
                int tier=b.ReadInt32();
                if(b.ReadByte()!=Inventory.Size)throw new InvalidDataException(Loc.Get("Net.PackSize"));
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
            object result;
            if(t==typeof(FarmMechanic))
            {
                var state=MechanicCatalog.Create(b.ReadUInt32());
                if(state.StateSchema!=b.ReadUInt32())throw new InvalidDataException(Loc.Get("Net.SchemaChanged"));
                result=state;
                t=state.GetType();
            }
            else result=Activator.CreateInstance(t);
            if(legacy is 14 or 15)
            {
                if(t==typeof(FarmLayout))return ReadLayout(b,d,legacy);
                if(t==typeof(Worker))return ReadWorker(b,d,legacy);
            }
            foreach(var f in Fields(t))
            {
                if(legacy is >=14 and <=24&&t==typeof(WorldState)&&Name(f)==nameof(WorldState.SupplyReturns))continue;
                if(legacy is >=14 and <=22&&(
                    t==typeof(FarmWorks)&&Name(f)==nameof(FarmWorks.Livery)||
                    t==typeof(Beast)&&Name(f) is nameof(Beast.RaidTarget) or nameof(Beast.Loot)||
                    t==typeof(FarmTrade)&&Name(f)==nameof(FarmTrade.Raiders)))continue;
                if(legacy is >=14 and <=23&&t==typeof(Worker)&&Name(f) is nameof(Worker.Emote) or nameof(Worker.EmoteTime))continue;
                if(legacy is >=14 and <=23&&t==typeof(WorldState)&&Name(f) is nameof(WorldState.CapySpot) or nameof(WorldState.CapyClock))continue;
                if(legacy is >=14 and <=21&&t==typeof(WorldState)&&
                    Name(f) is nameof(WorldState.Nudges) or nameof(WorldState.Horns) or nameof(WorldState.Trails))continue;
                if(legacy is >=14 and <=20&&t==typeof(Worker)&&Name(f)==nameof(Worker.Steering))continue;
                if(legacy is >=14 and <=18&&t==typeof(FarmWorks)&&Name(f) is "Meadow" or "Equipment")continue;
                if(legacy is >=14 and <=17 && t==typeof(WorldState) && Name(f) is "Trade" or "Works" or "Fishery")continue;
                if(legacy is >=14 and <=16&&t==typeof(WorldState)&&Name(f)=="BusRuns")continue;
                if(legacy==14&&t==typeof(WorldState)&&Name(f)=="Objects")continue;
                if(legacy is 14 or 15&&t==typeof(MechanicPlacement)&&Name(f) is "Settings" or "Bindings" or "Points")continue;
                f.SetValue(result,Read(b,f.FieldType,d+1,legacy));
            }
            if(legacy is 14 or 15&&result is MechanicPlacement placement)
            {
                placement.Settings=MechanicCatalog.Create(placement.Kind);
                placement.Settings.DefaultBindings(placement.Bindings);
            }
            return result;
        }
    }
}
