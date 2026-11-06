using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    [Serializable] public class GlitterConfig
    {
        [Serializable] private class Envelope { public GlitterConfig values; }
        public int InitialCoins = 200, NormalLevelCoinReward = 45, HardLevelCoinReward = 50;
        public int CompletionAdMultiplier = 3, CompletionAdUnlockLevel = 999, CompletionHomeLevel = 10;
        public int HintUnlockLevel = 3, BombUnlockLevel = 6, MagicWandUnlockLevel = 9;
        public int TipBoosteramount = 2, BombBoosteramount = 1, MagicWandBoosteramount = 1;
        public int HintCoinPrice = 200, BombCoinPrice = 230, MagicWandCoinPrice = 270;
        public int RDTipBoosteramountA = 2, RDBombBoosteramountA = 1, RDMagicWandBoosteramountA = 1;
        public int RDTipBoosteramountB = 2, RDTipBoostertimeB = 10, RDTipBoosterDelayB = 15, RDTipBoosterCDB = 30;
        public int unlockRDBoosterB=3;
        public string RDTipBoosterProgressB="50";
        public double AverageFillStepSeconds = 1.95;
        public float IdleZoomHintDelaySeconds = 10, IdleZoomHintScale = 2;
        public static GlitterConfig Load() => JsonUtility.FromJson<Envelope>(GlitterAssets.Text("assets/data/game_config")).values;
        public int Unlock(string id) => id == "hint" ? HintUnlockLevel : id == "bomb" ? BombUnlockLevel : MagicWandUnlockLevel;
        public int Price(string id) => id == "hint" ? HintCoinPrice : id == "bomb" ? BombCoinPrice : MagicWandCoinPrice;
        public int Reward(string id) => Mathf.Max(1, id == "hint" ? RDTipBoosteramountA : id == "bomb" ? RDBombBoosteramountA : RDMagicWandBoosteramountA);
    }

    public static class GlitterAssets
    {
        public const string Root = "Original/";
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        public static string Text(string path) => Resources.Load<TextAsset>(Root + path).text;
        public static Texture2D Texture(string path) => Resources.Load<Texture2D>(Root + path);
        public static Sprite Sprite(string path)
        {
            if (sprites.TryGetValue(path, out var result)) return result;
            var tex = Texture(path);
            if (tex == null) throw new FileNotFoundException("Original texture: " + path);
            result = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100);
            result.name = path;
            sprites[path] = result;
            return result;
        }
        public static AudioClip Audio(string path) => Resources.Load<AudioClip>(Root + path);
    }

    [Serializable] public class GlitterLevel
    {
        public string level_id, artwork_id;
        public int grid_width, grid_height, difficulty, fill_steps;
        public bool IsHard=>difficulty>=3;
        public string CacheFingerprint
        {
            get
            {
                string identity=$"{level_id}|{artwork_id}|res://assets/data/campaign/{artwork_id}.png|{grid_width}|{grid_height}|{fill_steps}|generator:2|order:2|gray:2";
                using(var hash=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity))).Replace("-","").ToLowerInvariant();
            }
        }
        [Serializable] class Catalog { public GlitterLevel[] levels; }
        public static GlitterLevel[] Load() => JsonUtility.FromJson<Catalog>(GlitterAssets.Text("assets/data/campaign/level")).levels;
    }

    public sealed class GlitterBoard
    {
        public int Width, Height, Total;
        public Color32[] Colors, GroupColors;
        public short[] Groups;
        public int[] ComponentCounts;
        public List<int>[] Pixels;
        public RectInt Bounds;
        public static GlitterBoard Load(string artwork)
        {
            return FromBytes(ReadBytes(artwork),artwork);
        }
        public static byte[] ReadBytes(string artwork)
        {
            var data = Resources.Load<TextAsset>(GlitterAssets.Root + "Boards/" + artwork);
            if (data == null) throw new FileNotFoundException("Original board: " + artwork);
            return data.bytes;
        }
        public static GlitterBoard FromBytes(byte[] data,string artwork)
        {
            using (var reader = new BinaryReader(new MemoryStream(data)))
            {
                if (new string(reader.ReadChars(4)) != "GPB1") throw new InvalidDataException(artwork);
                var b = new GlitterBoard { Width = reader.ReadInt32(), Height = reader.ReadInt32() };
                int count = reader.ReadInt32(); b.GroupColors = new Color32[count]; b.ComponentCounts = new int[count]; b.Pixels = new List<int>[count];
                for (int g = 0; g < count; g++)
                {
                    b.GroupColors[g] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                    int size = reader.ReadInt32(); b.ComponentCounts[g] = reader.ReadInt32(); reader.ReadInt32();
                    b.Pixels[g] = new List<int>(size);
                }
                b.Colors = new Color32[b.Width * b.Height]; b.Groups = new short[b.Colors.Length];
                for (int i = 0; i < b.Colors.Length; i++) b.Colors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                int minX = b.Width, minY = b.Height, maxX = 0, maxY = 0;
                for (int i = 0; i < b.Groups.Length; i++)
                {
                    int g = b.Groups[i] = reader.ReadInt16(); if (g < 0) continue;
                    b.Pixels[g].Add(i); b.Total++;
                    minX = Math.Min(minX, i % b.Width); maxX = Math.Max(maxX, i % b.Width);
                    minY = Math.Min(minY, i / b.Width); maxY = Math.Max(maxY, i / b.Width);
                }
                b.Bounds = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1); return b;
            }
        }
        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public int Index(int x, int y) => Inside(x, y) ? y * Width + x : -1;
        public int Group(int x, int y) { int i = Index(x, y); return i < 0 ? -1 : Groups[i]; }
        public Vector2Int Cell(int index) => new Vector2Int(index % Width, index / Width);
    }

    public sealed class GlitterState
    {
        public readonly GlitterBoard Board;
        public readonly bool[] Committed, Arrived;
        public readonly int[] GroupCount, VisibleCount;
        public readonly bool[] Hidden;
        public readonly List<int> Order = new List<int>();
        public int Count, Visible;
        public bool Complete => Count >= Board.Total;
        public GlitterState(GlitterBoard b, int[] savedOrder = null)
        {
            Board = b; Committed = new bool[b.Groups.Length]; Arrived = new bool[b.Groups.Length];
            GroupCount = new int[b.Pixels.Length]; VisibleCount = new int[b.Pixels.Length]; Hidden = new bool[b.Pixels.Length];
            if (savedOrder == null) return;
            foreach (int i in savedOrder)
                if (i >= 0 && i < b.Groups.Length && b.Groups[i] >= 0 && !Committed[i]) { Commit(i); Arrive(i); }
            for (int g = 0; g < Hidden.Length; g++) Hidden[g] = IsComplete(g);
        }
        public bool CanFill(int i) => i >= 0 && i < Board.Groups.Length && Board.Groups[i] >= 0 && !Committed[i];
        public bool IsComplete(int g) => g >= 0 && GroupCount[g] >= Board.Pixels[g].Count;
        public void Commit(int i) { if (!CanFill(i)) return; Committed[i] = true; Count++; GroupCount[Board.Groups[i]]++; Order.Add(i); }
        public bool Arrive(int i) { if (i < 0 || !Committed[i] || Arrived[i]) return false; Arrived[i] = true; Visible++; VisibleCount[Board.Groups[i]]++; return true; }
        public float Progress => Board.Total == 0 ? 0 : (float)Visible / Board.Total;
        public void Settle() { foreach (int i in Order) Arrive(i); }
        public int NextGroup(int from) { for (int j = 1; j <= Hidden.Length; j++) { int g = (from + j + Hidden.Length) % Hidden.Length; if (!IsComplete(g)) return g; } return -1; }
    }

    public static class GlitterRules
    {
        // Same traversal order as fill_preparation.gd and fill_animator.gd.
        static readonly Vector2Int[] offsets = { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right,
            new Vector2Int(-1,-1),new Vector2Int(1,-1),new Vector2Int(-1,1),new Vector2Int(1,1) };
        public static List<int> Connected(GlitterState s, int seed)
        {
            var result = new List<int>(); if (!s.CanFill(seed)) return result;
            var b = s.Board; int group = b.Groups[seed]; var visited = new bool[b.Groups.Length]; var q = new List<int> { seed }; visited[seed] = true;
            for (int head = 0; head < q.Count; head++)
            {
                int i = q[head]; if (s.CanFill(i)) result.Add(i); var p = b.Cell(i);
                foreach (var d in offsets) { int n = b.Index(p.x + d.x, p.y + d.y); if (n >= 0 && !visited[n] && b.Groups[n] == group) { visited[n] = true; q.Add(n); } }
            }
            return result;
        }
        public static List<int> ToolTargets(GlitterState s, string id, int seed)
        {
            if (!s.CanFill(seed)) return new List<int>();
            var b = s.Board;
            if (id == "magic") return b.Pixels[b.Groups[seed]].Where(s.CanFill).ToList();
            var result = new List<int>(); var cell = b.Cell(seed);
            for (int y = Math.Max(0, cell.y - 8); y < Math.Min(b.Height, cell.y + 9); y++)
                for (int x = Math.Max(0, cell.x - 8); x < Math.Min(b.Width, cell.x + 9); x++)
                    if ((x-cell.x)*(x-cell.x)+(y-cell.y)*(y-cell.y) <= 64 && s.CanFill(y*b.Width+x)) result.Add(y*b.Width+x);
            GlitterBombOrder.Sort(result,b,cell);return result;
        }
        public static int Nearest(GlitterState s, Vector2Int p, int group, float scale)
        {
            var b = s.Board; float expand = b.Width / 12f;
            int radius = (int)(Math.Min(5, (int)(expand*.5f+.5f)) * (1 - Mathf.Clamp01((scale-1)/(expand-1))));
            Func<int,int,int> valid = (x,y) => { int i=b.Index(x,y); return s.CanFill(i) && b.Groups[i]==group ? i : -1; };
            for (int r=1;r<=radius;r++)
            {
                for (int a=0;a<=r;a++) { int i=valid(p.x-a,p.y-r); if(i>=0)return i; if(a>0&&(i=valid(p.x+a,p.y-r))>=0)return i; }
                for (int a=0;a<=r;a++) { int i=valid(p.x-a,p.y+r); if(i>=0)return i; if(a>0&&(i=valid(p.x+a,p.y+r))>=0)return i; }
                for (int a=0;a<=r;a++) { int i=valid(p.x-r,p.y-a); if(i>=0)return i; if(a>0&&(i=valid(p.x-r,p.y+a))>=0)return i; }
                for (int a=0;a<=r;a++) { int i=valid(p.x+r,p.y-a); if(i>=0)return i; if(a>0&&(i=valid(p.x+r,p.y+a))>=0)return i; }
            }
            return -1;
        }
        public static List<int> OrderPath(GlitterBoard b, List<int> cells, int seed, int limit=2000)
        {
            var remaining=new HashSet<int>(cells); var result=new List<int>(cells.Count); int current=remaining.Contains(seed)?seed:cells[0];
            while(remaining.Count>0 && result.Count<limit)
            {
                if(remaining.Remove(current))result.Add(current); if(remaining.Count==0)break;
                var p=b.Cell(current); int next=-1;
                for(int r=1;r<=Math.Max(b.Width,b.Height)&&next<0;r++)
                {
                    int left=p.x-r,right=p.x+r,top=p.y-r,bottom=p.y+r;
                    for(int x=left;x<=right&&next<0;x++) { int i=b.Index(x,top);if(remaining.Contains(i))next=i; }
                    for(int y=top+1;y<=bottom&&next<0;y++) { int i=b.Index(right,y);if(remaining.Contains(i))next=i; }
                    for(int x=right-1;x>=left&&next<0;x--) { int i=b.Index(x,bottom);if(remaining.Contains(i))next=i; }
                    for(int y=bottom-1;y>top&&next<0;y--) { int i=b.Index(left,y);if(remaining.Contains(i))next=i; }
                }
                if(next<0)break; current=next;
            }
            foreach(int i in cells)if(remaining.Remove(i))result.Add(i); return result;
        }
        public static float GemInterval(int n) => n<=9?.08f:n<=19?.06f:n<=29?.04f:n<=49?.03f:.016f;
        public static int CompareFlights(GlitterFlight left,GlitterFlight right)
        {
            double a=left.launch,b=right.launch;bool same=GodotEqual(a,b);
            return same?left.sequence.CompareTo(right.sequence):a.CompareTo(b);
        }
        public static bool GodotEqual(double a,double b)=>a==b||Math.Abs(a-b)<Math.Max(.00001,.00001*Math.Abs(a));
        public static float PathInterval(int n, bool yarn)
        {
            if(yarn && n>=20 && n<=67)return n<30?.048f:n<40?.039f:n<50?.0345f:.0285f;
            float value=n<10?.13f:n<20?.11f:n<30?.095f:n<40?.08f:n<50?.07f:.06f;
            return value*(yarn?.675f:1);
        }
        public static float Ease(float t) => t*t*(3-2*t);
        public static float FlyEase(float value)
        {
            float lo=0,hi=1;
            for(int i=0;i<10;i++){float u=(lo+hi)*.5f,v=1-u,x=3*v*v*u*.33f+3*v*u*u*.68f+u*u*u;if(x<value)lo=u;else hi=u;}
            return 1-Mathf.Pow(1-(lo+hi)*.5f,3);
        }
        public static float HintEase(float value)
            =>FastOutSlowIn(value,14);
        public static float PaletteEase(float value)
            =>FastOutSlowIn(value,10);
        static float FastOutSlowIn(float value,int iterations)
        {
            float lo=0,hi=1; for(int i=0;i<iterations;i++) { float u=(lo+hi)*.5f,v=1-u; float x=3*v*v*u*.4f+3*v*u*u*.2f+u*u*u; if(x<value)lo=u;else hi=u; }
            float t=(lo+hi)*.5f;return 3*(1-t)*t*t+t*t*t;
        }
    }

    [Serializable] public partial class GlitterLevelSave
    {
        public string id, artwork, skin="gem";
        public string completionSkin="",completionVariant="";
        public bool completionStyleInferred;
        public int[] order=Array.Empty<int>();
        public int progressVersion;
        public bool progressIdentityInferred;
        [NonSerialized] internal string inheritedArtwork;
        public bool completed, coinsGranted, bonusGranted, coinsCollected,attempted,lastAttemptReplayed;
        public int hintUses, maxCombo, onePassColors;
        public List<int> rewardedColorGroups = new List<int>();
        public GlitterCompletionReceipt completionCoins;
        public GlitterCompletionReceipt CompletionReceipt=>completionCoins!=null&&completionCoins.version==1?completionCoins:null;
        public GlitterOnePassSnapshot onePass=new GlitterOnePassSnapshot();
        public int replayCount,floatingAttempt;
        public string floatingSeen="";
        public float elapsed;
        public void RestoreLegacyReceipt(GlitterLevel level,GlitterConfig config)
        {
            if(CompletionReceipt!=null||!coinsGranted)return;
            completionCoins=new GlitterCompletionReceipt{version=1,level_id=id,@base=level.IsHard?config.HardLevelCoinReward:config.NormalLevelCoinReward,ad_multiplier=Math.Max(1,config.CompletionAdMultiplier),bonus_claimed=bonusGranted,settled=coinsCollected||bonusGranted,inferredLegacy=true};
        }
    }
    [Serializable] public partial class GlitterPlayer
    {
        public int version=1,currentLevel,coins=200,hints=2,bombs=1,magic=1;
        public long floatingAvailableUnixMs;
        public string skin="gem",gemVariant="single";
        public bool music=true,sound=true,vibration=true,highlight=true,autoSwitch=true,tutorialDone,zoomTutorialDone,navigationDone;
        public int navigationVersion;
        public bool navigationSuppressedOnUpgrade,autoColorExplained,doubleTapPending,doubleTapHandled,doubleTapLearned;
        public bool zoomHintShown,pinchZoomed,zoomButtonsShown,zoomButtonUsed;
        public bool styleTipShown;
        public List<string> toolTutorials=new List<string>();
        public List<GlitterLevelSave> levels=new List<GlitterLevelSave>();
        public int Count(string id) => id=="hint"?hints:id=="bomb"?bombs:magic;
        public void Change(string id,int n) { if(id=="hint")hints=Math.Max(0,hints+n);else if(id=="bomb")bombs=Math.Max(0,bombs+n);else magic=Math.Max(0,magic+n); }
        public GlitterLevelSave Level(GlitterLevel level)
        {
            var entry=levels.Find(s=>s.id==level.level_id && s.artwork==level.artwork_id);
            if(entry==null){entry=new GlitterLevelSave{id=level.level_id,artwork=level.artwork_id,statisticsVersion=1};InheritLevelHistory(entry,levels.LastOrDefault(record=>record.id==level.level_id));levels.Add(entry);}ShareLevelCompletion(entry);return entry;
        }
        public bool RecordCompletion(GlitterLevelSave record,int index,int levelCount,int reward,int multiplier=3)
        {
            bool prior=levels.Any(saved=>saved.id==record.id&&(saved.completed||saved.coinsGranted||saved.CompletionReceipt!=null));bool first=!prior&&!record.completed&&!record.coinsGranted&&record.CompletionReceipt==null&&reward>0;record.completed=true;
            if(first){record.coinsGranted=true;record.completionCoins=new GlitterCompletionReceipt{version=1,level_id=record.id,@base=reward,ad_multiplier=Math.Max(1,multiplier)};coins+=reward;}
            currentLevel=Math.Max(currentLevel,Math.Min(index+1,levelCount-1));return first;
        }
        public static string SavePath
        {
            get
            {
                string path=Path.Combine(Application.persistentDataPath,"GlitterPixel","player.json");
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetString("GlitterPixel17PreviewSave",path);
#else
                return path;
#endif
            }
        }
        public static GlitterPlayer Load(GlitterConfig config)
            =>GlitterProfileStorage.Load(config,SavePath);
        public void Save()
            =>GlitterProfileStorage.Save(this);
    }
}
