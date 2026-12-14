using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VContainer;

namespace Vysota.Net
{
    public enum Mode { Solo, Steam, Socket }

    public sealed class Session
    {
        const uint WorldId=1;
        const ushort Welcome=2, Move=3, Interact=4, Snapshot=5, Changes=6, Result=7, JoinRequest=8, Rejected=9;
        readonly RpcBus bus=new();
        readonly BuildIdentity identity;
        readonly Dictionary<ulong,float> rejected = new();
        readonly ITransport transport;
        readonly WorldReplication replication;
        readonly List<ulong> recipients=new();
        float sendAt,clock,lastHeard;
        PosePacket prev;
        string tcpProfile;
        public bool Host {get;private set;}
        public WorldState World {get;private set;}
        public ulong LocalId {get;private set;}
        public Worker Me=>World==null?null:WorldQuery.Player(World,LocalId);
        public string Label=>transport?.Label??"Одиночная смена";
        public string Failure{get;private set;}
        public Action<string> Feedback;
        public long Sent{get;private set;}
        public int FullCount => replication.FullCount;
        public int DeltaCount => replication.DeltaCount;
        public Session(ITransport transport, BuildIdentity identity)
        {
            this.transport = transport;
            this.identity = identity;
            replication = new WorldReplication((id,delta,data) => Send(id,RpcBus.Frame(WorldId,delta ? Changes : Snapshot,data)));
        }

        public static IObjectResolver Build(Mode mode, BuildIdentity identity = null)
        {
            identity ??= new BuildIdentity(Application.version, GameRules.Current.Hash);
            var builder=new ContainerBuilder();
            builder.RegisterInstance(identity);
            if(mode==Mode.Steam)builder.Register<SteamTransport>(Lifetime.Singleton).As<ITransport>();
            if(mode==Mode.Socket)builder.Register<SocketTransport>(Lifetime.Singleton).As<ITransport>();
            if(mode==Mode.Solo)builder.RegisterInstance(new Session(null,identity));
            else builder.Register<Session>(Lifetime.Singleton);
            return builder.Build();
        }
        public void Start(bool host,string address,WorldState world=null,string profile=null)
        {
            Host=host;
            if(!host&&transport is SocketTransport)
            {
                const string key="vysota.tcp.profile";
                if(profile==null)
                {
                    profile=PlayerPrefs.GetString(key,"");
                    if(!Guid.TryParseExact(profile,"N",out _))
                    {
                        profile=Guid.NewGuid().ToString("N");
                        PlayerPrefs.SetString(key,profile);
                        PlayerPrefs.Save();
                    }
                }
                tcpProfile=profile;
            }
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
                Farm.RestoreRules(World);
                CrewActions.ResetCrew(World);
                var saved=World.Workers.Count>0?World.Workers[0]:null;
                // Saved guests may reconnect in any order and with different transport IDs.
                for(int i=World.Workers.Count-1;i>0;i--)Farm.Leave(World,World.Workers[i].Id);
                World.Workers.Clear();
                if(saved!=null){saved.Id=LocalId;saved.Profile="host";saved.Name="Бригадир";World.Workers.Add(saved);}
                else Farm.Join(World,LocalId,"Бригадир","host").Pitch=21;
            }
        }
        void OnMessage(ulong id,byte[] a)
        {
            if (Host && rejected.ContainsKey(id)) return;
            if (Host && a.Length >= 2 && BitConverter.ToUInt16(a,0) != RpcBus.Protocol)
            {
                Reject(id, "Версии сетевого протокола различаются");
                return;
            }
            try{bus.Receive(id,a);lastHeard=clock;}
            catch(Exception e){transport.Drop(id,e.GetBaseException().Message);}
        }
        void OnConnect(ulong id)
        {
            if(Host)return;
            var hello=identity.Packet;
            hello.Profile=tcpProfile;
            Send(id,RpcBus.Frame(WorldId,JoinRequest,hello));
        }
        void OnLost(ulong id,string why)
        {
            if(Host){
                rejected.Remove(id);
                replication.Remove(id);
                if(WorldQuery.Player(World,id)!=null){
                    Farm.Leave(World,id);Feedback?.Invoke("Работник покинул остров");
                }
            }else Failure ??= why;
        }
        void Send(ulong peer,byte[] frame){Sent+=frame.Length;transport.Send(peer,frame);}

        void Reject(ulong sender, string cause)
        {
            rejected[sender] = clock + 2;
            Send(sender, RpcBus.Frame(WorldId, Rejected, cause));
        }

