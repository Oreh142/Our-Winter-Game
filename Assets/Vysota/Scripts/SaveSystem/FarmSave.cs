using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace Vysota.Net
{
    public static class FarmSave
    {
        public const int CurrentFormat = 0x5659530C;

        // Offline bags and reconnect keys never enter the replicated world.
        sealed class SaveData
        {
            [Network(1)] public WorldState World;
            [Network(2)] public string[] Profiles;
            [Network(3)] public List<StoredPack> Absent;
        }
        public static string PathName=>Path.Combine(Application.persistentDataPath,"sovhoz.vys");
        // Reading the old slot is non-destructive. The first write goes to the new product's folder.
        public static string Previous=>Path.Combine(Path.GetDirectoryName(Application.persistentDataPath),"Vysota","sovhoz.vys");
        public static string ActivePath=>File.Exists(PathName)?PathName:Previous;
        public static bool Exists=>File.Exists(ActivePath);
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
            if(File.Exists(file)){
                // Keep the pre-upgrade farm apart from the rotating autosave backup.
                int original;
                using(var source=new BinaryReader(File.OpenRead(file)))
                    original=source.BaseStream.Length>=4?source.ReadInt32():0;
                string legacy=original==0x56595303?".v01":original==0x56595304?".v02":original==0x56595305?".v03":original==0x56595306?".v04":original==0x56595307?".v05":original==0x56595308?".v06":original==0x56595309?".v07":original==0x5659530A?".v08":original==0x5659530B?".v09":null;
                if(legacy!=null&&!File.Exists(file+legacy))File.Copy(file,file+legacy);
                File.Replace(file+".new",file,file+".bak");
            }
            else File.Move(file+".new",file);
        }
        public static WorldState Load(string file=null)
        {
            file??=ActivePath;
            using var b=new BinaryReader(File.OpenRead(file));
            int version=b.ReadInt32();
            if(version<0x56595303||version>CurrentFormat)throw new InvalidDataException("Другая версия сохранения");
            var check=b.ReadBytes(32);var data=b.ReadBytes(Wire.MaxBytes+1);
            using var hash=SHA256.Create();
            if(!System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(data),check))throw new InvalidDataException("Ошибка контрольной суммы");
            if(version>=0x5659530B)
            {
                var saved=version==CurrentFormat?Wire.Decode<SaveData>(data):Wire.DecodeV0B<SaveData>(data);
                var w=saved?.World;
                if(w?.Workers==null||saved.Profiles?.Length!=w.Workers.Count||saved.Absent==null)
                    throw new InvalidDataException("Ошибка списка игроков");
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
            var old=Wire.DecodeOldFarm(data,version&255);
            if(version>=0x56595309)return old;
            if(version<0x56595305)Upgrade(old);
            Production.EnsureTables(old);
            for(int island=0;island<=IslandPlots.IslandCount;island++)if(IslandPlots.Owned(old,island))Forestry.SeedGrove(old,island);
            return old;
        }
        internal static void Upgrade(WorldState w)
        {
            // Preserve the phase and the fraction of the old rail journey. Previously
            // bosses were scheduled at departure, so never create them a second time.
            float t=w.Time;
            w.Time=t<132?t*WorldQuery.SunsetAt/132:t<168?Mathf.Lerp(WorldQuery.SunsetAt,WorldQuery.NightAt,(t-132)/36):
                Mathf.Lerp(WorldQuery.NightAt,WorldQuery.DayLength,(t-168)/72);
            bool alive=w.Beasts.Exists(b=>WorldQuery.Boss(b.Kind));
            if(alive||(w.Orders<=2&&w.BossOrder>=w.Orders))w.Dispatch=0;
            else w.Dispatch=Mathf.Clamp01(w.Dispatch/25)*WorldQuery.TrainDuration;
            w.BossOrder=w.Dispatch>0?Mathf.Max(0,w.Orders-1):w.Orders;
            w.Incursion=alive?85:0;
            w.Beasts.RemoveAll(b=>!WorldQuery.Boss(b.Kind));
            w.Notice="";
            w.Wave=w.Time>=WorldQuery.NightAt?2:w.Time>=WorldQuery.SunsetAt?1:0;
        }
    }
}
