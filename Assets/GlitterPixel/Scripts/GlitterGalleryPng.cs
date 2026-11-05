using System;
using System.IO;
using System.IO.Compression;

namespace GlitterPixel
{
    // CPU reader for the non-interlaced 8-bit RGB/RGBA PNGs owned by ArtworkCache.
    // Source artwork assets continue to use Unity's asynchronous ResourceRequest.
    public static class GlitterGalleryPng
    {
        static readonly uint[] crcTable=MakeCrcTable();
        static uint[] MakeCrcTable()
        {var result=new uint[256];for(uint i=0;i<256;i++){uint c=i;for(int bit=0;bit<8;bit++)c=(c&1)!=0?0xedb88320U^(c>>1):c>>1;result[i]=c;}return result;}
        static uint Big(byte[] data,int offset)=>(uint)data[offset]<<24|(uint)data[offset+1]<<16|(uint)data[offset+2]<<8|data[offset+3];
        static uint Crc(byte[] data,int offset,int length)
        {uint crc=0xffffffff;for(int i=offset;i<offset+length;i++)crc=crcTable[(byte)(crc^data[i])]^(crc>>8);return ~crc;}
        static int Paeth(int a,int b,int c)
        {int p=a+b-c,pa=Math.Abs(p-a),pb=Math.Abs(p-b),pc=Math.Abs(p-c);return pa<=pb&&pa<=pc?a:pb<=pc?b:c;}
        public static byte[] Decode(byte[] png,int edge)
        {
            byte[] signature={137,80,78,71,13,10,26,10};if(png.Length<33)throw new InvalidDataException("Artwork PNG is truncated.");for(int i=0;i<8;i++)if(png[i]!=signature[i])throw new InvalidDataException("Artwork PNG signature.");
            if(Big(png,8)!=13||Big(png,12)!=0x49484452||Big(png,16)!=edge||Big(png,20)!=edge||png[24]!=8||(png[25]!=6&&png[25]!=2)||png[26]!=0||png[27]!=0||png[28]!=0)throw new InvalidDataException("Artwork PNG format or dimensions.");
            int components=png[25]==6?4:3;byte[] compressed;
            using(var idat=new MemoryStream())
            {
                for(int position=8;position+12<=png.Length;)
                {
                    uint count=Big(png,position);if(count>int.MaxValue||position+12L+count>png.Length)throw new InvalidDataException("Artwork PNG chunk is truncated.");int length=(int)count;
                    if(Crc(png,position+4,length+4)!=Big(png,position+length+8))throw new InvalidDataException("Artwork PNG checksum.");
                    uint type=Big(png,position+4);if(type==0x49444154)idat.Write(png,position+8,length);position+=length+12;if(type==0x49454e44)break;
                }
                compressed=idat.ToArray();
            }
            if(compressed.Length<6||(compressed[0]&15)!=8||((compressed[0]<<8)+compressed[1])%31!=0||(compressed[1]&32)!=0)throw new InvalidDataException("Artwork PNG deflate header.");
            var filtered=new byte[(edge*components+1)*edge];
            using(var input=new MemoryStream(compressed,2,compressed.Length-6))using(var deflate=new DeflateStream(input,CompressionMode.Decompress))
            {int offset=0;while(offset<filtered.Length){int read=deflate.Read(filtered,offset,filtered.Length-offset);if(read==0)throw new InvalidDataException("Artwork PNG image is truncated.");offset+=read;}}
            uint s1=1,s2=0;foreach(byte b in filtered){s1=(s1+b)%65521;s2=(s2+s1)%65521;}if((s2<<16|s1)!=Big(compressed,compressed.Length-4))throw new InvalidDataException("Artwork PNG Adler checksum.");
            int stride=edge*components;var raw=new byte[stride*edge];
            for(int y=0;y<edge;y++)
            {
                int filter=filtered[y*(stride+1)];if(filter>4)throw new InvalidDataException("Artwork PNG filter.");
                for(int x=0;x<stride;x++)
                {
                    int output=y*stride+x,a=x>=components?raw[output-components]:0,b=y>0?raw[output-stride]:0,c=x>=components&&y>0?raw[output-stride-components]:0;
                    int prediction=filter==1?a:filter==2?b:filter==3?(a+b)/2:filter==4?Paeth(a,b,c):0;raw[output]=unchecked((byte)(filtered[y*(stride+1)+x+1]+prediction));
                }
            }
            if(components==4)return raw;var rgba=new byte[edge*edge*4];for(int i=0;i<edge*edge;i++){rgba[i*4]=raw[i*3];rgba[i*4+1]=raw[i*3+1];rgba[i*4+2]=raw[i*3+2];rgba[i*4+3]=255;}return rgba;
        }
    }
}
