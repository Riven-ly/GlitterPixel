using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    // Standalone fixtures exercise file I/O without touching the active player's profile.
    public static class GlitterProfileStorageChecks
    {
        [Serializable] sealed class Case { public string name,error=""; public bool passed; }
        [Serializable] sealed class Report { public bool allPassed; public string cleanupError=""; public Case[] cases; }
        const string ValidProfile="{\"version\":2,\"coins\":73,\"currentLevel\":4,\"skin\":\"shimmer\",\"gemVariant\":\"multiline\",\"sound\":false,\"levels\":[],\"toolTutorials\":[]}";

        static void Require(bool condition,string message)
        {if(!condition)throw new InvalidOperationException(message);}

        static void Check(List<Case> cases,string name,Action action)
        {
            var result=new Case{name=name};cases.Add(result);
            try{action();result.passed=true;}catch(Exception error){result.error=error.ToString();}
        }

        static string ProfilePath(string directory,string name)
        {
            string folder=Path.Combine(directory,name);Directory.CreateDirectory(folder);return Path.Combine(folder,"player.json");
        }

        static void Write(string path,string json)=>File.WriteAllText(path,json,new UTF8Encoding(false));

        static void RequireBackup(GlitterPlayer player,string path)
        {
            Require(player.LoadedFromBackup,"A valid backup was not selected.");
            Require(player.LoadedProfilePath==Path.GetFullPath(path)+".bak","The selected profile is not the fixture backup.");
            Require(player.coins==73&&player.currentLevel==4&&player.skin=="shimmer","Backup profile values changed.");
        }

        public static string Run()
        {
            string checksRoot=Path.GetFullPath(Path.Combine(Path.GetTempPath(),"GlitterPixelProfileStorageChecks"));
            string directory=Path.GetFullPath(Path.Combine(checksRoot,Guid.NewGuid().ToString("N")));
            Directory.CreateDirectory(directory);
            var report=new Report();var cases=new List<Case>();
            var config=new GlitterConfig{InitialCoins=231,TipBoosteramount=5,BombBoosteramount=7,MagicWandBoosteramount=9};
            try
            {
                Check(cases,"current-profile-roundtrip",()=>
                {
                    string path=ProfilePath(directory,"current");Write(path,ValidProfile);
                    var player=GlitterPlayer.Load(config,path);
                    Require(!player.LoadedFromBackup&&player.LoadedSchemaVersion==2,"The current primary profile was not selected.");
                    Require(player.coins==73&&player.currentLevel==4&&player.skin=="shimmer"&&player.gemVariant=="multiline"&&!player.sound,"Current profile values changed.");
                    player.Save();var loaded=GlitterPlayer.Load(config,path);
                    Require(JsonUtility.ToJson(player)==JsonUtility.ToJson(loaded),"The saved profile did not roundtrip.");
                });
                Check(cases,"legacy-profile-without-version",()=>
                {
                    string path=ProfilePath(directory,"legacy");Write(path,"{\"coins\":0,\"sound\":false,\"levels\":[],\"toolTutorials\":[]}");
                    var player=GlitterPlayer.Load(config,path);
                    Require(player.LoadedSchemaVersion==0&&player.version==GlitterProfileStorage.FormatVersion,"Legacy version was not migrated.");
                    Require(player.skin=="gem"&&player.navigationSuppressedOnUpgrade&&player.coins==0&&!player.sound&&player.hints==5,"Legacy values or configured defaults changed.");
                    player.Save();Require(GlitterPlayer.Load(config,path).LoadedSchemaVersion==GlitterProfileStorage.FormatVersion,"The migrated version was not persisted.");
                });
                var invalidVersions=new Dictionary<string,string>
                {
                    {"string","\"broken\""},{"numeric-string","\"2\""},{"overflow","2147483648"},
                    {"big-integer","9999999999999999999999999999999999999999"},
                    {"negative","-1"},{"fractional","2.5"},{"null","null"},{"boolean","true"},{"object","{}"}
                };
                foreach(var fixture in invalidVersions)
                {
                    string name=fixture.Key,value=fixture.Value;
                    Check(cases,"invalid-version-"+name+"-uses-backup",()=>
                    {
                        string path=ProfilePath(directory,name);Write(path,"{\"version\":"+value+",\"coins\":999}");Write(path+".bak",ValidProfile);
                        RequireBackup(GlitterPlayer.Load(config,path),path);
                    });
                }
                Check(cases,"malformed-primary-keeps-valid-backup-on-save",()=>
                {
                    string path=ProfilePath(directory,"malformed");Write(path,"{\"version\":");Write(path+".bak",ValidProfile);var backup=File.ReadAllBytes(path+".bak");
                    var recovered=GlitterPlayer.Load(config,path);RequireBackup(recovered,path);recovered.coins=88;recovered.Save();
                    Require(backup.SequenceEqual(File.ReadAllBytes(path+".bak")),"Recovery replaced the valid backup with the broken primary.");
                    var loaded=GlitterPlayer.Load(config,path);Require(!loaded.LoadedFromBackup&&loaded.coins==88,"The recovered primary was not saved.");
                });
                Check(cases,"invalid-version-keeps-valid-backup-on-save",()=>
                {
                    string path=ProfilePath(directory,"version-backup-preserved");Write(path,"{\"version\":2147483648}");Write(path+".bak",ValidProfile);var backup=File.ReadAllBytes(path+".bak");
                    var recovered=GlitterPlayer.Load(config,path);RequireBackup(recovered,path);recovered.Save();
                    Require(backup.SequenceEqual(File.ReadAllBytes(path+".bak")),"Recovery did not preserve the valid backup.");
                    Require(!GlitterPlayer.Load(config,path).LoadedFromBackup,"The repaired primary remains unreadable.");
                });
                Check(cases,"both-invalid-profiles-fail-without-overwrite",()=>
                {
                    string path=ProfilePath(directory,"both-invalid"),primary="{\"version\":\"broken\"}",backup="{\"version\":2147483648}";
                    Write(path,primary);Write(path+".bak",backup);bool refused=false;
                    try{GlitterPlayer.Load(config,path);}catch(InvalidDataException){refused=true;}
                    Require(refused,"Two invalid profiles did not produce an explicit failure.");
                    Require(File.ReadAllText(path)==primary&&File.ReadAllText(path+".bak")==backup,"Failed recovery changed profile files.");
                });
            }
            finally
            {
                try
                {
                    // Verify the exact temporary parent before performing recursive cleanup.
                    if(!string.Equals(Path.GetDirectoryName(directory),checksRoot,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unexpected profile check cleanup path.");
                    if(Directory.Exists(directory))Directory.Delete(directory,true);
                }
                catch(Exception error){report.cleanupError=error.ToString();}
            }
            report.cases=cases.ToArray();report.allPassed=report.cleanupError.Length==0&&cases.All(result=>result.passed);
            return JsonUtility.ToJson(report,true);
        }

        [MenuItem("Glitter Pixel/Verification/Profile storage recovery")]
        static void RunFromMenu()=>Debug.Log("[GlitterPixel] Profile storage checks: "+Run());
    }
}
