using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterGalleryImageComparison
    {
        [Serializable] class Input {public string name,input;public int edge;}
        [Serializable] class Inputs {public Input[] fixtures;}
        [Serializable] class Row {public string name;public int decodedDifferences,mipDifferences,decodedBytes,mipBytes;public bool decodedLength,mipLength;}
        [Serializable] class Report {public string scope="20.4 owned PNG decode + original alpha edges/mips/resize only; native tool4.8.dev vs APK4.7.2. Not GPU/physical raster equality.";public Row[] rows;}
        static int Differences(byte[] a,byte[] b)=>Enumerable.Range(0,Math.Min(a.Length,b.Length)).Count(i=>a[i]!=b[i]);
        [MenuItem("Glitter Pixel/Compare 20 Gallery preview image")]
        public static void Compare()
        {
            var inputs=JsonUtility.FromJson<Inputs>(File.ReadAllText("work/glitter-pixel/verification/20-gallery-preview-inputs.json"));var report=new Report{rows=new Row[inputs.fixtures.Length]};
            for(int i=0;i<inputs.fixtures.Length;i++)
            {
                var fixture=inputs.fixtures[i];var decoded=GlitterGalleryPng.Decode(File.ReadAllBytes(fixture.input),fixture.edge);var prepared=GlitterGalleryPreviewImage.Prepare(decoded,fixture.edge,fixture.edge,512);var mips=prepared.Levels.SelectMany(level=>level).ToArray();
                string path="work/glitter-pixel/verification/20-gallery-preview-native/"+fixture.name;var originalDecoded=File.ReadAllBytes(path+".decoded.rgba");var originalMips=File.ReadAllBytes(path+".mips.rgba");
                report.rows[i]=new Row{name=fixture.name,decodedDifferences=Differences(decoded,originalDecoded),mipDifferences=Differences(mips,originalMips),decodedBytes=decoded.Length,mipBytes=mips.Length,decodedLength=decoded.Length==originalDecoded.Length,mipLength=mips.Length==originalMips.Length};
            }
            File.WriteAllText("work/glitter-pixel/verification/20-gallery-preview-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel20.4] PNG/alpha/mip comparison saved.");
        }
    }
}
