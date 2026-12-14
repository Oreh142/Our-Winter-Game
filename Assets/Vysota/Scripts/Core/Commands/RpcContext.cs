using System;

namespace Vysota
{
    public readonly struct RpcResult
    {
        public readonly bool Allowed;
        public bool Pending => Hint == null;
        public readonly string Hint;
        internal RpcResult(bool allowed, string hint) { Allowed = allowed; Hint = hint ?? ""; }
        public void Deconstruct(out bool allowed, out string hint) { allowed = Allowed; hint = Hint; }
        public static RpcResult Reject(string reason) => new(false, reason);
        public static RpcResult Allow(string hint = "") => new(true, hint);
        public static RpcResult Success(string message = "") => new(true, message);
    }

    public interface IRpcMessage { uint Route { get; } }
    public interface IServerCall : IRpcMessage
    {
        Access Access { get; }
        bool Batch { get; }
        RpcResult Invoke(RpcContext context);
    }
    public interface IClientCall : IRpcMessage { void Invoke(ClientContext context); }
    public interface IRpcRegistry
    {
        void Server<T>() where T : struct, IServerCall;
        void Client<T>() where T : struct, IClientCall;
    }

    public readonly struct RpcContext
    {
        public readonly WorldState World;
        public readonly Worker Player;
        public readonly bool IsPreview;
        public readonly ClientTargets Clients;
        internal RpcContext(WorldState world, Worker actor, bool preview, ClientTargets clients)
        {
            World = world; Player = actor; IsPreview = preview;
            Clients = preview ? default : clients;
        }

        public bool Occupied(int owner,int slot=0)
        {
            foreach(var worker in World.Workers)
                if(!worker.Flying&&!worker.Tractor&&worker.Activity!=0&&worker.OwnerId==owner&&worker.ActivitySlot==slot)
                    return true;
            return false;
        }

        public RpcResult Begin(int owner,int action,int slot,string hint,Access mode=Access.Interacting)
        {
            if(Player.Activity!=0||Occupied(owner,slot))return RpcResult.Reject(Loc.Get("Action.Occupied"));
            if(IsPreview)return RpcResult.Allow(hint);
            Player.Enter(owner,action,slot,mode);
            return RpcResult.Success();
        }

        public bool Visible(int owner,int zone,UnityEngine.Vector3 point) =>
            World.Visibility?.Invoke(Player,typeof(FarmObject),owner,zone,point)??true;
        public bool Visible<T>(int owner,UnityEngine.Vector3 point) =>
            World.Visibility?.Invoke(Player,typeof(T),owner,0,point)??true;

        public T Find<T>(ulong id) where T : class => EntityLookup.Find<T>(World, id);
        public T Find<T>(int id) where T : class => id <= 0 ? null : Find<T>((ulong)id);
    }

    public readonly partial struct ServerCalls
    {
        readonly Func<IServerCall, RpcResult> dispatch;
        public ServerCalls(Func<IServerCall, RpcResult> dispatch) => this.dispatch = dispatch;
        internal RpcResult Dispatch(IServerCall call) => dispatch(call);
    }

    public readonly struct ClientTargets
    {
        readonly Action<ulong, IClientCall> send;
        readonly ulong sender;
        public ClientTargets(ulong sender, Action<ulong, IClientCall> send)
        {
            this.sender = sender;
            this.send = send;
        }
        public ClientCalls Caller => For(sender);
        public ClientCalls All => new(0, send);
        public ClientCalls For(ulong peer) => peer == 0 ? default : new ClientCalls(peer,send);
    }

    public readonly partial struct ClientCalls
    {
        readonly ulong peer;
        readonly Action<ulong, IClientCall> send;
        internal ClientCalls(ulong peer, Action<ulong, IClientCall> send) { this.peer = peer; this.send = send; }
        void Publish(IClientCall message) => send?.Invoke(peer, message);
    }

    public readonly struct ClientContext
    {
        public readonly Action<string> Feedback;
        readonly Action<object> emit;
        public ClientContext(Action<string> feedback, Action<object> emit)
        {
            Feedback = feedback;
            this.emit = emit;
        }
        public void Emit<T>(T cue) where T : struct => emit?.Invoke(cue);
    }

    internal static class Notifications
    {
        [ClientRpc]
        internal static void ShowMessage(ClientContext ctx, string message) => ctx.Feedback?.Invoke(message);
    }
}
