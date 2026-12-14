using System;
using System.IO;

namespace Vysota.Net
{
    // Each peer has an ordered reliable stream. Small unchanged gaps cost less than an extra run.
    public static class Delta
    {
        public static byte[] Diff(byte[] prev,byte[] next)
        {
            using var s=new MemoryStream();
            using var w=new BinaryWriter(s);
            w.Write(next.Length);
            int p=0;
            while(p<next.Length)
            {
                if(p<prev.Length && prev[p]==next[p]){p++;continue;}
                int start=p,last=p++;
                while(p<next.Length&&p-start<ushort.MaxValue&&p-last<=7){
                    if(p>=prev.Length||prev[p]!=next[p])last=p;
                    p++;
                }
                int len=last-start+1;
                w.Write(start);w.Write((ushort)len);w.Write(next,start,len);
                p=last+1;
            }
            return s.ToArray();
        }
        public static byte[] Merge(byte[] prev,byte[] patch)
        {
            using var s=new MemoryStream(patch,false);
            using var b=new BinaryReader(s);
            int n=b.ReadInt32();
            if(n<0||n>Wire.MaxBytes)throw new InvalidDataException();
            byte[] next=new byte[n];
            Buffer.BlockCopy(prev,0,next,0,Math.Min(n,prev.Length));
            while(s.Position<s.Length){
                int offset=b.ReadInt32(),len=b.ReadUInt16();
                if(offset<0||offset>n-len||b.Read(next,offset,len)!=len) throw new InvalidDataException();
            }
            return next;
        }
    }
}
