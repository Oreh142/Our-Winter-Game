using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Vysota.Net;

namespace Vysota
{
    internal static class SaveChecks
    {
        static void Check(bool ok,string detail)
        {
            if(!ok)throw new InvalidOperationException("Save: "+detail);
        }

        // Produced by the unmodified V0C writer, with an active and a disconnected worker.
        const string V0C =
            "H4sIAAAAAAACCs3VXUhTURwA8Hv24ba0mubsy1ylWSsXBSEh0e7FwAyhxSrwJSs/WCA5cg2pEXtoMehhEAkqPWgsMmq4ehKC" +
            "de/El+hjIAiBFL3spUCiUoqgPP9zdtnm/rvUU+fl3nv+v/s/H/fccyo8nWcDN8cjQwvmN2n3bOO9wYz3SO+vusVl04+3sUjA" +
            "8+nREiFEUAshRqFUKRFGQqXeIAJBQgmZXcdlgr6N1DvVGCElRhLXrwBnQRaSbZU/i0hruvyaiIS4lTYEg0bvo6nvRw3MyS+K" +
            "TFEuNnLnKp5Pl30qY04UNWbNxF46oPDhyogzs7FknaAgzsI7wfP4MLeG5ZO5C2GunOdTNPJVsHyiopFvLR+vpDHedXy8ksZ4" +
            "1/NvzOfZjTkra1cWNcZRyfJZJY18VSyfKGnk28C+naisCue7auasSu4CL+JszMly7gJf5UKuGrq2oikH9O/4x/3F/4+QayN1" +
            "9nAXtBvzzYqI28TcdXBjo0Ys32bqPp86LzHX6ULcFurGRi+As4dbsXxbqbu2LEO8/uU5BXG11HkfTIB7V3sCc9uoq1mKg+te" +
            "8GOujrovlZPg5jvuYM5OXSbJ9p/gqzDmtlM3lR4B1+WYxNwOcJbbEH86cxdzO6kzJGMQb74axVw9daaJEYjfOHMFcw3UPTQl" +
            "Id40dwtzu6hLnR6G+EWzC3ON1C0mpiHeNnQMc7vhezSnIa78bsfcHuoOHp6CeMewgDkHdUrwNcTd97/JiNtLXfzZB3AtGTO2" +
            "TvdRF/z6HtxcewD7P5qo84Seg3s8M485J+z59ifgfgo2SeNIZRUJseBYVGOHWjXO8VKlh1/bChvVn+zvgYQNlWriKvXOpt5Z" +
            "4Fxi54lBPTF06p6brTOo25TxnzqKl5D8N7os72DXw+5czXfV7DwavAODfnrzn04AKfd3+1oG+vr6L13u/QOt/5Z+XwoAAA==";

        static void Upgrade(string path)
        {
            using var source = new MemoryStream(Convert.FromBase64String(V0C));
            using var compressed = new System.IO.Compression.GZipStream(source,System.IO.Compression.CompressionMode.Decompress);
            using var file = new MemoryStream();
            compressed.CopyTo(file);
            byte[] old = file.ToArray();
            File.WriteAllBytes(path,old);
            var world = FarmSave.Load(path);
            Check(world.Seed==941 && world.Workers.Single().Profile=="host" && world.Absent.Single().Profile=="tcp:offline","V0C profiles");
            Check(old.SequenceEqual(File.ReadAllBytes(path)),"V0C changed on load");
            FarmSave.Save(world,path);
            Check(old.SequenceEqual(File.ReadAllBytes(path+".bak")),"V0C backup");
            var current=File.ReadAllBytes(path);
            Check(BitConverter.ToInt32(current,0)==FarmSave.CurrentFormat && current.Skip(4).SequenceEqual(old.Skip(4)),"V0C field order");
            Check(Wire.Encode(world).SequenceEqual(Wire.Encode(FarmSave.Load(path))),"V0D reload");
        }

        public static void Run()
        {
            string path=Path.Combine(Application.temporaryCachePath,Guid.NewGuid()+".test");
            void Reject(byte[] bytes,string detail)
            {
                File.WriteAllBytes(path,bytes);
                try { FarmSave.Load(path); throw new Exception("Accepted "+detail); }
                catch(InvalidDataException) {}
                Check(bytes.SequenceEqual(File.ReadAllBytes(path)),detail+" modified on load");
            }

            try
            {
                Upgrade(path);
                var world=Farm.Create(1978);
                var worker=Farm.Join(world,1,"А");
                worker.Profile="host";
                worker.HoldItem(ItemId.WateringCan);
                FarmSave.Save(world,path);
                var current=File.ReadAllBytes(path);
                Check(BitConverter.ToInt32(current,0)==FarmSave.CurrentFormat,"version");
                var loaded=FarmSave.Load(path).Workers.Single();
                Check(loaded.Profile==worker.Profile&&loaded.Pack.Held.Id==ItemId.WateringCan,"profile and active item");

                world.Day++;
                FarmSave.Save(world,path);
                Check(current.SequenceEqual(File.ReadAllBytes(path+".bak")),"previous save");
                foreach(int version in new[]{FarmSave.CurrentFormat-2,FarmSave.CurrentFormat+1})
                {
                    var bytes=(byte[])current.Clone();
                    BitConverter.GetBytes(version).CopyTo(bytes,0);
                    Reject(bytes,"other version");
                }
                current[current.Length-1]^=1;
                Reject(current,"checksum");
                Reject(new byte[3],"truncated header");
                world.Islands=1;
                FarmSave.Save(world,path);
                Reject(File.ReadAllBytes(path),"retired islands");
            }
            finally
            {
                File.Delete(path);File.Delete(path+".bak");File.Delete(path+".new");
            }
        }
    }
}
