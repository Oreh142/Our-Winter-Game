using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;

namespace Vysota.Net
{
    public static class FarmSave
    {
        const int PreviousFormat = 0x5659530E;
        public const int CurrentFormat = 0x56595310;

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
            if(format!=CurrentFormat)ImportLayout(w,scene);
            FarmLayout.CheckWorld(w);
            w.Absent=saved.Absent;
            return w;
        }
    }
}
