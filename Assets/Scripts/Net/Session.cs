using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using VContainer;

namespace Vysota.Net
{
    public enum Mode { Solo, Steam, Socket }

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
        public static byte RoleOf(Worker p)=>(byte)(p.HookedBy!=0?64:p.DropSpeed>0?65:p.Tractor?66:p.WellId!=0?67:p.RailSeat>0?48+p.RailSeat:p.Seat>0?32+p.Seat:p.Car>0?p.Car+(p.Passenger?8:0):p.Flying?20+(int)p.Ride:0);
        public static PosePacket From(Worker p) => new PosePacket{
            X=Pack(p.Pos.x),Y=Pack(p.Pos.y),Z=Pack(p.Pos.z),
            Yaw=Pack(Mathf.DeltaAngle(0,p.Yaw)),Pitch=Pack(p.Pitch),Flying=p.Flying,Role=RoleOf(p)
        };
        static short Pack(float x)=>(short)Mathf.RoundToInt(x*100);
        public void Apply(Worker p){p.Pos=new Vector3(X,Y,Z)*.01f;p.Yaw=Yaw*.01f;p.Pitch=Pitch*.01f;}
        public bool Equals(PosePacket other)=>X==other.X&&Y==other.Y&&Z==other.Z&&Yaw==other.Yaw&&Pitch==other.Pitch&&Flying==other.Flying&&Role==other.Role;
    }

    public sealed class Session
    {
        const uint WorldId=1;
        const ushort Hello=1, Welcome=2, Move=3, Interact=4, Snapshot=5, Changes=6, Result=7;
        readonly RpcBus bus=new();
        readonly ITransport transport;
        readonly Dictionary<ulong,byte[]> baselines=new();
        readonly List<ulong> recipients=new();
        byte[] last;
        float sendAt,fullAt,clock,lastHeard;
        PosePacket prev;
        public bool Host {get;private set;}
        public WorldState World {get;private set;}
        public ulong LocalId {get;private set;}
        public Worker Me=>World==null?null:Farm.Player(World,LocalId);
        public string Label=>transport?.Label??"Одиночная смена";
        public string Failure{get;private set;}
        public Action<string> Feedback;
        public long Sent{get;private set;}
        public int FullCount{get;private set;}
        public int DeltaCount{get;private set;}
        public Session(ITransport transport){this.transport=transport;}

        public static IObjectResolver Build(Mode mode)
        {
            var builder=new ContainerBuilder();
            if(mode==Mode.Steam)builder.Register<SteamTransport>(Lifetime.Singleton).As<ITransport>();
            if(mode==Mode.Socket)builder.Register<SocketTransport>(Lifetime.Singleton).As<ITransport>();
            if(mode==Mode.Solo)builder.RegisterInstance(new Session(null));
            else builder.Register<Session>(Lifetime.Singleton);
            return builder.Build();
        }
        public void Start(bool host,string address,WorldState world=null)
        {
            Host=host;
            bus.Register(WorldId,this,host?Side.Host:Side.Client);
            if(transport!=null){
                transport.Connected+=OnConnect;
                transport.Received+=OnMessage;
                transport.Lost+=OnLost;
                transport.Start(host,address);
            }
            if(host){
                LocalId=transport?.HostId??1;
                World=world??throw new ArgumentNullException(nameof(world));
                Farm.ResetCrew(World);
                var saved=World.Workers.Count>0?World.Workers[0]:null;
                World.Workers.Clear();
                if(saved!=null){saved.Id=LocalId;saved.Name="Бригадир";World.Workers.Add(saved);}
                else Farm.Join(World,LocalId,"Бригадир").Pitch=21;
            }
        }
        void OnMessage(ulong id,byte[] a)
        {
            try{bus.Receive(id,a);lastHeard=clock;}
            catch(Exception e){transport.Drop(id,e.GetBaseException().Message);}
        }
        void OnConnect(ulong id)
        {
            if(!Host)Send(id,RpcBus.Frame(WorldId,Hello,"Агроном"));
        }
        void OnLost(ulong id,string why)
        {
            if(Host){
                baselines.Remove(id);
                if(Farm.Player(World,id)!=null){
                    Farm.Leave(World,id);Feedback?.Invoke("Работник покинул остров");
                }
            }else Failure=why;
        }
        void Send(ulong peer,byte[] frame){Sent+=frame.Length;transport.Send(peer,frame);}

        [Rpc(Hello,Side.Host)] void Greet(ulong sender,string name)
        {
            if(baselines.ContainsKey(sender)||World.Workers.Count>=8){transport.Drop(sender,"Смена заполнена");return;}
            var p=Farm.Join(World,sender,"Агроном "+(World.Workers.Count));
            p.Pitch=21;p.Pos.x=(World.Workers.Count%2==0?-1:1)*(World.Workers.Count/2)*1.1f;
            baselines.Add(sender,null);
            Send(sender,RpcBus.Frame(WorldId,Welcome,sender));
            Publish(sender,Wire.Encode(World),true);
            Feedback?.Invoke("К смене присоединился "+p.Name);
        }
        [Rpc(Welcome,Side.Client)] void Assign(ulong sender,ulong id)=>LocalId=id;
        [Rpc(Move,Side.Host)] void MoveWorker(ulong sender,PosePacket pose)
        {
            var p=Farm.Player(World,sender);
            if(p==null||p.Hp<=0||Farm.Guided(p)||p.RailSeat!=0||p.Flying!=pose.Flying||p.Seat>0||pose.Role!=PosePacket.RoleOf(p))return;
            if(p.Passenger){p.Yaw=pose.Yaw*.01f;p.Pitch=pose.Pitch*.01f;}
            else pose.Apply(p);
        }
        [Rpc(Interact,Side.Host)] void Act(ulong sender,FarmCommand command)
        {
            if(!baselines.ContainsKey(sender))return;
            string message=Farm.Apply(World,sender,command);
            if(!string.IsNullOrEmpty(message))Send(sender,RpcBus.Frame(WorldId,Result,message));
            if(command.Action!=Verb.Winch||!string.IsNullOrEmpty(message))sendAt=0;
        }
        [Rpc(Result,Side.Client)] void Response(ulong sender,string text)=>Feedback?.Invoke(text);
        [Rpc(Snapshot,Side.Client)] void Accept(ulong sender,byte[] bytes)
        {
            FullCount++;
            Install(bytes);
        }
        [Rpc(Changes,Side.Client)] void Patch(ulong sender,byte[] bytes)
        {
            DeltaCount++;
            Install(Delta.Merge(last,bytes));
        }
        void Install(byte[] bytes)
        {
            var previous=Me;
            var w=Wire.Decode<WorldState>(bytes);
            var current=Farm.Player(w,LocalId)??throw new InvalidDataException("Нет работника в снимке");
            // Seat transitions are host-owned. A passenger controls only their view.
            if(previous!=null&&previous.Hp>0&&current.Hp>0&&!Farm.Guided(current)&&current.RailSeat==0&&current.Seat==0&&PosePacket.RoleOf(previous)==PosePacket.RoleOf(current)){
                if(!current.Passenger)current.Pos=previous.Pos;
                current.Yaw=previous.Yaw;current.Pitch=previous.Pitch;
            }
            last=bytes;World=w;
        }
        public void Do(FarmCommand command)
        {
            if(Host){
                var message=Farm.Apply(World,LocalId,command);
                Feedback?.Invoke(message);
                sendAt=0;
            }else{
                SendPose();
                Send(transport.HostId,RpcBus.Frame(WorldId,Interact,command));
            }
        }
        void SendPose()
        {
            if(Me==null||Me.Hp<=0||Farm.Guided(Me)||Me.RailSeat!=0||Me.Seat!=0)return;
            var pose=PosePacket.From(Me);
            if(Me.Passenger)pose.X=pose.Y=pose.Z=0;
            if(pose.Equals(prev))return;
            prev=pose;
            Send(transport.HostId,RpcBus.Frame(WorldId,Move,pose));
        }
        void Publish(ulong id,byte[] data,bool force)
        {
            if(!baselines.TryGetValue(id,out var basis))return;
            byte[] diff=force||basis==null?null:Delta.Diff(basis,data);
            if(diff!=null&&diff.Length>=data.Length)diff=null;
            baselines[id]=data;
            Send(id,RpcBus.Frame(WorldId,diff==null?Snapshot:Changes,diff??data));
        }
        public void Tick(float dt)
        {
            clock+=dt;
            try{transport?.Pump();}
            catch(Exception e){Failure=e.GetBaseException().Message;return;}
            if(Host)Farm.Tick(World,dt);
            else if(clock-lastHeard>22)Failure="Хозяин не отвечает";
            if(transport==null||clock<sendAt)return;
            sendAt=clock+(Host?1/12f:1/20f);
            if(!Host){SendPose();return;}
            if(baselines.Count==0)return;
            var bytes=Wire.Encode(World);
            bool force=clock>fullAt;
            if(force)fullAt=clock+12;
            recipients.Clear();recipients.AddRange(baselines.Keys);
            foreach(var id in recipients)Publish(id,bytes,force);
        }
    }

    public static class FarmSave
    {
        public static string PathName=>Path.Combine(Application.persistentDataPath,"sovhoz.vys");
        // Reading the old slot is non-destructive. The first write goes to the new product's folder.
        public static string Previous=>Path.Combine(Path.GetDirectoryName(Application.persistentDataPath),"Vysota","sovhoz.vys");
        public static string ActivePath=>File.Exists(PathName)?PathName:Previous;
        public static bool Exists=>File.Exists(ActivePath);
        public static void Save(WorldState world,string file=null)
        {
            file??=PathName;
            var body=Wire.Encode(world);
            using var hash=SHA256.Create();
            using(var b=new BinaryWriter(File.Create(file+".new"))){
                b.Write(0x56595309);b.Write(hash.ComputeHash(body));b.Write(body);
            }
            if(File.Exists(file)){
                // Keep the pre-upgrade farm apart from the rotating autosave backup.
                int original;
                using(var source=new BinaryReader(File.OpenRead(file)))
                    original=source.BaseStream.Length>=4?source.ReadInt32():0;
                string legacy=original==0x56595303?".v01":original==0x56595304?".v02":original==0x56595305?".v03":original==0x56595306?".v04":original==0x56595307?".v05":original==0x56595308?".v06":null;
                if(legacy!=null&&!File.Exists(file+legacy))File.Copy(file,file+legacy);
                File.Replace(file+".new",file,file+".bak");
            }
            else File.Move(file+".new",file);
        }
        public static WorldState Load(string file=null)
        {
            file??=ActivePath;
            using var b=new BinaryReader(File.OpenRead(file));
            int version=b.ReadInt32();
            if(version<0x56595303||version>0x56595309)throw new InvalidDataException("Другая версия сохранения");
            var check=b.ReadBytes(32);var data=b.ReadBytes(Wire.MaxBytes+1);
            using var hash=SHA256.Create();
            if(!System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(data),check))throw new InvalidDataException("Ошибка контрольной суммы");
            if(version==0x56595309)return Wire.Decode<WorldState>(data);
            var old=Wire.DecodeOldFarm(data,version&255);
            if(version<0x56595305)Upgrade(old);
            Farm.EnsureTables(old);
            for(int island=0;island<=Farm.IslandCount;island++)if(Farm.Owned(old,island))Farm.SeedGrove(old,island);
            return old;
        }
        internal static void Upgrade(WorldState w)
        {
            // Preserve the phase and the fraction of the old rail journey. Previously
            // bosses were scheduled at departure, so never create them a second time.
            float t=w.Time;
            w.Time=t<132?t*Farm.SunsetAt/132:t<168?Mathf.Lerp(Farm.SunsetAt,Farm.NightAt,(t-132)/36):
                Mathf.Lerp(Farm.NightAt,Farm.DayLength,(t-168)/72);
            bool alive=w.Beasts.Exists(b=>Farm.Boss(b.Kind));
            if(alive||(w.Orders<=2&&w.BossOrder>=w.Orders))w.Dispatch=0;
            else w.Dispatch=Mathf.Clamp01(w.Dispatch/25)*Farm.TrainDuration;
            w.BossOrder=w.Dispatch>0?Mathf.Max(0,w.Orders-1):w.Orders;
            w.Incursion=alive?85:0;
            w.Beasts.RemoveAll(b=>!Farm.Boss(b.Kind));
            w.Notice="";
            w.Wave=w.Time>=Farm.NightAt?2:w.Time>=Farm.SunsetAt?1:0;
        }
    }
}
