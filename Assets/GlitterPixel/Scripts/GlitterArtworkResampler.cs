using System;
using System.Runtime.CompilerServices;

namespace GlitterPixel
{
    // Godot4.7 Image::_scale_lanczos, RGBA8 path. MIT: ThirdPartyNotices/Godot.txt.
    public static class GlitterArtworkResampler
    {
        [MethodImpl(MethodImplOptions.NoInlining)] static float F32(double value)=>(float)value;
        static float Sinc(float x)=>x==0?1:F32(MathF.Sin(x)/x);
        static float Lanczos(float x)=>Math.Abs(x)>=3?0:F32(Sinc(F32((float)Math.PI*x))*Sinc(F32((float)Math.PI*F32(x/3f))));
        sealed class Kernel {public int start;public float[] values;public float weight;}
        static Kernel[] Kernels(int source,int destination)
        {
            var result=new Kernel[destination];float scale=F32(source/(float)destination),factor=Math.Max(scale,1);int half=(int)(3*factor);
            for(int i=0;i<destination;i++)
            {
                float center=F32((i+.5f)*scale);int start=Math.Max(0,(int)center-half+1),end=Math.Min(source-1,(int)center+half);var kernel=new Kernel{start=start,values=new float[end-start+1]};
                for(int p=start;p<=end;p++){float value=Lanczos(F32((p+.5f-center)/factor));kernel.values[p-start]=value;kernel.weight=F32(kernel.weight+value);}result[i]=kernel;
            }
            return result;
        }
        public static byte[] Resize(byte[] source,int width,int height,int outputWidth,int outputHeight)
        {
            var horizontal=Kernels(width,outputWidth);var vertical=Kernels(height,outputHeight);var buffer=new float[height*outputWidth*4];var output=new byte[outputWidth*outputHeight*4];
            for(int x=0;x<outputWidth;x++)
            {
                var k=horizontal[x];for(int y=0;y<height;y++)for(int c=0;c<4;c++)
                {float value=0;for(int i=0;i<k.values.Length;i++)value=F32(value+F32(source[(y*width+k.start+i)*4+c]*k.values[i]));buffer[(y*outputWidth+x)*4+c]=F32(value/k.weight);}
            }
            for(int y=0;y<outputHeight;y++)
            {
                var k=vertical[y];for(int x=0;x<outputWidth;x++)for(int c=0;c<4;c++)
                {float value=0;for(int i=0;i<k.values.Length;i++)value=F32(value+F32(buffer[((k.start+i)*outputWidth+x)*4+c]*k.values[i]));value=F32(value/k.weight);output[(y*outputWidth+x)*4+c]=(byte)Math.Max(0,Math.Min(255,Math.Round(value,MidpointRounding.ToEven)));}
            }
            return output;
        }
    }
}
