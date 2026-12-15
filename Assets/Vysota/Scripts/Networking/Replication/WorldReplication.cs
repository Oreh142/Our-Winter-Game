using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Vysota.Tests")]

namespace Vysota.Net
{
    internal sealed class WorldReplication
    {
        readonly Dictionary<ulong,uint> revisions = new();
        readonly List<ulong> recipients = new();
        readonly Action<ulong,bool,byte[]> publish;
        readonly EntityDelta changes = new();
        uint revision;
        float fullAt;
        WorldState installed;
        Vector3 position;
        float yaw, pitch, depth;
        short steering;
        bool fullBucket;
        public bool NeedSnapshot { get; private set; }
        public uint Revision => revision;
        public int FullCount { get; private set; }
        public int DeltaCount { get; private set; }

        public WorldReplication(Action<ulong,bool,byte[]> publish) => this.publish = publish;
        public bool Contains(ulong id) => revisions.ContainsKey(id);
        public void Remove(ulong id) => revisions.Remove(id);
        public void Refresh(ulong id) => revisions[id]=0;

        // A joining peer receives the same end-of-tick revision as existing players.
        public void Join(ulong id, WorldState world) => revisions.Add(id,0);

        static byte[] Snapshot(WorldState world, uint next)
        {
            using var output=new MemoryStream();
            using var writer=new BinaryWriter(output);
            writer.Write(next);
            Wire.Write(writer,typeof(WorldState),world,0);
            if (output.Length > Wire.MaxBytes - 13) throw new InvalidDataException(Loc.Get("Net.SnapshotTooLarge"));
            return output.ToArray();
        }

        public void Broadcast(WorldState world, float clock)
        {
            if (revisions.Count == 0) { revision=0; return; }
            uint basis=revision;
            uint next=revision==uint.MaxValue ? 1 : revision+1;
            bool force=basis==0 || next==1 || clock>=fullAt;
            byte[] delta = force ? null : changes.Capture(world,basis);
            if (force || delta.Length>Wire.MaxBytes-13)
            {
                force=true;
                changes.Reset(world);
                fullAt=clock+Math.Max(1f,GameConfig.Active.World.FullSnapshotSeconds);
            }
            byte[] snapshot = force || revisions.ContainsValue(0) ? Snapshot(world,next) : null;
            revision=next;
            recipients.Clear();
            recipients.AddRange(revisions.Keys);
            foreach (var id in recipients)
            {
                if (!revisions.TryGetValue(id,out uint previous)) continue;
                bool patch=!force && previous==basis;
                revisions[id]=next;
                publish(id,patch,patch ? delta : (snapshot ??= Snapshot(world,next)));
            }
        }

        public WorldState Install(byte[] bytes, ulong localId, Worker previous, bool delta)
        {
            using var input=new MemoryStream(bytes,false);
            using var reader=new BinaryReader(input);
            if (delta && (NeedSnapshot || installed == null || EntityDelta.ReadKey(reader)!=revision))
            {
                NeedSnapshot=true;
                return installed;
            }
            uint next=delta ? revision+1 : reader.ReadUInt32();
            if (next==0) throw new InvalidDataException(Loc.Get("Net.BadRevision"));

            // Guest motion and crank prediction are overlays. Rebase against the last authoritative pose.
            Vector3 localPosition=previous?.Pos ?? default;
            float localYaw=previous?.Yaw ?? 0, localPitch=previous?.Pitch ?? 0;
            short localSteering=previous?.Steering??0;
            uint activity=previous?.ActivityRevision??0;
            byte role=previous==null ? (byte)0 : PosePacket.RoleOf(previous);
            bool alive=previous!=null && previous.Hp>0;
            if (delta)
            {
                var player=WorldQuery.Player(installed,localId);
                float localDepth=player.Depth;
                bool localBucket=player.FullBucket;
                player.Pos=position; player.Yaw=yaw; player.Pitch=pitch; player.Steering=steering; player.Depth=depth; player.FullBucket=fullBucket;
                try { EntityDelta.Apply(reader,installed,localId); }
                catch
                {
                    player.Pos=localPosition; player.Yaw=localYaw; player.Pitch=localPitch; player.Steering=localSteering;
                    player.Depth=localDepth; player.FullBucket=localBucket;
                    throw;
                }
                DeltaCount++;
            }
            else
            {
                var world=(WorldState)Wire.Read(reader,typeof(WorldState),0);
                if (input.Position!=input.Length) throw new InvalidDataException(Loc.Get("Net.ExtraSnapshotData"));
                EntityDelta.Validate(world,localId);
                installed=world;
                FullCount++;
                NeedSnapshot=false;
            }
            revision=next;
            var current=WorldQuery.Player(installed,localId);
            position=current.Pos; yaw=current.Yaw; pitch=current.Pitch; steering=current.Steering;
            depth=current.Depth; fullBucket=current.FullBucket;
            if (alive && current.Hp>0 && !RescueLines.Guided(current) && current.RailSeat==0 &&
                current.Seat==0 && current.Activity!=Access.Interacting && activity==current.ActivityRevision && role==PosePacket.RoleOf(current))
            {
                if(!current.Passenger&&!current.OnBus)current.Pos=localPosition;
                current.Yaw=localYaw; current.Pitch=localPitch; current.Steering=localSteering;
            }
            return installed;
        }
    }
}
