using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace Vysota.Net
{
    // One writer per world. Property bits come from the generator. Collections track identity
    // separately so RemoveAt never marks every following element as changed.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal sealed class EntityDelta
    {
        sealed class Layout
        {
            public readonly FieldInfo[] Fields;
            public readonly FieldInfo Identity;
            public readonly int[] Children;
            public readonly int MaskBytes;
            public Layout(Type type)
            {
                var all = Wire.Fields(type);
                Identity = all.SingleOrDefault(f => f.IsDefined(typeof(EntityIdAttribute)));
                Fields = all.Where(f => f != Identity).ToArray();
                Children = Enumerable.Range(0,Fields.Length).Where(i => Child(Fields[i].FieldType)).ToArray();
                MaskBytes = (Fields.Length + 7) / 8;
            }

            public ulong Key(object row, int index)
            {
                if (row == null) throw new InvalidDataException(Loc.Get("Net.NullEntity"));
                // Cars are addressed by their permanent one-based garage slot.
                if (Identity == null) return (ulong)index + 1;
                object id = Identity.GetValue(row);
                return id switch
                {
                    int n when n > 0 => (ulong)n,
                    ulong n when n != 0 => n,
                    _ => throw new InvalidDataException(Loc.Get("Net.BadEntityId"))
                };
            }
        }

        static readonly Dictionary<Type,Layout> layouts = new();
        static Layout Shape(Type t)
        {
            if (!layouts.TryGetValue(t,out var layout)) layouts.Add(t,layout = new Layout(t));
            return layout;
        }
        static bool Child(Type t) => typeof(ReplicaNode).IsAssignableFrom(t) ||
            typeof(IList).IsAssignableFrom(t) || t == typeof(Inventory) || t == typeof(TrackedInts);

        sealed class Membership
        {
            public Dictionary<ulong,(object Value,int Index)> Before = new(), After = new();
        }
        readonly Dictionary<IList,Membership> lists = new();
        readonly MemoryStream buffer = new();
        readonly BinaryWriter writer;

        public EntityDelta() => writer = new BinaryWriter(buffer);

        public void Reset(WorldState world)
        {
            lists.Clear();
            Track(world);
        }

        void Track(object value)
        {
            switch (value)
            {
                case ReplicaNode node:
                    node.ClearChanges();
                    var layout = Shape(node.GetType());
                    foreach (int i in layout.Children) Track(layout.Fields[i].GetValue(node));
                    break;
                case IList list:
                    var rows = new Membership();
                    lists[list] = rows;
                    var item = Shape(list.GetType().GetGenericArguments()[0]);
                    for (int i=0; i<list.Count; i++)
                    {
                        rows.Before.Add(item.Key(list[i],i),(list[i],i));
                        Track(list[i]);
                    }
                    break;
                case Inventory pack: pack.ClearChanges(); break;
                case TrackedInts counters: counters.ClearChanges(); break;
            }
        }

        public byte[] Capture(WorldState world, uint basis)
        {
            buffer.SetLength(0);
            WriteKey(basis);
            if (!WriteNode(world)) Mask(0,Shape(typeof(WorldState)).MaskBytes);
            buffer.SetLength(buffer.Position);
            return buffer.ToArray();
        }

        // The next revision is always basis + 1. Small farm IDs and early revisions cost one byte.
        void WriteKey(ulong key)
        {
            while (key >= 128)
            {
                writer.Write((byte)((key & 127) | 128));
                key >>= 7;
            }
            writer.Write((byte)key);
        }

        internal static ulong ReadKey(BinaryReader input)
        {
            ulong key=0;
            for (int shift=0; shift<64; shift+=7)
            {
                byte b=input.ReadByte();
                if (shift==63 && b>1) break;
                key |= (ulong)(b & 127) << shift;
                if (b<128) return key;
            }
            throw new InvalidDataException(Loc.Get("Net.KeyTooLong"));
        }

        void Mask(ulong bits,int bytes)
        {
            for (int i=0; i<bytes; i++) writer.Write((byte)(bits >> (8*i)));
        }
        static ulong Mask(BinaryReader reader,int bytes)
        {
            ulong mask=0;
            for (int i=0; i<bytes; i++) mask |= (ulong)reader.ReadByte() << (8*i);
            return mask;
        }

        bool WriteNode(ReplicaNode node)
        {
            var layout = Shape(node.GetType());
            ulong mask = node.DirtyFields;
            if (mask == 0 && layout.Children.Length == 0) return false;
            long start = buffer.Position;
            Mask(0,layout.MaskBytes);
            for (int i=0; i<layout.Fields.Length; i++)
            {
                var field=layout.Fields[i];
                ulong bit=1UL << i;
                if ((mask & bit) != 0)
                {
                    var value=field.GetValue(node);
                    if (Child(field.FieldType))
                    {
                        writer.Write(true); // replacement, including a nullable component
                        Track(value);
                    }
                    Wire.Write(writer,field.FieldType,value,0);
                }
                else if (Child(field.FieldType))
                {
                    long pos=buffer.Position;
                    writer.Write(false);
                    if (WriteChild(field.GetValue(node))) mask |= bit;
                    else buffer.Position=pos;
                }
            }
            node.ClearChanges();
            long end=buffer.Position;
            buffer.Position=start;
            if (mask == 0) return false;
            Mask(mask,layout.MaskBytes);
            buffer.Position=end;
            return true;
        }

        bool WriteChild(object value)
        {
            switch (value)
            {
                case ReplicaNode child: return WriteNode(child);
                case IList list: return WriteList(list);
                case Inventory bag:
                    ulong changed = bag.ChangedSlots | (bag.SelectionChanged ? 1UL<<36 : 0) | (bag.TierChanged ? 1UL<<37 : 0);
                    if (changed == 0) return false;
                    Mask(changed,5);
                    if (bag.SelectionChanged) writer.Write((byte)bag.ActiveSlot);
                    if (bag.TierChanged) writer.Write(bag.Tier);
                    for (int i=0; i<Inventory.Size; i++)
                        if ((changed & (1UL<<i)) != 0) Wire.WriteStack(writer,bag[i]);
                    bag.ClearChanges();
                    return true;
                case TrackedInts counters when counters.Changes != 0:
                    Mask(counters.Changes,(counters.Count+7)/8);
                    for (int i=0; i<counters.Count; i++)
                        if ((counters.Changes & (1UL<<i)) != 0) writer.Write(counters[i]);
                    counters.ClearChanges();
                    return true;
                default: return false;
            }
        }

        enum Op : byte { Despawn, Spawn, Update, Order }

        bool WriteList(IList list)
        {
            var type = list.GetType().GetGenericArguments()[0];
            var layout = Shape(type);
            var rows = lists[list];
            var before = rows.Before;
            var after = rows.After;
            after.Clear();
            if (list.Count>16384) throw new InvalidDataException(Loc.Get("Net.TooManyEntities"));
            int last=-1;
            bool reordered=false;
            for (int i=0;i<list.Count;i++)
            {
                ulong id=layout.Key(list[i],i);
                after.Add(id,(list[i],i));
                if (!before.TryGetValue(id,out var prior) || prior.Value!=list[i]) continue;
                reordered |= prior.Index<last;
                last=prior.Index;
            }
            long start = buffer.Position;
            writer.Write((ushort)0);
            int count=0;
            foreach (var old in before)
            {
                if (after.TryGetValue(old.Key,out var current) && current.Value == old.Value.Value) continue;
                writer.Write((byte)Op.Despawn);
                WriteKey(old.Key);
                count++;
            }
            for (int i=0;i<list.Count;i++)
            {
                var entity=(ReplicaNode)list[i];
                ulong id=layout.Key(entity,i);
                if (!before.TryGetValue(id,out var previous) || previous.Value != entity)
                {
                    writer.Write((byte)Op.Spawn);
                    writer.Write((ushort)i);
                    Wire.Write(writer,type,entity,0);
                    Track(entity);
                    count++;
                }
                else if (entity.DirtyFields != 0 || layout.Children.Length != 0)
                {
                    long pos=buffer.Position;
                    writer.Write((byte)Op.Update);
                    WriteKey(id);
                    if (WriteNode(entity)) count++;
                    else buffer.Position=pos;
                }
            }
            if (reordered)
            {
                writer.Write((byte)Op.Order);
                for (int i=0;i<list.Count;i++) WriteKey(layout.Key(list[i],i));
                count++;
            }
            rows.Before=after;
            rows.After=before;
            long end=buffer.Position;
            buffer.Position=start;
            writer.Write(checked((ushort)count));
            buffer.Position=end;
            return count>0;
        }

        // Decode into a transaction. No fields are applied until the complete packet has passed validation.
        sealed class Reader
        {
            readonly BinaryReader input;
            readonly List<Action> commit = new();
            public Reader(BinaryReader input) => this.input=input;

            public void Apply(WorldState world, ulong localId)
            {
                ReadNode(world,localId);
                if (input.BaseStream.Position!=input.BaseStream.Length) throw new InvalidDataException(Loc.Get("Net.ExtraData"));
                foreach (var apply in commit) apply();
            }

            void ReadNode(ReplicaNode node, ulong localId)
            {
                var layout=Shape(node.GetType());
                ulong mask=Mask(input,layout.MaskBytes);
                if (layout.Fields.Length<64 && mask>>layout.Fields.Length!=0) throw new InvalidDataException(Loc.Get("Net.UnknownField"));
                for (int i=0; i<layout.Fields.Length; i++)
                {
                    if ((mask & (1UL<<i)) == 0) continue;
                    var field=layout.Fields[i];
                    var type=field.FieldType;
                    if (!Child(type) || input.ReadBoolean())
                    {
                        object value=Wire.Read(input,type,0);
                        if (value==null && (typeof(IList).IsAssignableFrom(type) || type==typeof(Inventory) ||
                            type==typeof(TrackedInts) || node is WorldState && Child(type)))
                            throw new InvalidDataException(Loc.Get("Net.MissingState"));
                        if (value is IList list) ValidateList(list,localId);
                        commit.Add(() => field.SetValue(node,value));
                        continue;
                    }
                    switch (field.GetValue(node))
                    {
                        case ReplicaNode child: ReadNode(child,localId); break;
                        case IList list: ReadList(list,localId); break;
                        case Inventory bag:
                            var next=ReadBag(bag);
                            commit.Add(() => field.SetValue(node,next));
                            break;
                        case TrackedInts counters:
                            ulong changes=Mask(input,(counters.Count+7)/8);
                            if (counters.Count<64 && (changes>>counters.Count)!=0) throw new InvalidDataException();
                            for (int n=0;n<counters.Count;n++)
                            {
                                if ((changes & (1UL<<n))==0) continue;
                                int index=n, value=input.ReadInt32();
                                commit.Add(() => { counters[index]=value; counters.ClearChanges(); });
                            }
                            break;
                        default: throw new InvalidDataException(Loc.Get("Net.MissingComponent"));
                    }
                }
            }

            Inventory ReadBag(Inventory current)
            {
                ulong mask=Mask(input,5);
                if (mask >> 38 != 0) throw new InvalidDataException();
                int slot=(mask & (1UL<<36))!=0 ? input.ReadByte() : current.ActiveSlot;
                int tier=(mask & (1UL<<37))!=0 ? input.ReadInt32() : current.Tier;
                Span<ItemStack> cells=stackalloc ItemStack[Inventory.Size];
                for(int i=0;i<cells.Length;i++)
                    cells[i]=(mask & (1UL<<i))==0 ? current[i] : Wire.ReadStack(input);
                return Inventory.Restore(tier,cells,slot);
            }

            void ReadList(IList list, ulong localId)
            {
                var type=list.GetType().GetGenericArguments()[0];
                var layout=Shape(type);
                int count=input.ReadUInt16();
                if (count>32768) throw new InvalidDataException(Loc.Get("Net.ChangeCount"));
                var items=new ArrayList(list);
                var keys=new Dictionary<ulong,object>();
                for(int i=0;i<items.Count;i++) keys.Add(layout.Key(items[i],i),items[i]);
                bool changed=false;
                var touched=new HashSet<ulong>();
                for (int i=0; i<count; i++)
                {
                    var op=(Op)input.ReadByte();
                    if (op==Op.Order)
                    {
                        if (i!=count-1) throw new InvalidDataException(Loc.Get("Net.EntityOrder"));
                        var seen=new HashSet<ulong>();
                        for (int n=0;n<items.Count;n++)
                        {
                            ulong id=ReadKey(input);
                            if (!seen.Add(id) || !keys.TryGetValue(id,out var item))
                                throw new InvalidDataException(Loc.Get("Net.EntityOrder"));
                            items[n]=item;
                        }
                        changed=true;
                        continue;
                    }
                    if(op==Op.Spawn)
                    {
                        int index=input.ReadUInt16();
                        var entity=Wire.Read(input,type,0);
                        if(index>items.Count || items.Count>=16384) throw new InvalidDataException(Loc.Get("Net.EntityPosition"));
                        if (entity is Worker worker && worker.Pack==null) throw new InvalidDataException(Loc.Get("Net.MissingPack"));
                        keys.Add(layout.Key(entity,index),entity);
                        items.Insert(index,entity);
                        changed=true;
                        continue;
                    }
                    ulong key=ReadKey(input);
                    if(!keys.TryGetValue(key,out var current) || !touched.Add(key))
                        throw new InvalidDataException(Loc.Get("Net.InvalidEntity"));
                    if(op==Op.Despawn)
                    {
                        if(type==typeof(Worker) && key==localId) throw new InvalidDataException(Loc.Get("Net.LocalRemoved"));
                        items.Remove(current);
                        keys.Remove(key);
                        changed=true;
                    }
                    else if(op==Op.Update) ReadNode((ReplicaNode)current,localId);
                    else throw new InvalidDataException(Loc.Get("Net.EntityOperation"));
                }
                if (type==typeof(Worker) && !keys.ContainsKey(localId)) throw new InvalidDataException(Loc.Get("Net.MissingWorker"));
                if(changed) commit.Add(() => { list.Clear(); foreach (var row in items) list.Add(row); });
            }
        }

        static void ValidateList(IList list, ulong localId)
        {
            var type=list.GetType().GetGenericArguments()[0];
            var layout=Shape(type);
            var keys=new HashSet<ulong>();
            for(int i=0;i<list.Count;i++)
                if(!keys.Add(layout.Key(list[i],i))) throw new InvalidDataException(Loc.Get("Net.DuplicateEntity"));
            if(type==typeof(Worker) && !keys.Contains(localId)) throw new InvalidDataException(Loc.Get("Net.MissingWorker"));
        }

        public static void Validate(WorldState w, ulong localId)
        {
            if (w?.Workers == null || w.Cars == null || w.Cars.Count == 0 || w.Nursery?.Pens == null ||
                w.Sites == null || w.Beasts == null || w.Workers.Exists(p=>p?.Pack == null))
                throw new InvalidDataException(Loc.Get("Net.PartialSnapshot"));
            FarmLayout.CheckWorld(w);
            ValidateList(w.Workers,localId);
            ValidateList(w.Cars,localId);
            ValidateList(w.BusRuns,localId);
            ValidateList(w.Sites,localId);
            ValidateList(w.Objects,localId);
            ValidateList(w.Beasts,localId);
            ValidateList(w.Nursery.Pens,localId);
            ValidateList(w.Works.Buildings,localId);
            ValidateList(w.Fishery.Batches,localId);
        }

        public static void Apply(BinaryReader input, WorldState world, ulong localId) =>
            new Reader(input).Apply(world,localId);
    }
}
