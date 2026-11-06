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
            var levels=GlitterLevel.Load();
            ValidateLevelCatalog(levels);
            CheckProgressSlots();
            CheckGameDataReset();
            var profile=JObject.Parse(GlitterProfileStorageChecks.Run());
            Require(profile.Value<bool?>("allPassed")==true,"Profile storage checks failed: "+profile);
            string result=new JObject
            {
                ["allPassed"]=true,["catalogs"]=1,["levels"]=levels.Length,["catalogUnique"]=true,
                ["boards"]=levels.Length,["progressSlotsPassed"]=true,["profileStoragePassed"]=true,["gameDataResetPassed"]=true
            }.ToString(Newtonsoft.Json.Formatting.None);
            Debug.Log("[GlitterPixel] Regression checks: "+result);
            return result;
        }

        public static void ValidateLevelCatalog(GlitterLevel[] levels)
        {
            Require(levels!=null&&levels.Length>0,"The level catalog is empty.");
            var ids=new HashSet<string>();
            var artworks=new HashSet<string>();var pictures=new HashSet<string>();
            for(int i=0;i<levels.Length;i++)
            {
                var level=levels[i];
                Require(level!=null&&!string.IsNullOrEmpty(level.level_id)&&ids.Add(level.level_id),"Missing or duplicate level identity in the level catalog.");
                Require(!string.IsNullOrEmpty(level.artwork_id)&&artworks.Add(level.artwork_id)&&level.grid_width>0&&level.grid_height>0&&level.fill_steps>0,"Invalid or duplicate artwork: "+level.level_id);
                var board=CheckBoard(level.artwork_id);
                Require(board.Width==level.grid_width&&board.Height==level.grid_height,"Board dimensions differ from catalog: "+level.level_id+" / "+level.artwork_id);
                var rgba=new byte[checked(board.Colors.Length*4)];
                for(int cell=0;cell<board.Colors.Length;cell++)
                {var color=board.Colors[cell];int at=cell*4;rgba[at]=color.r;rgba[at+1]=color.g;rgba[at+2]=color.b;rgba[at+3]=color.a;}
                using(var sha=System.Security.Cryptography.SHA256.Create())
                    Require(pictures.Add(board.Width+"x"+board.Height+":"+BitConverter.ToString(sha.ComputeHash(rgba))),"Duplicate RGBA image in the catalog: "+level.artwork_id);
            }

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

        static void CheckGameDataReset()
        {
            string checksRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"GlitterPixelRegressionChecks"));
            string directory=Path.GetFullPath(Path.Combine(checksRoot,Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            try
            {
                var config=new GlitterConfig{InitialCoins=231,TipBoosteramount=5,BombBoosteramount=7,MagicWandBoosteramount=9};
                string profileDirectory=Path.Combine(directory,"profile"),path=Path.Combine(profileDirectory,"player.json");
                var player=GlitterPlayer.Load(config,path);player.coins=999;player.hints=0;player.currentLevel=12;player.tutorialDone=true;player.Save();
                player.coins=888;player.Save();File.WriteAllText(path+".tmp","unfinished write");
                foreach(string relative in new[]{"Progress/level/pixel_art_progress_a.bin","Progress/level/pixel_art_progress_b.bin","Progress/level/board_identity.json","Progress/level/mapping_stats_reset_pending.json","Progress/level/level_stats.json","Artwork/level/gem_v1/screenshot.png","Artwork/level/pixel_art_progress.png","Artwork/level/mapping.json","Artwork/Exports/pending.png"})
                    WriteResetFixture(Path.Combine(profileDirectory,relative),"cache fixture");
                string exported=Path.Combine(profileDirectory,"SavedArtwork","keep.png"),unrelated=Path.Combine(profileDirectory,"notes.txt"),neighbor=Path.Combine(directory,"neighbor","player.json");
                WriteResetFixture(exported,"exported artwork");WriteResetFixture(unrelated,"unrelated file");WriteResetFixture(neighbor,"neighbor profile");

                global::GlitterPixelSaveResetFiles.Delete(path);
                Require(!File.Exists(path)&&!File.Exists(path+".bak")&&!File.Exists(path+".tmp"),"Game reset left a primary, backup or temporary profile.");
                Require(!Directory.Exists(Path.Combine(profileDirectory,"Progress"))&&!Directory.Exists(Path.Combine(profileDirectory,"Artwork")),"Game reset left progress or artwork caches.");
                Require(File.ReadAllText(exported)=="exported artwork"&&File.ReadAllText(unrelated)=="unrelated file"&&File.ReadAllText(neighbor)=="neighbor profile","Game reset changed exported artwork, unrelated files or another profile.");
                var fresh=GlitterPlayer.Load(config,path);
                Require(!fresh.LoadedFromBackup&&fresh.LoadedProfilePath==""&&fresh.coins==231&&fresh.hints==5&&fresh.bombs==7&&fresh.magic==9&&fresh.currentLevel==0&&!fresh.tutorialDone&&fresh.levels.Count==0,"Game reset did not restore configured defaults or resurrected a backup.");
                global::GlitterPixelSaveResetFiles.Delete(path);
                Require(File.ReadAllText(exported)=="exported artwork"&&File.ReadAllText(unrelated)=="unrelated file"&&File.ReadAllText(neighbor)=="neighbor profile","Repeated game reset changed preserved files.");

                string missingDirectory=Path.Combine(directory,"does-not-exist"),missingPath=Path.Combine(missingDirectory,"player.json");
                global::GlitterPixelSaveResetFiles.Delete(missingPath);
                Require(!Directory.Exists(missingDirectory),"Resetting a missing profile created its directory.");

                string invalidPath=Path.Combine(directory,"wrong-name","other.json"),invalidCache=Path.Combine(directory,"wrong-name","Progress","keep.bin");
                WriteResetFixture(invalidPath,"wrong-name profile");WriteResetFixture(invalidCache,"wrong-name cache");bool rejected=false;
                try{global::GlitterPixelSaveResetFiles.Delete(invalidPath);}catch(ArgumentException){rejected=true;}
                Require(rejected&&File.ReadAllText(invalidPath)=="wrong-name profile"&&File.ReadAllText(invalidCache)=="wrong-name cache","Game reset did not reject an unexpected profile filename before deleting files.");

                string formal=Path.Combine(directory,"adjacent","formal","player.json"),preview=Path.Combine(directory,"adjacent","preview","player.json");
                WriteResetFixture(formal,"formal profile");WriteResetFixture(preview,"preview profile");WriteResetFixture(preview+".bak","preview backup");
                string previewCache=Path.Combine(Path.GetDirectoryName(preview),"Progress","level","preview.bin");WriteResetFixture(previewCache,"preview progress");
                global::GlitterPixelSaveResetFiles.Delete(preview);
                Require(!File.Exists(preview)&&!File.Exists(preview+".bak")&&!File.Exists(previewCache)&&File.ReadAllText(formal)=="formal profile","Resetting a captured preview path changed its adjacent formal profile.");

                // Unix permits unlinking open files, so only Windows can verify this deletion failure contract.
                if(Application.platform==RuntimePlatform.WindowsEditor)
                {
                    string locked=Path.Combine(directory,"locked","player.json");WriteResetFixture(locked,"locked profile");bool failed=false;
                    using(var stream=new FileStream(locked,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
                    {
                        try{global::GlitterPixelSaveResetFiles.Delete(locked);}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
                        Require(failed&&File.Exists(locked),"Game reset swallowed a locked-profile deletion failure.");
                    }
                    Require(File.ReadAllText(locked)=="locked profile","Failed game reset changed the locked profile.");
                    global::GlitterPixelSaveResetFiles.Delete(locked);Require(!File.Exists(locked),"Game reset did not succeed after the profile lock was released.");
                }
            }
            finally
            {
                if(!string.Equals(Path.GetDirectoryName(directory),checksRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unexpected game reset cleanup path.");
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        static void WriteResetFixture(string path,string content)
        {Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,content);}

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
