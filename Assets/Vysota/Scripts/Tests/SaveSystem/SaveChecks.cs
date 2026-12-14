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

        static void Upgrade(string path,bool isV0E)
        {
            // Actual files produced by the 0E and 0F writers.
            const string oldest =
                "H4sIAAAAAAAACp2UPUjDQBTH79LvVmtazSTo4uCg0sHBRb3gIM4WQXBQsKMo2snFghSqS1116qhQpIvopKng4iA6Ci6Cuzh" +
                "YV5O8d5fm41LxQcjde7/7v/dyd8kur64crL2dN38mD2c3MpXiU71YHX69zn08drZfZrYSt1OflFIijNIYCbOQsCQUtoISKg" +
                "m1DHg3DBkhlio+1aQVcxQQZm10tPlqr6NieAniJZiX0D0O5nYohHbGm7bvfX9Cp2enV87kcvHLzjhaPdLJzciDmLg/TE2Ht" +
                "ixfA0skjMtTnsvpH0iP0/wiWBqxNRTA3M5j89FE790Hw2cXERPQPBuIM3eV3RE0xe2p6RLOzEGigekdrn7/PRcFzrjzYdQF" +
                "x5CbD9YTRykOHGPBnLAELCrgt2aGhEtCL5wjbQmXwiJQZ0fGpUHPQK4i4zKoh/F1GdcHevyKSPX6Qa+A+yXtNwt6nJP2O4B" +
                "5GUyl/aqQ10CuJuNyoKfqPfTyoMd6cYPE3jvW9oXd3BBwquCUYE4Dju8bHHDHfPcNHC0GM3GtRGx6wR7J/6NhtonvJW9S5f" +
                "nE1hvLCd28GDlXPmUfa8vS4pJmROeq8EVFl7F/1Sk3/sP+u8W7xpRG7A22Nk8TPkLj5dJeubRrlvoLoozoIj8HAAA=";
            const string previous =
                "H4sIAL/UH2sC/53Wa0hTURwA8Hvm5iPfpmWZaWWlaaYtTAzcvVj2gsqKYkHpyH3KcpRQqMQgBAXTLKNmX+whQT4So5QMvNP0Q0oP" +
                "iZKiYh+yqEBMNKMvef7n3jt3t/9GHRjbzv93Xv977j03/IDxkG7WNPWnZX/ZntCj1fkX20YjzJtPzhaOZ3f//sJPBLffJoRwSiFE" +
                "x3krXsJIyFsLwhEk1Cmy72aRoK2lb41br4E05uxBwrxdqrDLrdUVVlEtOLXg1UJQVfCuFRqOzCS3QZ2jPE0gTbaHzj8d2ydhxISq" +
                "GoHrWT6o/CHq3FQLznw1S7PkeHkEIg/nTAGTqsq5pEiz46APDWOulbToleUT4j35dASiV11GMj/z8kQ5VU6lK+e2SA/Ob+6j9ToN" +
                "jqvvn87VMif2edho87FOcgbP/Skbyp85nvcyLi0BrFGGlG5eRFwgW4vsODviglh/cj9FmFvA+hMlV425YGlRUnwf5kJc52fBXKi0" +
                "XsHHesOk/gQf6w1nTs4zut4INm4z72N+kdKeEXy4KNd1WDG3kF073u4WdnXRzEXYOfWjydXFMCeK8ze4m7MaFtG9Vd+fAvPb4Uj3" +
                "fH9YDYupS6gqhHHvWAZ5xMUyVwGuyabD+ltC3Y+CIoE5owFxS6lrspkE9tzKw/qLoy7VcRnm1VD+BnPLqOvOH4H4WO8kto54GLd4" +
                "GFzO+G474pZTd/b7ADjt0DnMJVCn6ewCF/uqAXOJ1D091gBu6Hod5lZQV2CygLv34QLmVlJXUdIIrmfrfcytou6mMRFcVukY5pKo" +
                "2xV8CfbVx5ZRzK2m7lqgGeJ1mcOYW0PdQG0lxLsmbmBuLXWl0zaIG+IbMZdMnf7bXYhnfT2PuRTqKvdehXhujR5z66gbMz2B+Gt7" +
                "FuZSqRNfjED8XW8Y5tKoO2X+DPHInF99iFtPXWzrJ3BHRh9h+zSdugfbHoOL3oLu5w3U/bzyDNzMwTjs/sigrjjlJTjjrZ2Yy6Ru" +
                "qrYDXEjrYcxtpM7yvAfciexKzNHXgYC34+2wr/wd7wVvh6FS0cmrXgOU2KY8H29/3koxMirxLzOfKTOfhvqkSCUepfyKUX4FwVHM" +
                "jlCtckhqlGNGrtMqT2bdf80VL1bxX1v4u7zP+MGhFC0dJnI6A0pKj5tKcjLn5voXAbFKlfoLAAA=";
            string sample=isV0E?oldest:previous;
            using var compressed=new MemoryStream(Convert.FromBase64String(sample));
            using var gzip=new System.IO.Compression.GZipStream(compressed,System.IO.Compression.CompressionMode.Decompress);
            using(var target=File.Create(path))gzip.CopyTo(target);
            var original=File.ReadAllBytes(path);
            var world=FarmSave.Load(path);
            var ordered=Wire.Decode<FarmLayout>(Wire.Encode(world.Layout));
            ordered.Objects.Reverse();
            var imported=FarmSave.Load(path,ordered);
            Check(imported.Layout==ordered&&FarmObject.Find(imported,imported.DispatchDepot).State is RailwayStation,
                "match imported placements to current scene");
            ordered.Objects[0].Frame.Pos+=Vector3.right;
            try { FarmSave.Load(path,ordered);throw new Exception("accepted modified scene"); }
            catch(InvalidDataException) {}
            Check((isV0E?world.Seed==937&&world.Money==138&&world.Workers.Single().Profile=="tester":world.Seed==193)&&
                world.Objects.Count==world.Layout.Objects.Count&&world.Objects.Exists(o=>o.State is Well),"legacy placement migration");
            Check(File.ReadAllBytes(path).SequenceEqual(original),"legacy unchanged on read");
            FarmSave.Save(world,path);
            Check(File.ReadAllBytes(path+".bak").SequenceEqual(original)&&
                Wire.Encode(FarmSave.Load(path)).SequenceEqual(Wire.Encode(world)),"legacy backup and upgrade");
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
                Upgrade(path,true);
                Upgrade(path,false);
                var world=Farm.Create(1978);
                var worker=Farm.Join(world,1,"A");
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
                foreach(int version in new[]{0x5659530C,0x5659530D,FarmSave.CurrentFormat+1})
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
