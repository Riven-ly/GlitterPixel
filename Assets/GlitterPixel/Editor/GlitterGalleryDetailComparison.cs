using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterGalleryDetailComparison
    {
        [Serializable] class Frame {public double age;public GlitterGalleryDetailGeometry.Command[] commands;}
        [Serializable] class Frames {public Frame[] frames;}
        [Serializable] class Row {public double age;public bool count,indices,types;public float positionDifference,colorDifference;}
        [Serializable] class Report {public string scope="20.5 same original draw commands and native Geometry2D indices; float positions/colors. Native tool4.8.dev vs APK4.7.2. Not line AA/polygon GPU/physical raster equivalence.";public Row[] rows;}
        static float Position(Vector2 a,Vector2 b)=>Mathf.Max(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y));
        static float ColorDiff(Color a,Color b)=>Mathf.Max(Mathf.Abs(a.r-b.r),Mathf.Abs(a.g-b.g),Mathf.Abs(a.b-b.b),Mathf.Abs(a.a-b.a));
        [MenuItem("Glitter Pixel/Compare 20 Gallery detail geometry")]
        public static void Compare()
        {
            var source=JsonUtility.FromJson<Frames>(File.ReadAllText("work/glitter-pixel/verification/20-gallery-detail-native/effect.json"));var report=new Report{rows=new Row[source.frames.Length]};var geometry=new GlitterGalleryDetailGeometry();
            for(int n=0;n<source.frames.Length;n++)
            {
                var frame=source.frames[n];geometry.Build(frame.age,new Vector2(360,615));var row=new Row{age=frame.age,count=geometry.Commands.Count==frame.commands.Length,types=true,indices=true};report.rows[n]=row;
                for(int i=0;i<Math.Min(geometry.Commands.Count,frame.commands.Length);i++)
                {
                    var actual=geometry.Commands[i];var expected=frame.commands[i];row.types&=actual.type==expected.type;
                    if(expected.type=="polygon")
                    {row.indices&=actual.indices.SequenceEqual(expected.indices);for(int p=0;p<expected.points.Length;p++){row.positionDifference=Mathf.Max(row.positionDifference,Position(actual.points[p],expected.points[p]));row.colorDifference=Mathf.Max(row.colorDifference,ColorDiff(actual.colors[p],expected.colors[p]));}}
                    else{row.positionDifference=Mathf.Max(row.positionDifference,Position(actual.a,expected.a),Position(actual.b,expected.b),Mathf.Abs(actual.width-expected.width));row.colorDifference=Mathf.Max(row.colorDifference,ColorDiff(actual.color,expected.color));}
                }
            }
            File.WriteAllText("work/glitter-pixel/verification/20-gallery-detail-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel20.5] Original detail draw command comparison saved.");
        }
    }
}
