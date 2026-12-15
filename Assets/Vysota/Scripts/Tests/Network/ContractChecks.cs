using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    internal static class ContractChecks
    {
        static void Check(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException("Network contract: "+message);
        }

        public static void Run()
        {
            History();
            Calls();
            Replication();
        }

        static void History()
        {
            string Normalize(string s) => s.Replace("\r\n","\n").Trim();
            var active = Normalize(RpcCatalog.Schema).Split('\n').ToDictionary(s => s.Substring(0,8));
            var history=Normalize(ContractHistory.V0D+"\n"+ContractHistory.AddedV0E+"\n"+ContractHistory.AddedV0F+"\n"+ContractHistory.AddedV10+"\n"+ContractHistory.AddedV11+"\n"+ContractHistory.AddedV12+"\n"+ContractHistory.AddedV13+"\n"+ContractHistory.AddedV15+"\n"+ContractHistory.AddedV16+"\n"+ContractHistory.AddedV17+"\n"+ContractHistory.AddedV18+"\n"+ContractHistory.AddedV19).Split('\n');
            var retired=ContractHistory.RetiredV10.Split(' ');
            foreach(var key in retired)
                Check(!active.ContainsKey(key)&&history.Count(s=>s.StartsWith(key,StringComparison.Ordinal))==1,
                    "reserved key reused or lost: "+key);
            foreach (var row in history)
                if(!retired.Contains(row.Substring(0,8)))Check(active.TryGetValue(row.Substring(0,8),out var value) && value==row,
                    "changed or retired key without migration: "+row);
            Check(RpcBus.Protocol==0x5619 && FarmSave.CurrentFormat==0x56595319 && history.Length==active.Count+retired.Length,
                "version the protocol, save and contract history together");

            var identity=new BuildIdentity("build","rules");
            var guest=identity.Packet;
            guest.SchemaHash="other";
            Check(identity.Compare(guest)!=null,"reject different schema");
        }

        static void Calls()
        {
            var session=new Session(null,new BuildIdentity("solo","rules"));
            session.Start(true,"",Farm.Create(941));
            Check(session.Me.OnBus,"new solo game starts aboard");
            Farm.Tick(session.World,BusTrip.Active(session.World).Duration+.1f);
            Check(!session.Me.OnBus,"solo disembark");
            var me=session.Me;
            var world=session.World;
            var tree=world.Sites.First(t=>t.Kind==SiteKind.Tree);
            me.Pos=tree.Pos+Vector3.back*2;
            me.HoldItem(ItemId.Axe);
            var events=new List<string>();
            session.Feedback=events.Add;
            byte[] before=Wire.Encode(world);
            var decision=session.Preview.For(tree).ChopTree();
            Check(decision.Allowed && events.Count==0 && before.SequenceEqual(Wire.Encode(world)),"entity preview");
            session.Rpc.For(tree).ChopTree();
            Check(tree.Cuts==1,"instance RPC");
            world.Sites.Remove(tree);
            before=Wire.Encode(world);
            Check(!session.Rpc.For(tree).ChopTree().Allowed && before.SequenceEqual(Wire.Encode(world)),"stale entity");
            events.Clear();
            session.Clients.For(99).ShowMessage("unrelated");
            session.Clients.Caller.ShowMessage("self");
            session.Clients.All.ShowMessage("all");
            Check(events.SequenceEqual(new[]{"self","all"}),"local ClientRpc delivery");
            Check(Wire.Encode(Requests.PlantTree(Vector3.zero)).Length==12 &&
                  Wire.Encode(Requests.Sell()).Length==0,"only declared arguments");
        }

        static void Replication()
        {
            const ulong guest=ulong.MaxValue-7;
            var host=Farm.Create(17);
            Farm.Join(host,1,"Host");
            var worker=Farm.Join(host,guest,"Guest");
            var frames=new Dictionary<ulong,(bool patch,byte[] bytes)>();
            var server=new WorldReplication((id,patch,data)=>frames[id]=(patch,data));
            var client=new WorldReplication(null);
            WorldState replica=null;
            float time=0;
            void Send()
            {
                frames.Clear();
                server.Broadcast(host,time+=.01f);
            }
            void Receive()
            {
                var frame=frames[guest];
                replica=client.Install(frame.bytes,guest,replica==null?null:WorldQuery.Player(replica,guest),frame.patch);
            }
            void Sync()
            {
                Send();
                Receive();
                Check(Wire.Encode(host).SequenceEqual(Wire.Encode(replica)),"delta differs from full snapshot "+client.Revision);
            }

            server.Join(guest,host);
            Sync();
            var first=replica.Sites[0];
            host.Sites[0].Tank=host.Sites[0].Tank;
            Sync();
            Check(frames[guest].patch && frames[guest].bytes.Length<=6,"no-op tick");
            host.Sites[0].Tank++;
            Sync();
            Check(ReferenceEquals(first,replica.Sites[0]) && first.Tank==host.Sites[0].Tank,"update existing object");

            var added=new Site{Id=++host.NextId,Kind=SiteKind.Tree,Pos=new Vector3(1.33f,0,4.87f)};
            host.Sites.Insert(2,added);
            host.Sites.RemoveAt(5);
            host.Nursery.Pens.Add(new FishPen{Id=++host.NextId,Kind=MountKind.Spark});
            host.Cars.Add(new ParkedCar());
            host.Cars[0].Style.Installed=3;
            host.Career.Skills[2]++;
            host.Workshop.Home[0]++;
            host.Beasts.Add(new Beast{Id=++host.NextId});
            worker.Pack.TryAdd(ItemId.Wood,2);
            worker.Pack.TrySelect(2);
            worker.Pack.Tier++;
            Sync();
            host.Sites.Reverse();
            Sync();
            Check(ReferenceEquals(first,replica.Sites.Last()),"preserve identities on reorder");
            host.Beasts[0].Storm=new LeviathanStorm{Active=true};
            host.Sites.Remove(added);
            host.Nursery.Pens.Clear();
            Sync();
            host.Beasts[0].Storm.Spent=ulong.MaxValue;
            Sync();
            host.Beasts[0].Storm=null;
            Sync();

            var random=new System.Random(33);
            for (int i=0;i<100;i++)
            {
                host.Sites[random.Next(host.Sites.Count)].Growth=(float)random.NextDouble();
                host.Career.Ledgers[random.Next(5)]++;
                var move=PackInventory.StackMove(worker.Pack,random.Next(36),random.Next(36),i%2==0);
                FarmCommands.Apply(host,guest,move);
                Sync();
            }

            byte[] old=Wire.Encode(replica);
            host.Money++;
            host.Sites[0].Tank++;
            Send();
            var truncated=frames[guest].bytes.Take(frames[guest].bytes.Length-1).ToArray();
            try
            {
                client.Install(truncated,guest,WorldQuery.Player(replica,guest),true);
                throw new Exception("Truncated update accepted");
            }
            catch (EndOfStreamException) { }
            Check(old.SequenceEqual(Wire.Encode(replica)),"partial patch mutation");
            // Discard the complete patch too. The next revision cannot be applied to this basis.
            host.Money++;
            Send();
            Receive();
            Check(client.NeedSnapshot && old.SequenceEqual(Wire.Encode(replica)),"missing revision");
            server.Refresh(guest);
            Sync();
            Check(!client.NeedSnapshot && !frames[guest].patch,"resync");
            Farm.Join(host,3,"Late");
            server.Join(3,host);
            host.Career.XP++;
            Sync();
            Check(frames[guest].patch && !frames[3].patch,"independent join baseline");
            var late=new WorldReplication(null).Install(frames[3].bytes,3,null,false);
            Check(Wire.Encode(replica).SequenceEqual(Wire.Encode(late)),"late join without event replay");
        }
    }
}
