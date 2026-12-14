using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace Vysota.Net
{
    public static class FarmSave
    {
        const int LegacyFormat = 0x5659530C;
        public const int CurrentFormat = 0x5659530D;

        // Offline bags and reconnect keys never enter the replicated world.
        sealed class SaveData
        {
            [Network(1)] public WorldState World;
            [Network(2)] public string[] Profiles;
            [Network(3)] public List<StoredPack> Absent;
        }
        public static string PathName=>Path.Combine(Application.persistentDataPath,"sovhoz.vys");
        public static bool Exists=>File.Exists(PathName);

        public static void Save(WorldState world,string file=null)
        {
            file??=PathName;
            var body=Wire.Encode(new SaveData {
                World=world, Profiles=world.Workers.ConvertAll(p=>p.Profile).ToArray(), Absent=world.Absent
            });
            using var hash=SHA256.Create();
            using(var b=new BinaryWriter(File.Create(file+".new"))){
                b.Write(CurrentFormat);b.Write(hash.ComputeHash(body));b.Write(body);
            }
            if(File.Exists(file))File.Replace(file+".new",file,file+".bak");
            else File.Move(file+".new",file);
        }
        public static WorldState Load(string file=null)
        {
            using var b=new BinaryReader(File.OpenRead(file??PathName));
            const string incompatible="Сохранение несовместимо. Начните новую смену.";
            if(b.BaseStream.Length<sizeof(int)+32)throw new InvalidDataException("Повреждено сохранение");
            int format = b.ReadInt32();
            if(format != CurrentFormat && format != LegacyFormat)throw new InvalidDataException(incompatible);
            var check=b.ReadBytes(32);
            var data=b.ReadBytes(Wire.MaxBytes+1);
            using var hash=SHA256.Create();
            if(!System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(data),check))throw new InvalidDataException("Ошибка контрольной суммы");

            // V0C has the same ordered fields. Backing fields and change masks are implementation details.
            var saved=(SaveData)Wire.Decode(typeof(SaveData),data,0,format==LegacyFormat);
            var w=saved?.World;
            if(w?.Workers==null||saved.Profiles?.Length!=w.Workers.Count||saved.Absent==null)
                throw new InvalidDataException("Ошибка списка игроков");
            if(w.Cars==null||w.Cars.Count==0||w.Cars.Contains(null))throw new InvalidDataException("Повреждён автопарк");
            if(w.Islands!=0||w.Cars.Exists(car=>car.BaseIsland!=0))throw new InvalidDataException(incompatible);
            var keys=new HashSet<string>();
            for(int i=0;i<w.Workers.Count;i++)
            {
                var p=w.Workers[i];
                if(p?.Pack==null||saved.Profiles[i]!=null&&!keys.Add(saved.Profiles[i]))
                    throw new InvalidDataException("Ошибка рюкзака игрока");
                p.Profile=saved.Profiles[i];
            }
            foreach(var entry in saved.Absent)
                if(entry?.Pack==null||string.IsNullOrEmpty(entry.Profile)||!keys.Add(entry.Profile))
                    throw new InvalidDataException("Ошибка сохранённого рюкзака");
            w.Absent=saved.Absent;
            return w;
        }
    }
}
