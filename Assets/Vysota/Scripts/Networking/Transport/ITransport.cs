using System;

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
}
