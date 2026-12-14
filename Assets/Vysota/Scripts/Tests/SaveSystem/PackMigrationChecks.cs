using System;
using System.IO;
using System.Linq;
using Vysota.Net;

namespace Vysota
{
    internal static class PackMigrationChecks
    {
        static void Check(bool ok, string detail)
        {
            if (!ok) throw new InvalidOperationException("Pack migration: " + detail);
        }

        internal static void Run()
        {
            // Generated with the 0A serializer at 12c9b60. Two workers and a stale rye slot.
            var body=Convert.FromBase64String(
                "AQEAAAAAAAAAAAAAAAAAAAEBBQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQUAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AQUAAAAAAAAAAAAAAAAAAAAAAAAAAAABBQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAED" +
                "AAIAAAAAAAAAAQAAAAAAAAADAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAA" +
                "FwAAAAAAAAABAwAFAAAABgAAAAcAAAACAAAAAQAAARgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADQAAAAAAAAAhAAAAAAAAABBAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAA" +
                "AAAAAAABAAAAAACwQAAAAAAAAKDAAAAAAAAAAAAAAAAAAQAAADRDAAAAAAsAAAABAgABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAZAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAQJBMQAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAZAAAAAAAAAACAAAAAAAAAAAAAAAAAAAAAQJBMgAAAAAAAAAAAAAAAAAAAAAA" +
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAMAAAAAAAAAAAAAAAED" +
                "AAAAAAAAAAAAAAAAAAAAAAABAAAAAgAAAA==");
            string path=Path.Combine(UnityEngine.Application.temporaryCachePath,Guid.NewGuid()+".test");
            try
            {
                using(var hash=System.Security.Cryptography.SHA256.Create())
                using(var file=new BinaryWriter(File.Create(path)))
                {
                    file.Write(0x5659530A);
                    file.Write(hash.ComputeHash(body));
                    file.Write(body);
                }
                var old=FarmSave.Load(path);
                var bag=old.Workers[0].Pack;
                Check(bag.Tier==1&&bag.Level(ItemId.Sickle)==2&&bag[ItemId.Axe]==1,"legacy tools");
                Check(bag[19].Count==3&&bag[21].Count==8&&bag[ItemId.Wood]==11&&bag[ItemId.Rye]==2,"legacy grid");
                Check(bag[ItemId.Boards]==3&&bag[ItemId.Sprinkler]==2&&bag[ItemId.Sapling]==23&&
                    old.Workshop.Rank==1&&old.Workers[1].Pack[ItemId.Boards]==0,"legacy personal stock");
                FarmSave.Save(old,path);
                FarmSave.Save(FarmSave.Load(path),path);
                Check(File.ReadAllBytes(path+".v08").Skip(36).SequenceEqual(body)&&
                    Wire.Encode(bag).SequenceEqual(Wire.Encode(FarmSave.Load(path).Workers[0].Pack)),"backup and second load");
            }
            finally
            {
                File.Delete(path);File.Delete(path+".bak");File.Delete(path+".v08");
            }
        }
    }
}
