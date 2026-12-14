using System;
using System.Collections.Generic;
using System.IO;

namespace Vysota.Net
{
    internal sealed class WorldReplication
    {
        readonly Dictionary<ulong,byte[]> baselines = new();
        readonly List<ulong> recipients = new();
        readonly Action<ulong,bool,byte[]> publish;
        byte[] last;
        float fullAt;
        public int FullCount { get; private set; }
        public int DeltaCount { get; private set; }

        public WorldReplication(Action<ulong,bool,byte[]> publish) => this.publish = publish;
        public bool Contains(ulong id) => baselines.ContainsKey(id);
        public void Remove(ulong id) => baselines.Remove(id);
        public void Join(ulong id, WorldState world)
        {
            baselines.Add(id,null);
            Publish(id,Wire.Encode(world),true);
        }

        public void Broadcast(WorldState world, float clock)
        {
            if (baselines.Count == 0) return;
            var bytes = Wire.Encode(world);
            bool force = clock > fullAt;
            if (force) fullAt = clock + 12;
            recipients.Clear();
            recipients.AddRange(baselines.Keys);
            foreach (var id in recipients) Publish(id,bytes,force);
        }
        public WorldState Install(byte[] bytes, ulong localId, Worker previous, bool delta)
        {
            if (delta) { DeltaCount++; bytes = Delta.Merge(last,bytes); }
            else FullCount++;
            var w=Wire.Decode<WorldState>(bytes);
            var current=WorldQuery.Player(w,localId)??throw new InvalidDataException("Нет работника в снимке");
            // Seat transitions are host-owned. A passenger controls only their view.
            if(previous!=null&&previous.Hp>0&&current.Hp>0&&!RescueLines.Guided(current)&&current.RailSeat==0&&current.Seat==0&&PosePacket.RoleOf(previous)==PosePacket.RoleOf(current)){
                if(!current.Passenger)current.Pos=previous.Pos;
                current.Yaw=previous.Yaw;current.Pitch=previous.Pitch;
            }
            last=bytes;return w;
        }
        void Publish(ulong id,byte[] data,bool force)
        {
            if(!baselines.TryGetValue(id,out var basis))return;
            byte[] diff=force||basis==null?null:Delta.Diff(basis,data);
            if(diff!=null&&diff.Length>=data.Length)diff=null;
            baselines[id]=data;
            publish(id,diff!=null,diff??data);
        }
    }
}
