using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterProgressSlotsComparison
    {
        [Serializable] class Input {public string name;public int width,height;public int[] order;public bool completed;}
        [Serializable] class Inputs {public Input[] fixtures;}
        [Serializable] class Summary {public bool empty,completed;public long generation;public int count;}
        [Serializable] class NativeRow
        {public string name,folder;public Summary[] writes;public Summary best,truncatedFallback,failedWriteFallback,legacy1,legacy2;public bool tieSelectsA,badChecksumEmpty,wrongDimensionsEmpty,failedWriteEmpty,validOtherKept;}
        [Serializable] class Native {public NativeRow[] rows;}
        [Serializable] class Row
        {public string name;public bool normalABytes,normalBBytes,writeResults,best,tieA,badChecksum,dimensions,truncatedRecovery,failedWriteRecovery,otherUntouched,legacyV1,legacyV2;}
        [Serializable] class Report
        {public string scope="21.3 actual C# slot bytes/read/write/selection vs unchanged original native methods, actual copied coordinate input and explicit tiny codec input only. No App/profile/gameplay recovery claim.",directory,error;public bool allPassed;public Row[] rows;}
        static bool Same(GlitterProgressSnapshot actual,Summary expected)
        {return expected.empty?actual==null:actual!=null&&actual.Generation==expected.generation&&actual.Completed==expected.completed&&actual.Order.Length==expected.count;}
        [MenuItem("Glitter Pixel/Compare 21 progress slot bytes")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before comparing isolated progress slots.");
            string directory=Path.GetFullPath("work/glitter-pixel/verification/21-progress-unity-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(directory);var report=new Report{directory=directory};var results=new List<Row>();
            try
            {
                var inputs=JsonUtility.FromJson<Inputs>(File.ReadAllText("work/glitter-pixel/verification/21-progress-inputs.json"));var native=JsonUtility.FromJson<Native>(File.ReadAllText("work/glitter-pixel/verification/21-progress-native.json"));
                foreach(var input in inputs.fixtures)
                {
                    var expected=native.rows.Single(row=>row.name==input.name);string folder=Path.Combine(directory,input.name);Directory.CreateDirectory(folder);var bits=GlitterProgressSlots.BitsFromOrder(input.width,input.height,input.order);var row=new Row{name=input.name,writeResults=true};results.Add(row);
                    for(int i=0;i<3;i++)row.writeResults&=Same(GlitterProgressSlots.Save(folder,input.width,input.height,bits,input.order,input.completed),expected.writes[i]);
                    string a=Path.Combine(folder,GlitterProgressSlots.SlotA),b=Path.Combine(folder,GlitterProgressSlots.SlotB);var normalA=File.ReadAllBytes(a);var normalB=File.ReadAllBytes(b);row.normalABytes=normalA.SequenceEqual(File.ReadAllBytes(Path.Combine(expected.folder,"normal_a.bin")));row.normalBBytes=normalB.SequenceEqual(File.ReadAllBytes(Path.Combine(expected.folder,"normal_b.bin")));row.best=Same(GlitterProgressSlots.Best(folder,input.width,input.height),expected.best);
                    row.badChecksum=(GlitterProgressSlots.Read(Path.Combine(expected.folder,"wrong-checksum.bin"),input.width,input.height)==null)==expected.badChecksumEmpty;row.dimensions=(GlitterProgressSlots.Read(a,input.width+1,input.height)==null)==expected.wrongDimensionsEmpty;
                    File.WriteAllBytes(a,normalB);row.tieA=(GlitterProgressSlots.Best(folder,input.width,input.height).Path==a)==expected.tieSelectsA;
                    File.WriteAllBytes(a,normalA.Take(normalA.Length-3).ToArray());row.truncatedRecovery=Same(GlitterProgressSlots.Best(folder,input.width,input.height),expected.truncatedFallback);
                    File.Delete(a);Directory.CreateDirectory(a);row.failedWriteRecovery=(GlitterProgressSlots.Save(folder,input.width,input.height,bits,input.order,input.completed)==null)==expected.failedWriteEmpty&&Same(GlitterProgressSlots.Best(folder,input.width,input.height),expected.failedWriteFallback);row.otherUntouched=normalB.SequenceEqual(File.ReadAllBytes(b))==expected.validOtherKept;
                    var legacy1=GlitterProgressSlots.ReadLegacy(Path.Combine(expected.folder,"legacy-v1.bin"),input.width,input.height);var legacy2=GlitterProgressSlots.ReadLegacy(Path.Combine(expected.folder,"legacy-v2.bin"),input.width,input.height);row.legacyV1=Same(legacy1,expected.legacy1)&&legacy1.Order.SequenceEqual(input.order)&&legacy1.Bits.SequenceEqual(bits);row.legacyV2=Same(legacy2,expected.legacy2)&&legacy2.Order.SequenceEqual(input.order)&&legacy2.Bits.SequenceEqual(bits);
                }
            }
            catch(Exception error){report.error=error.ToString();}
            report.rows=results.ToArray();report.allPassed=string.IsNullOrEmpty(report.error)&&results.All(row=>row.normalABytes&&row.normalBBytes&&row.writeResults&&row.best&&row.tieA&&row.badChecksum&&row.dimensions&&row.truncatedRecovery&&row.failedWriteRecovery&&row.otherUntouched&&row.legacyV1&&row.legacyV2);
            File.WriteAllText("work/glitter-pixel/verification/21-progress-slots-comparison.json",JsonUtility.ToJson(report,true));Debug.Log("[GlitterPixel21.3] Original slot byte and I/O comparison saved.");
        }
    }
}
