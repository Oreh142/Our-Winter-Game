using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace Vysota.Net
{
    public static partial class FarmSave
    {
        const int PreviousFormat = 0x5659530E;
        public const int CurrentFormat = 0x56595319;

        // Offline bags and reconnect keys never enter the replicated world.
        sealed class SaveData
        {
            [Network(1)] public WorldState World;
            [Network(2)] public string[] Profiles;
            [Network(3)] public List<StoredPack> Absent;
        }
        public const int SlotCount = 3;
        public static string PathName => SlotPath(1);

        // Slot one keeps the original farm and its backup in place.
        public static string SlotPath(int slot, string directory = null)
        {
            if (slot < 1 || slot > SlotCount) throw new System.ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(directory ?? Application.persistentDataPath,
                slot == 1 ? "sovhoz.vys" : $"sovhoz-{slot}.vys");
        }

        public static System.DateTime? SlotStamp(int slot,string directory)
        {
            string file=SlotPath(slot,directory);
            return File.Exists(file)?File.GetLastWriteTimeUtc(file):null;
        }

        // A confirmation only applies to the version the player saw. Remove the
        // normal working files first and the live slot last. Preserve historical
        // pre-migration backups, which are never used to populate an empty slot.
        public static bool TryDeleteSlot(int slot,string directory,System.DateTime stamp)
        {
            string file=SlotPath(slot,directory);
            try
            {
                // A locked or read-only farm must keep its recovery files, too.
                using(File.Open(file,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                {
                    if(SlotStamp(slot,directory)!=stamp)return false;
                    File.Delete(file+".new");
                    File.Delete(file+".bak");
                }
                if(SlotStamp(slot,directory)!=stamp)return false;
                File.Delete(file);
                ClearPhoto(file);
                return !File.Exists(file);
            }
            catch(IOException){return false;}
            catch(System.UnauthorizedAccessException){return false;}
        }

        // The rolling .bak changes at every autosave. Preserve the original bytes of a
        // legacy slot separately on its first replacement, never while listing/loading.
        static void KeepLegacySlot(string file)
        {
            int format;
            using(var input=new BinaryReader(File.OpenRead(file)))
            {
                if(input.BaseStream.Length<sizeof(int)+32)return;
                format=input.ReadInt32();
            }
            if(format<PreviousFormat||format>=CurrentFormat)return;
            string backup=file+".pre-"+(format&255).ToString("X2")+".bak";
            if(!File.Exists(backup))File.Copy(file,backup);
        }

        public static byte[] Save(WorldState world,string file=null)
        {
            file??=PathName;
            var body=Wire.Encode(new SaveData {
                World=world, Profiles=world.Workers.ConvertAll(p=>p.Profile).ToArray(), Absent=world.Absent
            });
            using var hash=SHA256.Create();
            byte[] digest=hash.ComputeHash(body);
            using(var b=new BinaryWriter(File.Create(file+".new"))){
                b.Write(CurrentFormat);b.Write(digest);b.Write(body);
            }
            if(File.Exists(file))
            {
                KeepLegacySlot(file);
                File.Replace(file+".new",file,file+".bak");
            }
            else File.Move(file+".new",file);
            return digest;
        }
        static void ImportLayout(WorldState w,FarmLayout scene)
        {
            var old=w.Objects;
            var dispatch=w.Sites.Find(s=>s.Id==w.DispatchDepot&&s.Kind==SiteKind.Depot)
                ??throw new InvalidDataException(Loc.Get("Save.MissingStation"));
            w.Sites.RemoveAll(s=>s.Kind is SiteKind.Depot or SiteKind.Well);
            w.Objects=new List<FarmObject>();
            var layout=w.Layout;
            layout.Validate();
            var states=new Dictionary<MechanicPlacement,FarmObject>();
            foreach(var placement in layout.Objects)
            {
                if(placement.Settings.Landmark)continue;
                if(states.Count>=old.Count||old[states.Count].State.Kind!=placement.Kind)
                    throw new InvalidDataException(Loc.Get("Save.ChangedObject"));
                states.Add(placement,old[states.Count]);
            }
            if(states.Count!=old.Count)throw new InvalidDataException(Loc.Get("Save.ExtraObject"));

            // The old layout had no zones. Resolve only identical placements, once during import.
            scene??=layout;
            var unmatched=new List<MechanicPlacement>(layout.Objects);
            foreach(var place in scene.Objects)
            {
                int index=unmatched.FindIndex(item=>SamePlacement(item,place));
                if(index<0)throw new InvalidDataException(Loc.Get("Save.LayoutChanged"));
                var original=unmatched[index];
                unmatched.RemoveAt(index);
                if(states.TryGetValue(original,out var existing))
                {
                    w.Objects.Add(existing);
                    continue;
                }
                int id=++w.NextId;
                if(place.Settings is RailwayStation&&place.Frame.Pos.Equals(dispatch.Pos))w.DispatchDepot=id;
                w.Objects.Add(new FarmObject {Id=id,State=place.Settings.Instantiate()});
            }
            if(unmatched.Count!=0)throw new InvalidDataException(Loc.Get("Save.LayoutChanged"));
            w.Layout=scene;
        }

        static bool SamePlacement(MechanicPlacement a,MechanicPlacement b)
        {
            if(a.Kind!=b.Kind||a.Frame.Pos!=b.Frame.Pos||!Mathf.Approximately(a.Frame.Yaw,b.Frame.Yaw)||
                a.Points.Count!=b.Points.Count||!Mathf.Approximately(a.Radius,b.Radius))return false;
            if(a.Settings is Bench bench&&bench.Lookout!=((Bench)b.Settings).Lookout)return false;
            if(a.Settings is FishYard yard&&yard.Species!=((FishYard)b.Settings).Species)return false;
            foreach(var point in a.Points)
            {
                var other=b.Points.Find(candidate=>candidate.Key==point.Key)?.Local;
                if(other==null||other.Pos!=point.Local.Pos||!Mathf.Approximately(other.Yaw,point.Local.Yaw))return false;
            }
            return true;
        }

        public static WorldState Load(string file=null,FarmLayout scene=null)
        {
            using var b=new BinaryReader(File.OpenRead(file??PathName));
            string incompatible=Loc.Get("Save.Incompatible");
            if(b.BaseStream.Length<sizeof(int)+32)throw new InvalidDataException(Loc.Get("Save.Corrupt"));
            int format = b.ReadInt32();
            if(format < PreviousFormat || format > CurrentFormat)throw new InvalidDataException(incompatible);
            var check=b.ReadBytes(32);
            var data=b.ReadBytes(Wire.MaxBytes+1);
            using var hash=SHA256.Create();
            if(!System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(data),check))throw new InvalidDataException(Loc.Get("Save.Checksum"));

            var saved=format==CurrentFormat?Wire.Decode<SaveData>(data):Wire.DecodeLegacy<SaveData>(data,format&255);
            var w=saved?.World;
            if(w?.Workers==null||saved.Profiles?.Length!=w.Workers.Count||saved.Absent==null)
                throw new InvalidDataException(Loc.Get("Save.PlayerList"));
            if(w.Cars==null||w.Cars.Count==0||w.Cars.Contains(null))throw new InvalidDataException(Loc.Get("Save.Cars"));
            if(w.Islands!=0||w.Cars.Exists(car=>car.BaseIsland!=0))throw new InvalidDataException(incompatible);
            var keys=new HashSet<string>();
            for(int i=0;i<w.Workers.Count;i++)
            {
                var p=w.Workers[i];
                if(p?.Pack==null||saved.Profiles[i]!=null&&!keys.Add(saved.Profiles[i]))
                    throw new InvalidDataException(Loc.Get("Save.PlayerPack"));
                p.Profile=saved.Profiles[i];
            }
            foreach(var entry in saved.Absent)
                if(entry?.Pack==null||string.IsNullOrEmpty(entry.Profile)||!keys.Add(entry.Profile))
                    throw new InvalidDataException(Loc.Get("Save.StoredPack"));
            if(format<0x56595310)ImportLayout(w,scene);
            w.Absent=saved.Absent;
            // Format 13 already has equipment and a living meadow. Replaying the old
            // conversion would drop paid implements and reseed cleared ground.
            if(format<0x56595313)HomesteadMigration.Import(w);
            else if(format==0x56595313&&(w.Works==null||w.Works.Equipment>31||w.Works.Tool>Implement.Tank))
                throw new InvalidDataException(incompatible);
            FarmLayout.CheckWorld(w);
            if(format<0x56595319)FieldSupplies.Import(w);
            return w;
        }
    }
}
