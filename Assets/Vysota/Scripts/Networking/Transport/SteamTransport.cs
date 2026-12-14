using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;

namespace Vysota.Net
{
    // Direct friend-to-friend connections by SteamID64. No public Spacewar lobby.
    public sealed class SteamTransport:ITransport
    {
        public event Action<ulong> Connected;
        public event Action<ulong,string> Lost;
        public event Action<ulong,byte[]> Received;
        public ulong HostId{get;private set;}
        public string Label=>"Steam   /   "+HostId;
        const int Port=17480;
        bool active,host;
        HSteamListenSocket listen;
        HSteamNetConnection outbound;
        Callback<SteamNetConnectionStatusChangedCallback_t> changed;
        readonly Dictionary<ulong,HSteamNetConnection> links=new();
        readonly List<ulong> keys=new();
        readonly IntPtr[] messages=new IntPtr[32];

        public void Start(bool hosting,string address)
        {
            if(!hosting&&!ulong.TryParse(address,out _))throw new ArgumentException(Loc.Get("Steam.EnterHost"));
            if(!SteamAPI.Init())throw new InvalidOperationException(Loc.Get("Steam.Start"));
            active=true;host=hosting;
            if(SteamUtils.GetAppID().m_AppId!=480) throw new InvalidOperationException(Loc.Get("Steam.AppId"));
            var me=SteamUser.GetSteamID().m_SteamID;
            SteamNetworkingUtils.InitRelayNetworkAccess();
            changed=Callback<SteamNetConnectionStatusChangedCallback_t>.Create(OnChange);
            if(host){
                HostId=me;
                listen=SteamNetworkingSockets.CreateListenSocketP2P(Port,0,null);
                if(listen==HSteamListenSocket.Invalid)throw new InvalidOperationException(Loc.Get("Steam.NoP2P"));
            }else{
                HostId=ulong.Parse(address);
                if(HostId==me)throw new ArgumentException(Loc.Get("Steam.EnterFriend"));
                var remote=new SteamNetworkingIdentity();remote.SetSteamID64(HostId);
                outbound=SteamNetworkingSockets.ConnectP2P(ref remote,Port,0,null);
                if(outbound==HSteamNetConnection.Invalid)throw new InvalidOperationException(Loc.Get("Steam.CheckId"));
            }
        }
        void OnChange(SteamNetConnectionStatusChangedCallback_t c)
        {
            var info=c.m_info;
            if(host ? info.m_hListenSocket!=listen : c.m_hConn!=outbound)return;
            ulong id=host?info.m_identityRemote.GetSteamID64():HostId;
            switch(info.m_eState){
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                    if(host&&(id==0||links.Count>=7||links.ContainsKey(id)||
                        !SteamFriends.HasFriend(new CSteamID(id),EFriendFlags.k_EFriendFlagImmediate)||
                        SteamNetworkingSockets.AcceptConnection(c.m_hConn)!=EResult.k_EResultOK))
                        Close(c.m_hConn);
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    links[id]=c.m_hConn;Connected?.Invoke(id);break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    if(links.TryGetValue(id,out var handle)&&handle==c.m_hConn) Drop(id,Loc.Get("Steam.Offline"));
                    else{ Close(c.m_hConn); if(!host)Lost?.Invoke(id,Loc.Get("Steam.Unreachable")); }
                    break;
            }
        }
        static void Close(HSteamNetConnection handle)=>SteamNetworkingSockets.CloseConnection(handle,0,"Session closed",false);
        public void Pump()
        {
            SteamAPI.RunCallbacks();
            keys.Clear();keys.AddRange(links.Keys);
            foreach(ulong id in keys){
                if(!links.TryGetValue(id,out var h))continue;
                int count=SteamNetworkingSockets.ReceiveMessagesOnConnection(h,messages,messages.Length);
                if(count<0) {Drop(id,Loc.Get("Steam.Error"));continue;}
                for(int i=0;i<count;i++){
                    try{
                        if(!links.ContainsKey(id))continue;
                        var m=SteamNetworkingMessage_t.FromIntPtr(messages[i]);
                        if(m.m_cbSize<8||m.m_cbSize>Wire.MaxBytes){Drop(id,Loc.Get("Net.PacketSize"));continue;}
                        var a=new byte[m.m_cbSize];Marshal.Copy(m.m_pData,a,0,a.Length);
                        Received?.Invoke(id,a);
                    }finally{SteamNetworkingMessage_t.Release(messages[i]);}
                }
            }
        }
        public void Send(ulong id,byte[] message)
        {
            if(!links.TryGetValue(id,out var h))return;
            var pin=GCHandle.Alloc(message,GCHandleType.Pinned);
            try{
                var result=SteamNetworkingSockets.SendMessageToConnection(h,pin.AddrOfPinnedObject(),(uint)message.Length,Constants.k_nSteamNetworkingSend_ReliableNoNagle,out _);
                if(result!=EResult.k_EResultOK)Drop(id,result.ToString());
            }finally{pin.Free();}
        }
        public void Drop(ulong id,string why)
        {
            if(!links.TryGetValue(id,out var h))return;
            links.Remove(id);Close(h);Lost?.Invoke(id,why);
        }
        public void Dispose()
        {
            if(!active)return;
            changed?.Dispose();
            foreach(var h in links.Values) Close(h);
            if(!host&&links.Count==0&&outbound!=HSteamNetConnection.Invalid) Close(outbound);
            links.Clear();
            if(listen!=HSteamListenSocket.Invalid)SteamNetworkingSockets.CloseListenSocket(listen);
            SteamAPI.Shutdown();active=false;
        }
    }
}