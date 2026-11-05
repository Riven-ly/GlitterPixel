using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace GlitterPixel
{
    public sealed class GlitterArtworkRecipe
    {
        public int width,height;
        public byte[] original,gray;
        public bool[] colored;
        public static GlitterArtworkRecipe Completed(GlitterBoard board)
        {
            var result=new GlitterArtworkRecipe{width=board.Width,height=board.Height,original=new byte[board.Colors.Length*4],colored=new bool[board.Colors.Length]};
            for(int i=0;i<board.Colors.Length;i++){var c=board.Colors[i];result.original[i*4]=c.r;result.original[i*4+1]=c.g;result.original[i*4+2]=c.b;result.original[i*4+3]=c.a;result.colored[i]=board.Groups[i]>=0;}
            result.gray=(byte[])result.original.Clone();return result;
        }
    }

    // Original 1.4101 CPU artwork renderers. Godot MIT notice: ThirdPartyNotices/Godot.txt.
    // All arrays use top-to-bottom RGBA8, independent of live Unity textures and the replay.
    public sealed class GlitterArtworkRenderer
    {
        public const int Side=1024;
        sealed class Layer
        {
            public int width,height;public byte[] pixels;
            public Layer(string name)
            {using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Artwork/"+name).bytes))){width=reader.ReadInt32();height=reader.ReadInt32();pixels=reader.ReadBytes(width*height*4);}}
            public int Offset(double x,double y)=>((int)Math.Max(0,Math.Min(height-1,Math.Floor(y*height)))*width+(int)Math.Max(0,Math.Min(width-1,Math.Floor(x*width))))*4;
            public double Sample(double x,double y,int channel)
            {
                int ix=(int)Math.Floor(x),iy=(int)Math.Floor(y),x0=Math.Max(0,Math.Min(width-1,ix)),x1=Math.Max(0,Math.Min(width-1,ix+1)),y0=Math.Max(0,Math.Min(height-1,iy)),y1=Math.Max(0,Math.Min(height-1,iy+1));double fx=x-ix,fy=y-iy;
                double top=Lerp(pixels[(y0*width+x0)*4+channel],pixels[(y0*width+x1)*4+channel],fx),bottom=Lerp(pixels[(y1*width+x0)*4+channel],pixels[(y1*width+x1)*4+channel],fx);return Lerp(top,bottom,fy)/255;
            }
        }
        [Serializable] sealed class NoiseGroup {public Vector2[] red,green;}
        [Serializable] sealed class NoiseGroups {public NoiseGroup[] groups;}
        sealed class Pcg
        {
            ulong state;const ulong Increment=2885390081777926815UL;
            public Pcg(ulong seed){state=0;Next();state=unchecked(state+seed);Next();}
            uint Next(){ulong previous=state;state=unchecked(previous*6364136223846793005UL+Increment);uint value=(uint)(((previous>>18)^previous)>>27);int rotate=(int)(previous>>59);return (value>>rotate)|(value<<((-rotate)&31));}
            public int Range(int from,int to){uint bound=(uint)(to-from+1),threshold=unchecked(0u-bound)%bound,value;do{value=Next();}while(value<threshold);return from+(int)(value%bound);}
        }
        readonly Layer gemBackground=new Layer("gem_bg"),gemHighlight=new Layer("gem_highlight"),yarnNormal=new Layer("yarn_normal"),yarnDark=new Layer("yarn_dark"),yarnHighlight=new Layer("yarn_highlight"),noise=new Layer("shimmer_noise"),star=new Layer("shimmer_star");
        readonly NoiseGroup[] groups=JsonUtility.FromJson<NoiseGroups>(Resources.Load<TextAsset>("Artwork/shimmer_points").text).groups;
        static double Lerp(double a,double b,double t)=>a+(b-a)*t;
        static byte RoundByte(double value)=>(byte)Math.Max(0,Math.Min(255,Math.Round(value,MidpointRounding.AwayFromZero)));
        static byte ColorByte(double value)=>(byte)Math.Max(0,Math.Min(255,(double)(float)value*255.0));
        // A call boundary keeps Mono from retaining wider temporaries across original float steps.
        [MethodImpl(MethodImplOptions.NoInlining)] static float Float32(double value)=>(float)value;
        public static byte[] EncodePng(byte[] topDown,int width,int height)
        {
            var bottomUp=new byte[topDown.Length];int row=width*4;for(int y=0;y<height;y++)Buffer.BlockCopy(topDown,y*row,bottomUp,(height-1-y)*row,row);return ImageConversion.EncodeArrayToPNG(bottomUp,GraphicsFormat.R8G8B8A8_UNorm,(uint)width,(uint)height);
        }
        public byte[] Render(GlitterArtworkRecipe recipe,string skin)=>skin=="shimmer"?Shimmer(recipe):Tiles(recipe,skin=="yarn");
        byte[] Tiles(GlitterArtworkRecipe recipe,bool yarn)
        {
            var result=new byte[Side*Side*4];double cell=Side/(double)Math.Max(recipe.width,recipe.height),left=(Side-recipe.width*cell)*.5,top=(Side-recipe.height*cell)*.5;
            for(int oy=Math.Max(0,(int)Math.Floor(top));oy<Math.Min(Side,(int)Math.Ceiling(top+recipe.height*cell));oy++)
            {
                double by=(oy+.5-top)/cell;int cy=(int)Math.Floor(by);if(cy<0||cy>=recipe.height)continue;
                for(int ox=Math.Max(0,(int)Math.Floor(left));ox<Math.Min(Side,(int)Math.Ceiling(left+recipe.width*cell));ox++)
                {
                    double bx=(ox+.5-left)/cell;int cx=(int)Math.Floor(bx);if(cx<0||cx>=recipe.width)continue;int index=cy*recipe.width+cx,source=index*4,target=(oy*Side+ox)*4;if(recipe.original[source+3]==0)continue;
                    if(!recipe.colored[index]){Array.Copy(recipe.gray,source,result,target,4);continue;}
                    double fx=bx-cx,fy=by-cy;if(yarn)YarnPixel(result,target,recipe.original,source,(float)fx,(float)fy);else GemPixel(result,target,recipe.original,source,fx,fy);
                }
            }
            return result;
        }
        void GemPixel(byte[] output,int offset,byte[] original,int source,double x,double y)
        {
            int bg=gemBackground.Offset(x,y),shine=gemHighlight.Offset(x,y);double originalAlpha=original[source+3]/255.0,bodyAlpha=gemBackground.pixels[bg+3]/255.0*originalAlpha,highlightAlpha=gemHighlight.pixels[shine+3]/255.0,outAlpha=highlightAlpha+bodyAlpha*(1-highlightAlpha);
            for(int c=0;c<3;c++){double color=original[source+c]/255.0,body=gemBackground.pixels[bg+c]/255.0*color,highlight=gemHighlight.pixels[shine+c]/255.0,premultiplied=highlight*highlightAlpha+body*bodyAlpha*(1-highlightAlpha),gem=outAlpha>.0001?premultiplied/outAlpha:0;output[offset+c]=RoundByte((gem*outAlpha+color*(1-outAlpha))*255);}
            output[offset+3]=RoundByte((outAlpha+originalAlpha*(1-outAlpha))*255);
        }
        void YarnPixel(byte[] output,int offset,byte[] original,int source,double x,double y)
        {
            bool dark=original[source]/255.0*.299+original[source+1]/255.0*.587+original[source+2]/255.0*.114<.2;var layer=dark?yarnDark:yarnNormal;int stitch=layer.Offset(x,y),shine=yarnHighlight.Offset(x,y);double alpha=layer.pixels[stitch+3]/255.0,highlightAlpha=yarnHighlight.pixels[shine+3]/255.0*(dark?.2:.1);
            for(int c=0;c<3;c++){double color=original[source+c]/255.0,tint=dark?Math.Min(color*1.1,1):color,yarn=layer.pixels[stitch+c]/255.0*tint,value=Lerp(color*.8,yarn,alpha);output[offset+c]=RoundByte(Lerp(value,yarnHighlight.pixels[shine+c]/255.0,highlightAlpha)*255);}output[offset+3]=original[source+3];
        }
        static List<int>[] Axis(int cells,float start,double fit)
        {
            var result=new List<int>[cells];for(int i=0;i<cells;i++)result[i]=new List<int>();for(int pixel=Math.Max(0,(int)Math.Floor(start));pixel<Math.Min(Side,(int)Math.Ceiling(start+cells*fit));pixel++){int cell=(int)Math.Floor((pixel+.5-start)/fit);if(cell>=0&&cell<cells)result[cell].Add(pixel);}return result;
        }
        double NoiseAlpha(int variant,double x,double y)
        {
            int tile=variant>>3;if((variant&4)!=0)x=1-x;if((variant&2)!=0)y=1-y;if((variant&1)!=0){double swap=x;x=y;y=swap;}int moving=(tile+15*17)%64;
            double a=noise.Sample(moving%8*130.0+.5+x*128,moving/8*130.0+.5+y*128,0),b=noise.Sample(tile%8*130.0+.5+x*128,tile/8*130.0+.5+y*128,1),gx=x*128+.5,gy=y*128+.5;gx-=Math.Floor(gx);gy-=Math.Floor(gy);double distance=Math.Sqrt(Math.Max(0,Math.Min(a,b)*.0025-(gx*(1-gx)+gy*(1-gy))/16384)),t=Math.Max(0,Math.Min(1,distance/.025));return 1-t*t*(3-2*t);
        }
        Vector2[] Points(int variant)
        {
            int tile=variant>>3,moving=(tile+15*17)%64;var result=new List<Vector2>();foreach(var group in new[]{groups[moving].red,groups[tile].green})foreach(var value in group){var p=value;if((variant&1)!=0)p=new Vector2(p.y,p.x);if((variant&2)!=0)p.y=1-p.y;if((variant&4)!=0)p.x=1-p.x;result.Add(p);}return result.ToArray();
        }
        void PaintNoise(byte[] overlay,int variant,int cx,int cy,List<int> xx,List<int> yy,Vector2 start,double fit,Vector2[] points,bool[] visited)
        {
            foreach(var point in points)
            {
                int x0=Math.Max(xx[0],(int)Math.Ceiling(start.x+(cx+(double)point.x-.038)*fit-.5)),x1=Math.Min(xx[xx.Count-1],(int)Math.Floor(start.x+(cx+(double)point.x+.038)*fit-.5)),y0=Math.Max(yy[0],(int)Math.Ceiling(start.y+(cy+(double)point.y-.038)*fit-.5)),y1=Math.Min(yy[yy.Count-1],(int)Math.Floor(start.y+(cy+(double)point.y+.038)*fit-.5));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){int index=y*Side+x;if(visited[index])continue;visited[index]=true;double alpha=NoiseAlpha(variant,(x+.5-start.x)/fit-cx,(y+.5-start.y)/fit-cy);if(alpha<=0)continue;int offset=index*4;overlay[offset]=overlay[offset+1]=overlay[offset+2]=255;overlay[offset+3]=ColorByte(alpha);}
            }
        }
        static void Blend(byte[] target,int offset,byte[] source,int input)
        {
            var over=new Color((float)(source[input]/255.0),(float)(source[input+1]/255.0),(float)(source[input+2]/255.0),(float)(source[input+3]/255.0));if(over.a==0)return;
            var back=new Color((float)(target[offset]/255.0),(float)(target[offset+1]/255.0),(float)(target[offset+2]/255.0),(float)(target[offset+3]/255.0));float inverse=Float32(1.0-over.a);var result=new Color();result.a=Float32(Float32(back.a*inverse)+over.a);
            float Channel(float color,float top)=>Float32(Float32(Float32(Float32(color*back.a)*inverse)+Float32(top*over.a))/result.a);
            result.r=Channel(back.r,over.r);result.g=Channel(back.g,over.g);result.b=Channel(back.b,over.b);
            target[offset]=ColorByte(result.r);target[offset+1]=ColorByte(result.g);target[offset+2]=ColorByte(result.b);target[offset+3]=ColorByte(result.a);
        }
        void PaintStar(byte[] overlay,Vector2 center,float phase,Vector2 start,double fit,bool[] mask)
        {
            double diameter=phase*1.6;if(diameter<=.001)return;int x0=Math.Max(0,(int)Math.Ceiling(start.x+(center.x-diameter*.5)*fit-.5)),x1=Math.Min(Side-1,(int)Math.Floor(start.x+(center.x+diameter*.5)*fit-.5)),y0=Math.Max(0,(int)Math.Ceiling(start.y+(center.y-diameter*.5)*fit-.5)),y1=Math.Min(Side-1,(int)Math.Floor(start.y+(center.y+diameter*.5)*fit-.5));var pixel=new byte[4];
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                int index=y*Side+x;if(!mask[index])continue;double u=((x+.5-start.x)/fit-center.x)/diameter+.5,v=((y+.5-start.y)/fit-center.y)/diameter+.5,sx=u*star.width-.5,sy=v*star.height-.5,alpha=star.Sample(sx,sy,3)*phase;if(alpha<=0)continue;
                for(int c=0;c<3;c++)pixel[c]=ColorByte(star.Sample(sx,sy,c));pixel[3]=ColorByte(alpha);Blend(overlay,index*4,pixel,0);
            }
        }
        byte[] Shimmer(GlitterArtworkRecipe recipe)
        {
            byte[] hash;using(var digest=SHA256.Create())hash=digest.ComputeHash(recipe.original);var rng=new Pcg(BitConverter.ToUInt64(hash,0)^((ulong)recipe.width<<16)^(uint)recipe.height);double fit=Side/(double)Math.Max(recipe.width,recipe.height);Vector2 start=(Vector2.one*Side-new Vector2(recipe.width,recipe.height)*(float)fit)*.5f;var xs=Axis(recipe.width,start.x,fit);var ys=Axis(recipe.height,start.y,fit);var result=new byte[Side*Side*4];var mask=new bool[Side*Side];var candidates=new List<int>();var variants=new int[recipe.width*recipe.height];var partial=new List<int>();
            for(int cy=0;cy<recipe.height;cy++)for(int cx=0;cx<recipe.width;cx++)
            {
                int index=cy*recipe.width+cx;variants[index]=rng.Range(0,511);int offset=index*4;if(recipe.original[offset+3]==0)continue;bool colored=recipe.colored[index];if(colored)candidates.Add(index);if(xs[cx].Count==0||ys[cy].Count==0)continue;var source=colored?recipe.original:recipe.gray;
                foreach(int y in ys[cy])foreach(int x in xs[cx]){int pixel=y*Side+x;Array.Copy(source,offset,result,pixel*4,4);if(colored){mask[pixel]=true;if(source[offset+3]<255)partial.Add(pixel);}}
            }
            var overlay=new byte[result.Length];var visited=new bool[Side*Side];var pointCache=new Dictionary<int,Vector2[]>();foreach(int index in candidates)
            {
                int cx=index%recipe.width,cy=index/recipe.width;if(xs[cx].Count==0||ys[cy].Count==0)continue;int variant=variants[index];if(!pointCache.TryGetValue(variant,out var points)){points=Points(variant);pointCache.Add(variant,points);}PaintNoise(overlay,variant,cx,cy,xs[cx],ys[cy],start,fit,points,visited);
            }
            int count=(int)Math.Floor(Math.Floor(candidates.Count*.6)*.13);var stars=new SortedDictionary<int,Vector3>();for(int i=0;i<count;i++){int pick=rng.Range(i,candidates.Count-1),index=candidates[pick];candidates[pick]=candidates[i];candidates[i]=index;stars[index]=new Vector3((float)(rng.Range(0,255)/255.0),(float)(rng.Range(0,255)/255.0),(float)(rng.Range(1,254)/255.0));}
            foreach(var pair in stars)PaintStar(overlay,new Vector2(pair.Key%recipe.width,pair.Key/recipe.width)+new Vector2(pair.Value.x,pair.Value.y),pair.Value.z,start,fit,mask);
            byte[] before=partial.Count>0?(byte[])result.Clone():null;for(int i=0;i<mask.Length;i++)Blend(result,i*4,overlay,i*4);
            foreach(int index in partial){int offset=index*4;double alpha=overlay[offset+3]/255.0;for(int c=0;c<3;c++)result[offset+c]=RoundByte(Lerp(before[offset+c],overlay[offset+c],alpha));result[offset+3]=before[offset+3];}return result;
        }
    }
}