        [Rpc(Rejected,Side.Client)] void Denied(ulong sender,string cause)
        {
            Failure = cause;
            transport.Drop(sender,cause);
        }

        [Rpc(JoinRequest,Side.Host)] void Greet(ulong sender,JoinIdentity guest)
        {
            var failure = identity.Compare(guest);
            if (failure != null) { Reject(sender, failure); return; }
            if(replication.Contains(sender)||World.Workers.Count>=8){transport.Drop(sender,"Смена заполнена");return;}
            string profile;
            if(transport is SocketTransport)
            {
                if(!Guid.TryParseExact(guest.Profile,"N",out var key)){Reject(sender,"Неизвестный профиль");return;}
                profile="tcp:"+key.ToString("N");
            }
            else profile="steam:"+sender;
            if(World.Workers.Exists(worker=>worker.Profile==profile)){Reject(sender,"Этот профиль уже в смене");return;}
            var p=Farm.Join(World,sender,"Агроном "+World.Workers.Count,profile);
            p.Pitch=21;p.Pos.x=(World.Workers.Count%2==0?-1:1)*(World.Workers.Count/2)*1.1f;
            Send(sender,RpcBus.Frame(WorldId,Welcome,sender));
            replication.Join(sender,World);
            Feedback?.Invoke("К смене присоединился "+p.Name);
        }
        [Rpc(Welcome,Side.Client)] void Assign(ulong sender,ulong id)=>LocalId=id;
        [Rpc(Move,Side.Host)] void MoveWorker(ulong sender,PosePacket pose)
        {
            var p=WorldQuery.Player(World,sender);
            if(p==null||p.Hp<=0||RescueLines.Guided(p)||p.RailSeat!=0||p.Flying!=pose.Flying||p.Seat>0||pose.Role!=PosePacket.RoleOf(p))return;
            if(p.Passenger){p.Yaw=pose.Yaw*.01f;p.Pitch=pose.Pitch*.01f;}
            else pose.Apply(p);
        }
        [Rpc(Interact,Side.Host)] void Act(ulong sender,FarmCommand command)
        {
            if(!replication.Contains(sender))return;
            string message=FarmCommands.Apply(World,sender,command);
            if(!string.IsNullOrEmpty(message))Send(sender,RpcBus.Frame(WorldId,Result,message));
            if(command.Action!=Verb.Winch||!string.IsNullOrEmpty(message))sendAt=0;
        }
        [Rpc(Result,Side.Client)] void Response(ulong sender,string text)=>Feedback?.Invoke(text);
        [Rpc(Snapshot,Side.Client)] void Accept(ulong sender,byte[] bytes)
        {
            World = replication.Install(bytes,LocalId,Me,false);
        }
        [Rpc(Changes,Side.Client)] void Patch(ulong sender,byte[] bytes)
        {
            World = replication.Install(bytes,LocalId,Me,true);
        }
        public void Do(FarmCommand command)
        {
            if(Host){
                var message=FarmCommands.Apply(World,LocalId,command);
                Feedback?.Invoke(message);
                sendAt=0;
            }else{
                SendPose();
                Send(transport.HostId,RpcBus.Frame(WorldId,Interact,command));
            }
        }
        void SendPose()
        {
            if(Me==null||Me.Hp<=0||RescueLines.Guided(Me)||Me.RailSeat!=0||Me.Seat!=0)return;
            var pose=PosePacket.From(Me);
            if(Me.Passenger)pose.X=pose.Y=pose.Z=0;
            if(pose.Equals(prev))return;
            prev=pose;
            Send(transport.HostId,RpcBus.Frame(WorldId,Move,pose));
        }
        public void Tick(float dt)
        {
            clock+=dt;
            try{transport?.Pump();}
            catch(Exception e){Failure=e.GetBaseException().Message;return;}
            if (Host && rejected.Count > 0)
            {
                recipients.Clear();
                foreach (var peer in rejected)
                    if (clock >= peer.Value) recipients.Add(peer.Key);
                foreach (var id in recipients) transport.Drop(id, "Вход отклонён");
            }
            if(Host)Farm.Tick(World,dt);
            else if(clock-lastHeard>22)Failure??="Хозяин не отвечает";
            if(transport==null||clock<sendAt)return;
            sendAt=clock+(Host?1/12f:1/20f);
            if(!Host){SendPose();return;}
            replication.Broadcast(World,clock);
        }
    }
}
