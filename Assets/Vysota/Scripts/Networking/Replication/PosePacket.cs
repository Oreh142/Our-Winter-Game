using System;
using UnityEngine;

namespace Vysota.Net
{
    [Serializable]
    public struct PosePacket : IEquatable<PosePacket>
    {
        [Network(1)] public short X;
        [Network(2)] public short Y;
        [Network(3)] public short Z;
        [Network(4)] public short Yaw;
        [Network(5)] public short Pitch;
        [Network(6)] public bool Flying;
        [Network(7)] public byte Role;
        [Network(8)] public uint ActivityRevision;
        [Network(9)] public short Steering;
        public static byte RoleOf(Worker p)=>(byte)(p.OnBus?69:p.HookedBy!=0?64:p.DropSpeed>0?65:p.Tractor?66:p.WellId!=0?67:p.RailSeat>0?48+p.RailSeat:p.Seat>0?(p.Seat<=4?32+p.Seat:68):p.Car>0?p.Car+(p.Passenger?8:0):p.Flying?20+(int)p.Ride:0);
        public static PosePacket From(Worker p) => new PosePacket{
            X=Pack(p.Pos.x),Y=Pack(p.Pos.y),Z=Pack(p.Pos.z),
            Yaw=Pack(Mathf.DeltaAngle(0,p.Yaw)),Pitch=Pack(p.Pitch),Flying=p.Flying,Role=RoleOf(p),ActivityRevision=p.ActivityRevision,
            Steering=p.AtWheel?p.Steering:(short)0
        };
        static short Pack(float x)=>(short)Mathf.RoundToInt(x*100);
        public void Apply(Worker p)
        {
            p.Pos=new Vector3(X,Y,Z)*.01f;p.Yaw=Yaw*.01f;p.Pitch=Pitch*.01f;
            p.SteeringAngle=Steering*.1f;
        }
        public bool Equals(PosePacket other)=>X==other.X&&Y==other.Y&&Z==other.Z&&Yaw==other.Yaw&&Pitch==other.Pitch&&Flying==other.Flying&&Role==other.Role&&ActivityRevision==other.ActivityRevision&&Steering==other.Steering;
    }
}
