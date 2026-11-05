using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace GlitterPixel.Editor
{
    // Build checks use shipped data and temporary files, never the active player's profile.
    public static class GlitterRegressionChecks
    {
        static void Require(bool condition,string message)
        {if(!condition)throw new InvalidDataException("Glitter regression: "+message);}

        public static string Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before running build regression checks.");
            var boards=new Dictionary<string,GlitterBoard>();int levelCount=0;
            for(int campaign=0;campaign<3;campaign++)
            {
                var levels=GlitterLevel.Load(campaign);
                Require(levels!=null&&levels.Length==100,"Campaign "+"ABC"[campaign]+" must contain 100 levels.");
                var ids=new HashSet<string>();
                foreach(var level in levels)
                {
                    Require(level!=null&&!string.IsNullOrEmpty(level.level_id)&&ids.Add(level.level_id),"Missing or duplicate level identity in campaign "+"ABC"[campaign]+".");
                    Require(!string.IsNullOrEmpty(level.artwork_id)&&level.grid_width>0&&level.grid_height>0&&level.fill_steps>0,"Invalid level data: "+level.level_id);
                    if(!boards.TryGetValue(level.artwork_id,out var board))
                    {board=CheckBoard(level.artwork_id);boards.Add(level.artwork_id,board);}
                    Require(board.Width==level.grid_width&&board.Height==level.grid_height,"Board dimensions differ from catalog: "+level.level_id+" / "+level.artwork_id);
                    levelCount++;
                }
            }
            CheckProgressSlots();
            var profile=JObject.Parse(GlitterProfileStorageChecks.Run());
            Require(profile.Value<bool?>("allPassed")==true,"Profile storage checks failed: "+profile);
            string result=new JObject
            {
                ["allPassed"]=true,["campaigns"]=3,["levels"]=levelCount,
                ["boards"]=boards.Count,["progressSlotsPassed"]=true,["profileStoragePassed"]=true
            }.ToString(Newtonsoft.Json.Formatting.None);
            Debug.Log("[GlitterPixel] Regression checks: "+result);
            return result;
        }

        static GlitterBoard CheckBoard(string artwork)
        {
            byte[] bytes=GlitterBoard.ReadBytes(artwork);
            using(var reader=new BinaryReader(new MemoryStream(bytes)))
            {
                Require(bytes.Length>=16&&new string(reader.ReadChars(4))=="GPB1","Invalid board header: "+artwork);
                int width=reader.ReadInt32(),height=reader.ReadInt32(),groups=reader.ReadInt32();
                long cells=(long)width*height;
                Require(width>0&&height>0&&cells<=int.MaxValue&&groups>0&&groups<=short.MaxValue+1,"Invalid board dimensions or group count: "+artwork);
                Require(bytes.LongLength==16L+groups*16L+cells*6L,"Invalid board byte length: "+artwork);
                var expectedCounts=new int[groups];var actualCounts=new int[groups];
                for(int group=0;group<groups;group++)
                {
                    reader.ReadUInt32();int count=reader.ReadInt32(),components=reader.ReadInt32();reader.ReadInt32();
                    Require(count>0&&count<=cells&&components>=0&&components<=count,"Invalid group metadata: "+artwork+" / "+group);
                    expectedCounts[group]=count;
                }
                reader.BaseStream.Position+=cells*4L;
                for(int cell=0;cell<cells;cell++)
                {
                    int group=reader.ReadInt16();
                    Require(group>=-1&&group<groups,"Out-of-range board group: "+artwork+" / "+cell);
                    if(group>=0)actualCounts[group]++;
                }
                Require(expectedCounts.SequenceEqual(actualCounts),"Group pixel counts differ from metadata: "+artwork);
                var board=GlitterBoard.FromBytes(bytes,artwork);
                Require(board.GroupColors.Length==groups&&board.Pixels.Length==groups&&board.ComponentCounts.Length==groups,"Loaded board group counts differ: "+artwork);
                Require(board.Colors.LongLength==cells&&board.Groups.LongLength==cells&&board.Total==actualCounts.Sum(),"Loaded board cell counts differ: "+artwork);
                for(int group=0;group<groups;group++)
                {
                    Require(board.Pixels[group].Count==expectedCounts[group],"Loaded group pixel count differs: "+artwork+" / "+group);
                    foreach(int cell in board.Pixels[group])
                        Require(cell>=0&&cell<cells&&board.Groups[cell]==group,"Loaded group contains an invalid cell: "+artwork+" / "+group);
                }
                return board;
            }
        }

        static void CheckProgressSlots()
        {
            string checksRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"GlitterPixelRegressionChecks"));
            string directory=Path.GetFullPath(Path.Combine(checksRoot,Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            try
            {
                const int width=3,height=2;
                var firstOrder=new[]{0,2};var secondOrder=new[]{0,2,5};var thirdOrder=new[]{0,2,5,1};
                var first=GlitterProgressSlots.Save(directory,width,height,GlitterProgressSlots.BitsFromOrder(width,height,firstOrder),firstOrder);
                Require(first!=null&&first.Generation==1&&first.Order.SequenceEqual(firstOrder),"First progress slot failed.");
                var second=GlitterProgressSlots.Save(directory,width,height,GlitterProgressSlots.BitsFromOrder(width,height,secondOrder),secondOrder);
                Require(second!=null&&second.Generation==2&&second.Path!=first.Path&&second.Order.SequenceEqual(secondOrder),"Second progress slot failed.");
                var third=GlitterProgressSlots.Save(directory,width,height,GlitterProgressSlots.BitsFromOrder(width,height,thirdOrder),thirdOrder,true);
                Require(third!=null&&third.Generation==3&&third.Path==first.Path&&third.Completed&&third.Order.SequenceEqual(thirdOrder),"Progress slots did not alternate with increasing generations.");
                var best=GlitterProgressSlots.Best(directory,width,height);
                Require(best!=null&&best.Generation==3&&best.Completed&&best.Order.SequenceEqual(thirdOrder),"Latest progress generation was not selected.");
                Require(GlitterProgressSlots.Read(third.Path,width+1,height)==null&&GlitterProgressSlots.Read(third.Path,width,height+1)==null&&GlitterProgressSlots.Best(directory,width+1,height)==null,"Progress slots accepted incorrect dimensions.");
                var damaged=File.ReadAllBytes(third.Path);damaged[damaged.Length-1]^=1;File.WriteAllBytes(third.Path,damaged);
                var fallback=GlitterProgressSlots.Best(directory,width,height);
                Require(fallback!=null&&fallback.Generation==2&&!fallback.Completed&&fallback.Order.SequenceEqual(secondOrder),"Damaged latest progress did not fall back to the older slot.");
                File.WriteAllBytes(second.Path,new byte[]{0,1,2});
                Require(GlitterProgressSlots.Best(directory,width,height)==null,"Two damaged progress slots were accepted.");
            }
            finally
            {
                // The unique direct child must remain inside the dedicated system-temp root.
                if(!string.Equals(Path.GetDirectoryName(directory),checksRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unexpected regression cleanup path.");
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        [MenuItem("Glitter Pixel/Verification/Build regression checks")]
        static void RunFromMenu()=>Run();
    }

    public sealed class GlitterRegressionBuildChecks : IPreprocessBuildWithReport
    {
        public int callbackOrder=>-10000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if(!Application.isBatchMode||report.summary.platform!=BuildTarget.Android)return;
            try{GlitterRegressionChecks.Run();}
            catch(Exception error){throw new BuildFailedException(error);}
        }
    }
}
