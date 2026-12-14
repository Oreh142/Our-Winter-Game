using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Vysota.Net
{
    // Transport events always arrive on the game thread. Both implementations preserve order.
    public interface ITransport:IDisposable
    {
        event Action<ulong> Connected;
        event Action<ulong,string> Lost;
        event Action<ulong,byte[]> Received;
        void Start(bool host,string address);
        ulong HostId {get;}
        string Label {get;}
        void Pump();
        void Send(ulong peer,byte[] message);
        void Drop(ulong peer,string cause);
    }

    public sealed class SocketTransport:ITransport
    {
        public event Action<ulong> Connected;
        public event Action<ulong,string> Lost;
        public event Action<ulong,byte[]> Received;
        public ulong HostId=>1;
        int port=27480;
        public string Label=>"TCP   /   "+port;
        ulong next=2;
        TcpListener listener;
        TcpClient pending;
        Task connect;
        sealed class Link
        {
            public Socket Socket;
            public byte[] Input=new byte[8192];
            public int Used,Offset,Backlog;
            public Queue<byte[]> Output=new();
        }
        readonly Dictionary<ulong,Link> links=new();
        readonly List<ulong> peers=new();
        public void Start(bool host,string address)
        {
            string[] parts=address.Split(':');
            if(parts.Length==2)port=int.Parse(parts[1]);
            if(host){
                listener=new TcpListener(IPAddress.Any,port);
                listener.Start(8);
            }else{
                pending=new TcpClient(AddressFamily.InterNetwork);
                connect=pending.ConnectAsync(parts[0],port);
            }
        }
        void Add(ulong id,Socket s)
        {
            s.Blocking=false;s.NoDelay=true;
            links.Add(id,new Link{Socket=s});
            Connected?.Invoke(id);
        }
        public void Pump()
        {
            if(connect!=null&&connect.IsCompleted){
                var task=connect;connect=null;
                task.GetAwaiter().GetResult();
                Add(HostId,pending.Client);
            }
            if(listener!=null&&listener.Pending()){
                var c=listener.AcceptSocket();
                if(links.Count>=7)c.Dispose();else Add(next++,c);
            }
            peers.Clear();peers.AddRange(links.Keys);
            foreach(var id in peers)
            {
                if(!links.TryGetValue(id,out var link))continue;
                try{
                    Flush(link);
                    var socket=link.Socket;
                    for(int loop=0;loop<8&&socket.Poll(0,SelectMode.SelectRead);loop++)
                    {
                        if(link.Used==link.Input.Length)Array.Resize(ref link.Input,Math.Min(Wire.MaxBytes+4,link.Used*2));
                        int got=socket.Receive(link.Input,link.Used,link.Input.Length-link.Used,SocketFlags.None);
                        if(got==0){Drop(id,"Соединение закрыто");break;}
                        link.Used+=got;
                        int cursor=0;
                        while(link.Used-cursor>=4){
                            int size=BitConverter.ToInt32(link.Input,cursor);
                            if(size<8||size>Wire.MaxBytes)throw new InvalidDataException();
                            if(link.Used-cursor<size+4)break;
                            byte[] data=new byte[size];
                            Buffer.BlockCopy(link.Input,cursor+4,data,0,size);cursor+=4+size;
                            Received?.Invoke(id,data);
                            if(!links.ContainsKey(id))break;
                        }
                        if(!links.ContainsKey(id))break;
                        if(cursor!=0){
                            link.Used-=cursor;
                            Buffer.BlockCopy(link.Input,cursor,link.Input,0,link.Used);
                        }
                    }
                }catch(SocketException e)when(e.SocketErrorCode==SocketError.WouldBlock){}
                catch(Exception e){Drop(id,e.Message);}
            }
        }
        static void Flush(Link link)
        {
            for(int i=0;i<16&&link.Output.Count>0;i++){
                var a=link.Output.Peek();
                int count=link.Socket.Send(a,link.Offset,a.Length-link.Offset,SocketFlags.None,out var error);
                if(error==SocketError.WouldBlock)return;
                if(error!=SocketError.Success||count<=0)throw new SocketException((int)error);
                link.Offset+=count;link.Backlog-=count;
                if(link.Offset==a.Length){link.Output.Dequeue();link.Offset=0;}
            }
        }
        public void Send(ulong peer,byte[] message)
        {
            if(!links.TryGetValue(peer,out var link))return;
            if(link.Backlog>1024*1024){Drop(peer,"Медленное соединение");return;}
            var a=new byte[4+message.Length];
            Buffer.BlockCopy(BitConverter.GetBytes(message.Length),0,a,0,4);
            Buffer.BlockCopy(message,0,a,4,message.Length);
            link.Output.Enqueue(a);link.Backlog+=a.Length;
            try{Flush(link);}catch(SocketException e){Drop(peer,e.Message);}
        }
        public void Drop(ulong peer,string cause)
        {
            if(!links.TryGetValue(peer,out var link))return;
            links.Remove(peer);link.Socket.Dispose();Lost?.Invoke(peer,cause);
        }
        public void Dispose()
        {
            listener?.Stop();pending?.Dispose();
            foreach(var l in links.Values)l.Socket.Dispose();
            links.Clear();
        }
    }
}