using System;
using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterGalleryPreviewImage
    {
        public int Width,Height;
        public byte[][] Levels;
        public byte[] UnityData;
        public Texture2D CreateTexture(string name)
        {var texture=new Texture2D(Width,Height,TextureFormat.RGBA32,true,false){name=name,filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};texture.LoadRawTextureData(UnityData);texture.Apply(false,true);return texture;}
        // Image::fix_alpha_edges + generate_mipmaps RGBA8, Godot 4.7.
        // MIT: ThirdPartyNotices/Godot.txt. Rows remain top-down until GPU packing.
        public static GlitterGalleryPreviewImage Prepare(byte[] source,int width,int height,int maxEdge)
        {
            if(maxEdge>0&&Math.Max(width,height)>maxEdge)
            {
                double fit=maxEdge/(double)Math.Max(width,height);int w=Math.Max(1,(int)Math.Round(width*fit,MidpointRounding.AwayFromZero)),h=Math.Max(1,(int)Math.Round(height*fit,MidpointRounding.AwayFromZero));source=GlitterArtworkResampler.Resize(source,width,height,w,h);width=w;height=h;
            }
            var image=(byte[])source.Clone();
            for(int y=0;y<height;y++)for(int x=0;x<width;x++)
            {
                int offset=(y*width+x)*4;if(source[offset+3]>=20)continue;int closest=int.MaxValue,best=-1;
                for(int row=Math.Max(0,y-4);row<=Math.Min(height-1,y+4);row++)for(int col=Math.Max(0,x-4);col<=Math.Min(width-1,x+4);col++)
                {int dy=y-row,dx=x-col,distance=dy*dy+dx*dx,other=(row*width+col)*4;if(distance<closest&&source[other+3]>=20){closest=distance;best=other;}}
                if(best>=0){image[offset]=source[best];image[offset+1]=source[best+1];image[offset+2]=source[best+2];}
            }
            var levels=new List<byte[]>{image};int total=image.Length,w0=width,h0=height;
            while(w0>1||h0>1)
            {
                int w=Math.Max(1,w0>>1),h=Math.Max(1,h0>>1),right=w0==1?0:4,down=h0==1?0:w0*4;var next=new byte[w*h*4];
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)for(int c=0;c<4;c++)
                {int i=y*2*down+x*2*right+c;next[(y*w+x)*4+c]=(byte)((image[i]+image[i+right]+image[i+down]+image[i+right+down]+2)>>2);}
                levels.Add(next);total+=next.Length;image=next;w0=w;h0=h;
            }
            var data=new byte[total];int position=0;w0=width;h0=height;
            foreach(var level in levels)
            {int rowBytes=w0*4;for(int y=0;y<h0;y++)Buffer.BlockCopy(level,y*rowBytes,data,position+(h0-1-y)*rowBytes,rowBytes);position+=level.Length;w0=Math.Max(1,w0>>1);h0=Math.Max(1,h0>>1);}
            return new GlitterGalleryPreviewImage{Width=width,Height=height,Levels=levels.ToArray(),UnityData=data};
        }
    }
}
