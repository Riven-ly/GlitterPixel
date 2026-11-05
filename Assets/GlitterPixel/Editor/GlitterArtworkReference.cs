using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterArtworkReference
    {
        [MenuItem("Glitter Pixel/Generate 19 cover reference")]
        public static void GenerateCovers()
        {
            string output="work/glitter-pixel/verification/19-artwork-unity";foreach(string skin in new[]{"gem","yarn","shimmer"})foreach(string fixture in new[]{"actual","probe"}){string path=Path.Combine(output,skin+"-"+fixture);var data=GlitterArtworkResampler.Resize(File.ReadAllBytes(path+".rgba"),1024,1024,512,512);File.WriteAllBytes(path+"-cover.rgba",data);File.WriteAllBytes(path+"-cover.png",GlitterArtworkRenderer.EncodePng(data,512,512));}Debug.Log("[GlitterPixel 19.7.2] Original Lanczos cover contract output; existing1024 buffers reused.");
        }
        [MenuItem("Glitter Pixel/Generate 19 artwork reference")]
        public static void Generate()
        {
            string output="work/glitter-pixel/verification/19-artwork-unity";Directory.CreateDirectory(output);var renderer=new GlitterArtworkRenderer();var actual=GlitterArtworkRecipe.Completed(GlitterBoard.Load("artwork_sy_2"));var probe=new GlitterArtworkRecipe{width=3,height=2,original=new byte[]{255,0,1,0,8,18,24,255,80,100,140,128,240,230,100,255,120,200,30,254,50,49,40,200},gray=new byte[]{128,128,128,0,128,128,128,255,128,128,128,128,128,128,128,255,128,128,128,254,128,128,128,200},colored=new[]{false,true,true,false,true,true}};
            foreach(string skin in new[]{"gem","yarn","shimmer"})foreach(string name in new[]{"actual","probe"}){var data=renderer.Render(name=="actual"?actual:probe,skin);string path=Path.Combine(output,skin+"-"+name);File.WriteAllBytes(path+".rgba",data);File.WriteAllBytes(path+".png",GlitterArtworkRenderer.EncodePng(data,1024,1024));}
            Debug.Log("[GlitterPixel 19.7.1] Actual artwork and transparent/dark/partial-alpha renderer input written; no player state loaded or changed.");
        }
        [MenuItem("Glitter Pixel/Refine 19 artwork encoding and Shimmer")]
        public static void Refine()
        {
            string output="work/glitter-pixel/verification/19-artwork-unity";var renderer=new GlitterArtworkRenderer();var actual=GlitterArtworkRecipe.Completed(GlitterBoard.Load("artwork_sy_2"));var probe=new GlitterArtworkRecipe{width=3,height=2,original=new byte[]{255,0,1,0,8,18,24,255,80,100,140,128,240,230,100,255,120,200,30,254,50,49,40,200},gray=new byte[]{128,128,128,0,128,128,128,255,128,128,128,128,128,128,128,255,128,128,128,254,128,128,128,200},colored=new[]{false,true,true,false,true,true}};
            foreach(string name in new[]{"actual","probe"})File.WriteAllBytes(Path.Combine(output,"shimmer-"+name+".rgba"),renderer.Render(name=="actual"?actual:probe,"shimmer"));
            foreach(string skin in new[]{"gem","yarn","shimmer"})foreach(string name in new[]{"actual","probe"}){string path=Path.Combine(output,skin+"-"+name);File.WriteAllBytes(path+".png",GlitterArtworkRenderer.EncodePng(File.ReadAllBytes(path+".rgba"),1024,1024));}
            Debug.Log("[GlitterPixel 19.7.1] Re-encoded saved buffers with correct row direction; only changed Shimmer quantization rendered again.");
        }
    }
}
