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
                foreach(int version in new[]{FarmSave.CurrentFormat-1,FarmSave.CurrentFormat+1})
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
