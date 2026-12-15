using System;
using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace Vysota.Net
{
    public sealed class Session : IRpcRegistry
    {
        const uint WorldId=1;
        // 1, 4–7 are retired. For generated calls the 32-bit header key carries the route hash.
        const ushort Welcome=2, Move=3, JoinRequest=8, Rejected=9, Request=10, Event=11,
            Snapshot=12, Changes=13, Resync=14;
        public ServerCalls Rpc { get; }
        public ServerCalls Preview { get; }
        public ClientTargets Clients => Host ? new ClientTargets(LocalId,Publish) : default;
        readonly RpcBus bus=new();
        readonly List<(ulong peer,IClientCall message)> outbox=new();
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
        public string Label=>transport?.Label??Loc.Get("Net.Solo");
        public string Failure{get;private set;}
        public Action<string> Feedback;
        public event Action<object> ClientEvent;
        ClientContext LocalClient => new(Feedback,ClientEvent);
        public long Sent{get;private set;}
        public int FullCount => replication.FullCount;
        public int DeltaCount => replication.DeltaCount;
        public Session(ITransport transport, BuildIdentity identity)
        {
            Rpc = new ServerCalls(Dispatch);
            Preview = new ServerCalls(call => FarmCommands.Evaluate(World,LocalId,call));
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
        public void Start(bool host,string address,WorldState world=null,string profile=null,bool resume=false)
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
            RpcCatalog.Bind(this);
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
                if(saved!=null){saved.Id=LocalId;saved.Profile="host";saved.Name=Loc.Get("Net.Foreman");World.Workers.Add(saved);}
                else
                {
                    var foreman=Farm.Join(World,LocalId,Loc.Get("Net.Foreman"),"host");
                    if(resume)foreman.Pitch=21;
                    else BusTrip.Arrive(World,foreman);
                }
            }
        }
        void OnMessage(ulong id,byte[] a)
        {
            if (Host && rejected.ContainsKey(id) || !Host && id != transport.HostId) return;
            if (Host && a.Length >= 2 && BitConverter.ToUInt16(a,0) != RpcBus.Protocol)
            {
                Reject(id, Loc.Get("Net.ProtocolMismatch"));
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
                if(WorldQuery.Player(World,id) is Worker leaving){
                    BusTrip.Depart(World,leaving);
                    sendAt=0;
                    Farm.Leave(World,id);Feedback?.Invoke(Loc.Get("Net.Left"));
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
            if(replication.Contains(sender)||World.Workers.Count>=8){transport.Drop(sender,Loc.Get("Net.Full"));return;}
            string profile;
            if(transport is SocketTransport)
            {
                if(!Guid.TryParseExact(guest.Profile,"N",out var key)){Reject(sender,Loc.Get("Net.UnknownProfile"));return;}
                profile="tcp:"+key.ToString("N");
            }
            else profile="steam:"+sender;
            if(World.Workers.Exists(worker=>worker.Profile==profile)){Reject(sender,Loc.Get("Net.ProfileOnline"));return;}
            var p=Farm.Join(World,sender,Loc.Get("Net.Worker")+World.Workers.Count,profile);
            BusTrip.Arrive(World,p);
            Send(sender,RpcBus.Frame(WorldId,Welcome,sender));
            replication.Join(sender,World);
            sendAt=0;
            Feedback?.Invoke(Loc.Get("Net.Joined")+p.Name);
        }
        [Rpc(Welcome,Side.Client)] void Assign(ulong sender,ulong id)=>LocalId=id;
        [Rpc(Move,Side.Host)] void MoveWorker(ulong sender,PosePacket pose)
        {
            var p=WorldQuery.Player(World,sender);
            if(p==null||p.Hp<=0||RescueLines.Guided(p)||p.RailSeat!=0||p.Flying!=pose.Flying||p.Seat>0||p.Activity==Access.Interacting||pose.ActivityRevision!=p.ActivityRevision||pose.Role!=PosePacket.RoleOf(p))return;
            if(p.Passenger||p.OnBus){p.Yaw=pose.Yaw*.01f;p.Pitch=pose.Pitch*.01f;}
            else pose.Apply(p);
        }
        // Keep the command tied to the exact entry into a seat, vehicle or other mode.
        void IRpcRegistry.Server<T>()
        {
            if (Host) bus.RegisterCommand<T>(default(T).Route,Request,(peer,revision,call) =>
            {
                if (replication.Contains(peer)&&WorldQuery.Player(World,peer)?.ActivityRevision==revision) Execute(peer,call);
            });
        }

        void IRpcRegistry.Client<T>()
        {
            if (!Host) bus.Register<T>(default(T).Route,Event,(_,message) =>
            {
                if (Me != null) message.Invoke(LocalClient);
            });
        }

        void Publish(ulong peer, IClientCall message)
        {
            if (!Host) throw new InvalidOperationException(Loc.Get("Net.HostOnly"));
            if (peer == 0 || peer == LocalId) message.Invoke(LocalClient);
            if (transport == null || peer == LocalId) return;
            var frame = RpcBus.Frame(message.Route,Event,message);
            if (peer != 0)
            {
                if (replication.Contains(peer)) Send(peer,frame);
                return;
            }
            // Sending can synchronously close a slow connection.
            var peers = World.Workers.ConvertAll(player => player.Id);
            foreach (var target in peers)
                if (replication.Contains(target)) Send(target,frame);
        }

        void QueueEvent(ulong peer, IClientCall message) => outbox.Add((peer,message));

        RpcResult Execute(ulong sender, IServerCall call)
        {
            // Defer one-shot effects until the handler has committed. A rejected request only reports its reason.
            outbox.Clear();
            var clients = new ClientTargets(sender,QueueEvent);
            var result = FarmCommands.Apply(World,sender,call,clients);
            if (result.Allowed && outbox.Count != 0)
            {
                var ready = outbox.ToArray();
                outbox.Clear();
                foreach (var item in ready) Publish(item.peer,item.message);
            }
            if (!string.IsNullOrEmpty(result.Hint)) Clients.For(sender).ShowMessage(result.Hint);
            if (!call.Batch || !string.IsNullOrEmpty(result.Hint) || sender == LocalId) sendAt=0;
            return result;
        }

        [Rpc(Resync, Side.Host)] void Recover(ulong sender, uint revision)
        {
            if (replication.Contains(sender)) replication.Refresh(sender);
        }

        [Rpc(Snapshot,Side.Client)] void Accept(ulong sender,byte[] bytes)
        {
            World = replication.Install(bytes,LocalId,Me,false);
        }
        [Rpc(Changes,Side.Client)] void Patch(ulong sender,byte[] bytes)
        {
            bool waiting=replication.NeedSnapshot;
            World = replication.Install(bytes,LocalId,Me,true);
            if (!waiting && replication.NeedSnapshot) Send(transport.HostId,RpcBus.Frame(WorldId,Resync,replication.Revision));
        }
        public void Do(IServerCall request) => Dispatch(request);

        RpcResult Dispatch(IServerCall request)
        {
            if (Me == null) return RpcResult.Reject(Loc.Get("Worker.Waiting"));
            if (Host) return Execute(LocalId,request);
            SendPose();
            Send(transport.HostId,RpcBus.CommandFrame(request,Request,Me.ActivityRevision));
            // No authoritative result exists until the host processes this request.
            return default;
        }
        void SendPose()
        {
            if(Me==null||Me.Hp<=0||RescueLines.Guided(Me)||Me.RailSeat!=0||Me.Seat!=0)return;
            var pose=PosePacket.From(Me);
            if(Me.Passenger||Me.OnBus)pose.X=pose.Y=pose.Z=0;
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
                foreach (var id in recipients) transport.Drop(id, Loc.Get("Net.Rejected"));
            }
            if(Host)Farm.Tick(World,dt);
            else if(clock-lastHeard>22)Failure??=Loc.Get("Net.NoResponse");
            if(transport==null||clock<sendAt)return;
            var tuning=GameConfig.Active.World;
            sendAt=clock+1f/Math.Max(1,Host?tuning.SnapshotRate:tuning.PoseRate);
            if(!Host){SendPose();return;}
            replication.Broadcast(World,clock);
        }
    }
}
