using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace GlitterPixel
{
    // Resources GPB replaces the original runtime board cache; this file binds its identity to local progress.
    public sealed class GlitterProgressStore
    {
        const string LegacyPositions = "pixel_art_progress.json";
        [Serializable] sealed class Identity {public int version,width,height;public string level_id,artwork_id,fingerprint;public bool inferred;}
        [Serializable] sealed class ResetMarker {public string level_id;public bool was_completed;}
        readonly GlitterPlayer player;
        readonly GlitterArtworkCache artwork;
        public string Root {get;}
        public string LastLoadSource {get;private set;}="";
        public bool LastLoadReset {get;private set;}
        public GlitterProgressStore(string profileDirectory,GlitterPlayer player,GlitterArtworkCache artwork)
        {Root=Path.Combine(profileDirectory,"Progress");this.player=player;this.artwork=artwork;}
        public string DirectoryFor(string id)=>Path.Combine(Root,id);
        string IdentityPath(string id)=>Path.Combine(DirectoryFor(id),"board_identity.json");
        string MarkerPath(string id)=>Path.Combine(DirectoryFor(id),"mapping_stats_reset_pending.json");
        static void WriteJson(string path,string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));string temporary=path+".tmp";var bytes=new UTF8Encoding(false).GetBytes(text);
            using(var file=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(bytes,0,bytes.Length);file.Flush(true);}
            if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);
        }
        Identity ReadIdentity(string id)
        {
            string path=IdentityPath(id);if(!File.Exists(path))return null;
            try{var item=JsonUtility.FromJson<Identity>(File.ReadAllText(path));return item!=null&&item.version==1&&item.level_id==id&&item.width>0&&item.height>0&&!string.IsNullOrEmpty(item.artwork_id)&&!string.IsNullOrEmpty(item.fingerprint)?item:null;}catch(ArgumentException){return null;}
        }
        internal GlitterLevel[] LoadCampaign()
        {
            var levels = GlitterLevel.Load();
            // Resolve historical boards before loading progress binds each level to a board.
            foreach (var alternatives in GlitterLevel.LoadLegacyIntro().GroupBy(level => level.level_id))
            {
                string id = alternatives.Key;
                int index = Array.FindIndex(levels, level => level.level_id == id);
                if (index < 0) continue;

                var identity = ReadIdentity(id);
                var record = player.levels.FindLast(save => save.id == id && (identity == null || save.artwork == identity.artwork_id));
                var previous = alternatives.FirstOrDefault(level => level.artwork_id == (identity?.artwork_id ?? record?.artwork));
                if (previous != null && HasSavedProgress(previous, record)) levels[index] = previous;
            }
            return levels;
        }

        bool HasSavedProgress(GlitterLevel level, GlitterLevelSave record)
        {
            if (record?.completed == true || record?.order?.Length > 0) return true;

            string directory = DirectoryFor(level.level_id);
            int width = level.grid_width, height = level.grid_height;
            var snapshot = GlitterProgressSlots.Best(directory, width, height)
                ?? GlitterProgressSlots.ReadLegacy(Path.Combine(directory, GlitterProgressSlots.LegacyBinary), width, height)
                ?? ReadLegacyPositions(Path.Combine(directory, LegacyPositions), width, height);
            return snapshot != null && (snapshot.Completed || snapshot.Order.Length > 0);
        }

        void SaveResetMarker(string id,bool wasCompleted)
        {string path=MarkerPath(id);if(!File.Exists(path))WriteJson(path,JsonUtility.ToJson(new ResetMarker{level_id=id,was_completed=wasCompleted},true));}
        void FinalizeReset(string id)
        {
            string path=MarkerPath(id);if(!File.Exists(path))return;var marker=JsonUtility.FromJson<ResetMarker>(File.ReadAllText(path));if(marker==null||marker.level_id!=id)throw new InvalidDataException("Invalid mapping-stat reset marker: "+id);
            if(!marker.was_completed&&!player.IsLevelCompleted(id)){player.ResetUnfinishedStatistics(id);player.Save();string legacy=Path.Combine(DirectoryFor(id),"level_stats.json");if(File.Exists(legacy))File.Delete(legacy);}
            File.Delete(path);
        }
        void BindIdentity(GlitterLevel level,GlitterBoard board,GlitterLevelSave record)
        {
            string id=level.level_id,directory=DirectoryFor(id);var old=ReadIdentity(id);bool matching=old!=null&&old.fingerprint==level.CacheFingerprint&&old.artwork_id==level.artwork_id&&old.width==board.Width&&old.height==board.Height;
            bool inheritedMismatch=!string.IsNullOrEmpty(record.inheritedArtwork)&&record.inheritedArtwork!=level.artwork_id;
            bool unboundSlots=old==null&&(File.Exists(Path.Combine(directory,GlitterProgressSlots.SlotA))||File.Exists(Path.Combine(directory,GlitterProgressSlots.SlotB)))&&record.progressVersion>=3;
            if (unboundSlots && !inheritedMismatch && record.order?.Length > 0)
            {
                var slot = GlitterProgressSlots.Best(directory, board.Width, board.Height);
                if (slot != null && slot.Order.SequenceEqual(record.order)) unboundSlots = false;
            }
            if(!matching&&(old!=null||inheritedMismatch||unboundSlots))
            {
                var saved=GlitterProgressSlots.Best(directory);if(old!=null||inheritedMismatch)SaveResetMarker(id,saved!=null&&saved.Completed);
                ClearProgress(id);record.order=Array.Empty<int>();record.progressVersion=3;LastLoadReset=true;
                foreach(string path in new[]{IdentityPath(id),IdentityPath(id)+".bak",IdentityPath(id)+".tmp"})if(File.Exists(path))File.Delete(path);
            }
            if(!matching)
            {
                bool legacy=record.progressVersion<3&&record.order!=null&&record.order.Length>0&&!LastLoadReset;
                if(legacy)
                {
                    string path=Path.Combine(directory,LegacyPositions);if(!File.Exists(path))
                    {var positions=new JArray();foreach(int index in record.order)if(index>=0&&index<(long)board.Width*board.Height)positions.Add(new JObject{{"x",index%board.Width},{"y",index/board.Width}});WriteJson(path,new JObject{{"coloredPositions",positions}}.ToString());}
                }
                old=new Identity{version=1,level_id=id,artwork_id=level.artwork_id,fingerprint=level.CacheFingerprint,width=board.Width,height=board.Height,inferred=legacy};WriteJson(IdentityPath(id),JsonUtility.ToJson(old,true));
            }
            record.progressIdentityInferred=old.inferred;record.inheritedArtwork=null;FinalizeReset(id);
        }
        static GlitterProgressSnapshot ReadLegacyPositions(string path,int width,int height)
        {
            if(!File.Exists(path))return null;JObject data;
            try{data=JObject.Parse(File.ReadAllText(path));}catch(JsonException){return null;}
            if(!(data["coloredPositions"] is JArray positions))return null;var bits=new byte[((long)width*height+7)>>3];var order=new List<int>();var seen=new HashSet<int>();
            foreach (var point in positions)
            {
                if (!(point is JObject position) || !IsCoordinate(position["x"]) || !IsCoordinate(position["y"])) continue;
                double x = (double)position["x"], y = (double)position["y"];
                if (!(x >= 0 && x < width && y >= 0 && y < height)) continue;
                int index = (int)y * width + (int)x;
                if (!seen.Add(index)) continue;
                bits[index >> 3] |= (byte)(1 << (index & 7));
                order.Add(index);
            }
            return new GlitterProgressSnapshot{Width=width,Height=height,Generation=0,Flags=0,Bits=bits,Order=order.ToArray(),Path=path};
        }
        static bool IsCoordinate(JToken value) => value?.Type == JTokenType.Integer || value?.Type == JTokenType.Float;

        public GlitterProgressSnapshot Load(GlitterLevel level,GlitterBoard board,GlitterLevelSave record)
        {
            LastLoadReset=false;BindIdentity(level,board,record);string directory=DirectoryFor(level.level_id);var snapshot=GlitterProgressSlots.Best(directory,board.Width,board.Height);LastLoadSource="v3";
            if(snapshot==null)
            {
                snapshot=GlitterProgressSlots.ReadLegacy(Path.Combine(directory,GlitterProgressSlots.LegacyBinary),board.Width,board.Height);LastLoadSource="legacy-binary";
                if(snapshot==null){snapshot=ReadLegacyPositions(Path.Combine(directory,LegacyPositions),board.Width,board.Height);LastLoadSource="legacy-positions";}
                if(snapshot!=null){var migrated=GlitterProgressSlots.Save(directory,board.Width,board.Height,snapshot.Bits,snapshot.Order,false);if(migrated!=null){snapshot=migrated;LastLoadSource="migrated-v3";}}
            }
            if (!LastLoadReset) snapshot = RecoverProfileOrder(directory, board, record, snapshot);
            if(snapshot==null){LastLoadSource="empty";snapshot=new GlitterProgressSnapshot{Width=board.Width,Height=board.Height,Bits=new byte[(board.Groups.Length+7)>>3],Order=Array.Empty<int>(),Generation=0};}
            if(record.progressVersion<3){record.progressVersion=3;player.Save();}return snapshot;
        }

        GlitterProgressSnapshot RecoverProfileOrder(string directory, GlitterBoard board, GlitterLevelSave record, GlitterProgressSnapshot snapshot)
        {
            int savedCount = snapshot?.Order.Length ?? 0;
            if (snapshot?.Completed == true || record.order == null || record.order.Length <= savedCount) return snapshot;

            // The profile is written before the background snapshot, so its order can extend the latest slot.
            var order = record.order.Where(index => index >= 0 && index < board.Groups.Length && board.Groups[index] >= 0).Distinct().ToArray();
            if (order.Length <= savedCount || (snapshot != null && !snapshot.Order.SequenceEqual(order.Take(savedCount)))) return snapshot;

            var bits = GlitterProgressSlots.BitsFromOrder(board.Width, board.Height, order);
            bool completed = order.Length == board.Total;
            LastLoadSource = "profile-order";
            return GlitterProgressSlots.Save(directory, board.Width, board.Height, bits, order, completed)
                ?? new GlitterProgressSnapshot { Width = board.Width, Height = board.Height, Bits = bits, Order = order, Flags = completed ? 1 : 0 };
        }

        public bool IsMarkedCompleted(string id)=>GlitterProgressSlots.Best(DirectoryFor(id))?.Completed??false;
        public void ClearProgress(string id)
        {
            string directory=DirectoryFor(id);foreach(string name in new[]{GlitterProgressSlots.SlotA,GlitterProgressSlots.SlotB,GlitterProgressSlots.LegacyBinary,LegacyPositions,LegacyPositions+".tmp",LegacyPositions+".bak"})
            {string path=Path.Combine(directory,name);if(File.Exists(path))File.Delete(path);}artwork.ClearProgressCover(id);
        }
    }
}
