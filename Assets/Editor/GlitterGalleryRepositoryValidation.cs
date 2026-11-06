using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    /// <summary>Checks gallery facts using shipped levels and one disposable directory; no scene or player save.</summary>
    public static class GlitterGalleryRepositoryValidation
    {
        [Serializable] sealed class Report
        { public bool allPassed; public int levels; public string error=""; public List<string> checks=new List<string>(); }

        public static string Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Run gallery repository checks in Edit mode.");
            string checksRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"GlitterGalleryRepositoryValidation"));
            string directory=Path.GetFullPath(Path.Combine(checksRoot,Guid.NewGuid().ToString("N")));
            var report=new Report();GlitterArtworkRepository repository=null;GlitterArtworkCache artwork=null;
            void Check(bool valid,string name){if(!valid)throw new InvalidOperationException(name);report.checks.Add(name);}
            try
            {
                Directory.CreateDirectory(directory);
                var levels=GlitterLevel.Load();report.levels=levels.Length;
                var player=new GlitterPlayer{currentLevel=levels.Length-1};
                artwork=new GlitterArtworkCache(directory);var progress=new GlitterProgressStore(directory,player,artwork);
                repository=new GlitterArtworkRepository(player,levels,progress,artwork,directory);
                var snapshot=repository.BuildGallerySnapshot();
                Check(levels.Length>2&&snapshot.Entries.Length==levels.Length,"Snapshot includes every shipped level.");
                Check(snapshot.Entries.All(entry=>!entry.Completed),"Jumping to the last level does not complete unplayed entries.");

                int completed=0;var level=levels[completed];
                player.levels.Add(new GlitterLevelSave{id=level.level_id,artwork=level.artwork_id,completed=true});
                snapshot=repository.BuildGallerySnapshot();
                Check(snapshot.Entries.Count(entry=>entry.Completed)==1&&snapshot.Entries[completed].Completed,"Only the explicitly completed record is colored.");
                Check(repository.OpenDetail(completed).Index==completed,"The recorded completed artwork can open.");
                repository.CloseDetail();bool refused=false;
                try{repository.OpenDetail(1);}catch(InvalidOperationException){refused=true;}
                Check(refused,"An unplayed artwork cannot open as completed.");

                for(int index=1;index<=2;index++)
                {
                    var board=GlitterBoard.Load(levels[index].artwork_id);
                    var order=Enumerable.Range(0,board.Groups.Length).Where(cell=>board.Groups[cell]>=0).ToArray();
                    Check(GlitterProgressSlots.Save(progress.DirectoryFor(levels[index].level_id),board.Width,board.Height,
                        GlitterProgressSlots.BitsFromOrder(board.Width,board.Height,order),order,index==1)!=null,"Created isolated progress fixture "+index+".");
                }
                snapshot=repository.BuildGallerySnapshot();
                Check(snapshot.Entries[1].Completed,"A persisted progress completion flag is recognized.");
                Check(!snapshot.Entries[2].Completed,"A full order without the completion flag stays unfinished.");
                Check(snapshot.Entries.Count(entry=>entry.Completed)==2,"Unrelated entries remain unfinished.");
                report.allPassed=true;
            }
            catch(Exception error){report.error=error.ToString();}
            finally
            {
                try
                {
                    repository?.Dispose();artwork?.Finish();
                    if(!string.Equals(Path.GetDirectoryName(directory),checksRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unexpected gallery fixture cleanup path.");
                    if(Directory.Exists(directory))Directory.Delete(directory,true);
                }
                catch(Exception error){report.allPassed=false;report.error+="\nCleanup: "+error;}
            }
            return JsonUtility.ToJson(report,true);
        }

        [MenuItem("Glitter Pixel/Verification/Gallery repository completion")]
        static void RunFromMenu()=>Debug.Log("[GlitterPixel] Gallery repository checks: "+Run());
    }
}
