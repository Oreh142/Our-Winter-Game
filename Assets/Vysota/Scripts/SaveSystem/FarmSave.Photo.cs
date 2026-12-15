using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Vysota.Net
{
    public static partial class FarmSave
    {
        // A disposable local thumbnail. Never part of the world, its backup or a packet.
        // The first digest identifies the exact saved body, even after restoring a .bak.
        const int DigestSize=32, MaxPhotoBytes=2*1024*1024;
        public static string PhotoPath(string file)=>file+".preview";

        static bool Matches(string file,byte[] digest)
        {
            if(digest?.Length!=DigestSize||!File.Exists(file))return false;
            using var reader=new BinaryReader(File.OpenRead(file));
            if(reader.BaseStream.Length<=sizeof(int)+DigestSize)return false;
            int format=reader.ReadInt32();
            return format>=0x56595314&&format<=CurrentFormat&&reader.ReadBytes(DigestSize).SequenceEqual(digest);
        }

        public static void WritePhoto(string file,byte[] digest,byte[] png)
        {
            if(png==null||png.Length==0||png.Length>MaxPhotoBytes||!Matches(file,digest))return;
            string path=PhotoPath(file),temp=path+".new";
            using var hash=SHA256.Create();
            using(var writer=new BinaryWriter(File.Create(temp)))
            {
                writer.Write(digest);
                writer.Write(hash.ComputeHash(png));
                writer.Write(png);
            }
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }

        public static byte[] ReadPhoto(string file)
        {
            string path=PhotoPath(file);
            if(!File.Exists(path))return null;
            using var reader=new BinaryReader(File.OpenRead(path));
            long size=reader.BaseStream.Length-2*DigestSize;
            if(size<=0||size>MaxPhotoBytes||!Matches(file,reader.ReadBytes(DigestSize)))return null;
            var check=reader.ReadBytes(DigestSize);
            var png=reader.ReadBytes((int)size);
            using var hash=SHA256.Create();
            return png.Length==size&&hash.ComputeHash(png).SequenceEqual(check)?png:null;
        }

        static void ClearPhoto(string file)
        {
            try
            {
                File.Delete(PhotoPath(file));
                File.Delete(PhotoPath(file)+".new");
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }
}
