using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GlitterPixel
{
    // Unity's own editable profile format. Original private SQLite/CFG data is not presumed present.
    public static class GlitterProfileStorage
    {
        public const int FormatVersion=2;
        static GlitterPlayer Fresh(GlitterConfig config)=>new GlitterPlayer{version=FormatVersion,coins=config.InitialCoins,hints=config.TipBoosteramount,bombs=config.BombBoosteramount,magic=config.MagicWandBoosteramount};
        static int ReadVersion(JObject json)
        {
            var property=json.Property("version");if(property==null)return 0;
            var value=property.Value;
            if(value.Type!=JTokenType.Integer||!int.TryParse(value.ToString(Formatting.None),NumberStyles.None,CultureInfo.InvariantCulture,out int version))
                throw new InvalidDataException("The player profile version must be a non-negative 32-bit integer.");
            return version;
        }
        static GlitterPlayer Read(string path,GlitterConfig config)
        {
            var json=JObject.Parse(File.ReadAllText(path));if(!json.HasValues)throw new InvalidDataException("The player profile is empty.");
            var player=Fresh(config);bool missingSkin=json.Property("skin")==null;int originalVersion=ReadVersion(json);
            if(missingSkin)player.skin="gem";JsonUtility.FromJsonOverwrite(json.ToString(Formatting.None),player);player.LoadedSchemaVersion=originalVersion;
            // Before music had its own switch, sound was the player's only audio preference.
            if(json.Property("music")==null)player.music=player.sound;
            if(missingSkin){player.skin="gem";player.navigationSuppressedOnUpgrade=true;}
            else if(player.skin!="gem"&&player.skin!="yarn"&&player.skin!="shimmer")player.skin="gem";
            if(player.gemVariant!="single"&&player.gemVariant!="multiline")player.gemVariant="single";
            if(player.levels==null)player.levels=new List<GlitterLevelSave>();if(player.toolTutorials==null)player.toolTutorials=new List<string>();
            player.version=FormatVersion;return player;
        }
        static bool TryRead(string path,GlitterConfig config,out GlitterPlayer player,out Exception error)
        {
            player=null;error=null;
            try{player=Read(path,config);return true;}
            catch(JsonException e){error=e;return false;}
            catch(ArgumentException e){error=e;return false;}
            catch(IOException e){error=e;return false;}
            catch(InvalidDataException e){error=e;return false;}
            catch(UnauthorizedAccessException e){error=e;return false;}
        }
        public static GlitterPlayer Load(GlitterConfig config,string path)
        {
            string primary=Path.GetFullPath(path),backup=primary+".bak";GlitterPlayer player;Exception error=null;
            if(File.Exists(primary)&&TryRead(primary,config,out player,out error))
            {player.BindProfile(primary,primary,false);return player;}
            if(File.Exists(backup)&&TryRead(backup,config,out player,out var backupError))
            {player.BindProfile(primary,backup,true);return player;}
            if(File.Exists(primary)||File.Exists(backup))throw new InvalidDataException("No readable Glitter Pixel profile remains at "+primary,error);
            player=Fresh(config);player.LoadedSchemaVersion=FormatVersion;player.BindProfile(primary,"",false);return player;
        }
        public static void Save(GlitterPlayer player)
        {
            string path=player.ProfilePath,temp=path+".tmp";Directory.CreateDirectory(Path.GetDirectoryName(path));var bytes=new UTF8Encoding(false).GetBytes(JsonUtility.ToJson(player,true));
            using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
            if(File.Exists(path))File.Replace(temp,path,player.PreserveProfileBackup?null:path+".bak");else File.Move(temp,path);
            player.ProfileSaved();
        }
    }
}
