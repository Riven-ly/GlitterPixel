using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace GlitterPixel
{
    public sealed class GlitterProgressSnapshot
    {
        public int Width,Height,Flags;
        public long Generation;
        public byte[] Bits;
        public int[] Order;
        public string Path;
        public bool Completed=>(Flags&1)!=0;
    }
    // LevelCache's v3 byte format, payload checks, two-slot selection and verified writes.
    public static class GlitterProgressSlots
    {
        public const uint Magic=1246970704;
        public const string SlotA="pixel_art_progress_a.bin",SlotB="pixel_art_progress_b.bin",LegacyBinary="pixel_art_progress.bin";
        public static bool Validate(int width,int height,byte[] bits,int[] order)
        {
            long cells=(long)width*height;if(width<=0||height<=0||bits==null||order==null||bits.LongLength!=((cells+7)>>3)||order.LongLength>cells)return false;
            var seen=new HashSet<int>();foreach(int index in order)if(index<0||index>=cells||!seen.Add(index)||(bits[index>>3]&(1<<(index&7)))==0)return false;
            long count=0;for(long i=0;i<cells;i++)if((bits[i>>3]&(1<<(int)(i&7)))!=0)count++;return count==order.LongLength;
        }
        public static byte[] BitsFromOrder(int width,int height,int[] order)
        {var bits=new byte[((long)width*height+7)>>3];foreach(int index in order)bits[index>>3]|=(byte)(1<<(index&7));return bits;}
        static byte[] Hash(int width,int height,long generation,int flags,byte[] bits,int[] order,bool version3)
        {
            using(var buffer=new MemoryStream())using(var writer=new BinaryWriter(buffer))
            {
                if(version3){writer.Write((ushort)width);writer.Write((ushort)height);writer.Write(generation);writer.Write((uint)flags);writer.Write((uint)order.Length);}
                writer.Write(bits);foreach(int index in order)writer.Write(index);writer.Flush();using(var sha=SHA256.Create())return sha.ComputeHash(buffer.ToArray());
            }
        }
        public static GlitterProgressSnapshot Read(string path,int expectedWidth=0,int expectedHeight=0)
        {
            if(!File.Exists(path))return null;
            try
            {
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var reader=new BinaryReader(file))
                {
                    if(file.Length<60||reader.ReadUInt32()!=Magic||reader.ReadUInt16()!=3)return null;
                    int flags=reader.ReadUInt16(),width=reader.ReadUInt16(),height=reader.ReadUInt16();uint bitBytes=reader.ReadUInt32(),orderCount=reader.ReadUInt32();long generation=reader.ReadInt64();var checksum=reader.ReadBytes(32);
                    long cells=(long)width*height;
                    if(width<=0||height<=0||(expectedWidth>0&&width!=expectedWidth)||(expectedHeight>0&&height!=expectedHeight)||bitBytes!=((cells+7)>>3)||orderCount>cells||orderCount>int.MaxValue||generation<=0||60L+bitBytes+orderCount*4L!=file.Length)return null;
                    var bits=reader.ReadBytes((int)bitBytes);var order=new int[orderCount];for(int i=0;i<order.Length;i++)order[i]=reader.ReadInt32();
                    if(!Validate(width,height,bits,order)||!checksum.SequenceEqual(Hash(width,height,generation,flags,bits,order,true)))return null;
                    return new GlitterProgressSnapshot{Width=width,Height=height,Flags=flags,Generation=generation,Bits=bits,Order=order,Path=path};
                }
            }
            catch(IOException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
        public static GlitterProgressSnapshot Best(string directory,int width=0,int height=0)
        {
            var a=Read(System.IO.Path.Combine(directory,SlotA),width,height);var b=Read(System.IO.Path.Combine(directory,SlotB),width,height);
            if(a==null)return b;if(b==null)return a;return a.Generation>=b.Generation?a:b;
        }
        public static GlitterProgressSnapshot Save(string directory,int width,int height,byte[] bits,int[] order,bool completed=false)
        {
            if(string.IsNullOrEmpty(directory)||!Validate(width,height,bits,order))return null;
            try
            {
                Directory.CreateDirectory(directory);string pathA=System.IO.Path.Combine(directory,SlotA),pathB=System.IO.Path.Combine(directory,SlotB);var a=Read(pathA,width,height);var b=Read(pathB,width,height);
                long generation=Math.Max(a?.Generation??0,b?.Generation??0)+1;string path=a==null?pathA:b==null?pathB:a.Generation<=b.Generation?pathA:pathB;int flags=completed?1:0;
                using(var file=new FileStream(path,FileMode.Create,FileAccess.Write,FileShare.Read))using(var writer=new BinaryWriter(file))
                {
                    writer.Write(Magic);writer.Write((ushort)3);writer.Write((ushort)flags);writer.Write((ushort)width);writer.Write((ushort)height);writer.Write((uint)bits.Length);writer.Write((uint)order.Length);writer.Write(generation);writer.Write(Hash(width,height,generation,flags,bits,order,true));writer.Write(bits);foreach(int index in order)writer.Write(index);writer.Flush();file.Flush(true);
                }
                var verified=Read(path,width,height);return verified!=null&&verified.Generation==generation?verified:null;
            }
            catch(IOException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
        public static GlitterProgressSnapshot ReadLegacy(string path,int expectedWidth=0,int expectedHeight=0)
        {
            if(!File.Exists(path))return null;
            try
            {
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var reader=new BinaryReader(file))
                {
                    if(file.Length<20||reader.ReadUInt32()!=Magic)return null;int version=reader.ReadUInt16(),width=reader.ReadUInt16(),height=reader.ReadUInt16();reader.ReadUInt16();uint bitBytes=reader.ReadUInt32(),orderCount=reader.ReadUInt32();
                    if(version!=1&&version!=2)return null;var checksum=version==2?reader.ReadBytes(32):Array.Empty<byte>();long cells=(long)width*height;
                    if(width<=0||height<=0||(expectedWidth>0&&width!=expectedWidth)||(expectedHeight>0&&height!=expectedHeight)||bitBytes!=((cells+7)>>3)||orderCount>cells||orderCount>int.MaxValue||file.Position+bitBytes+orderCount*4L!=file.Length)return null;
                    var bits=reader.ReadBytes((int)bitBytes);var order=new int[orderCount];for(int i=0;i<order.Length;i++)order[i]=reader.ReadInt32();if(!Validate(width,height,bits,order)||(version==2&&!checksum.SequenceEqual(Hash(width,height,0,0,bits,order,false))))return null;
                    return new GlitterProgressSnapshot{Width=width,Height=height,Flags=0,Generation=0,Bits=bits,Order=order,Path=path};
                }
            }
            catch(IOException){return null;}
            catch(UnauthorizedAccessException){return null;}
        }
    }
}
