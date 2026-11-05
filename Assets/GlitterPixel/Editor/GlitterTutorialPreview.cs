using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterTutorialPreview
    {
        static GlitterTutorialPreview(){EditorApplication.playModeStateChanged+=OnPlayState;}
        [MenuItem("Glitter Pixel/Observe 17 double tap in isolated profile")]
        public static void ObserveFirst()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before opening the isolated first tutorial.");
            string path=Path.GetFullPath("work/glitter-pixel/verification/17-new-player-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff")+"/player.json");
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel17ObserveFirst",true);EditorApplication.isPlaying=true;
        }
        [Serializable] class RecordedProfile{public string savePath;}
        [MenuItem("Glitter Pixel/Observe 17 zoom reading in isolated profile")]
        public static void ObserveZoomReading()
        {
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-double-runtime.json"));StartZoom(source.savePath,false);
        }
        [MenuItem("Glitter Pixel/Observe 17 zoom button in isolated profile")]
        public static void ObserveZoomButton()=>StartZoom(SessionState.GetString("GlitterPixel17ZoomCheckpoint",""),true);
        [MenuItem("Glitter Pixel/Observe 17 Hint lesson in isolated profile")]
        public static void ObserveHint()=>StartTool("hint");
        [MenuItem("Glitter Pixel/Observe 17 Bomb lesson in isolated profile")]
        public static void ObserveBomb()=>StartTool("bomb");
        [MenuItem("Glitter Pixel/Observe 17 Magic lesson in isolated profile")]
        public static void ObserveMagic()=>StartTool("magic");
        [MenuItem("Glitter Pixel/Observe 17 style reading in isolated profile")]
        public static void ObserveStyleReading()=>StartStyle("reading");
        [MenuItem("Glitter Pixel/Observe 17 style choose in isolated profile")]
        public static void ObserveStyleChoose()=>StartStyle("choose");
        [MenuItem("Glitter Pixel/Observe 17 style cycle in isolated profile")]
        public static void ObserveStyleCycle()=>StartStyle("cycle");
        [MenuItem("Glitter Pixel/Observe 17 idle hint in isolated profile")]
        public static void ObserveIdle()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing an idle guide.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/17-idle-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
            Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel17ObserveIdle",true);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 17 first focus cancel in isolated profile")]
        public static void ObserveFirstCancel()=>StartFirstLifecycle("cancel");
        [MenuItem("Glitter Pixel/Observe 17 saved first progress fixture")]
        public static void ObserveFirstSaved()=>StartFirstLifecycle("saved");
        [MenuItem("Glitter Pixel/Observe 18 hard card catalog C")]
        public static void ObserveHardTimeline()=>StartHard("timeline",2);
        [MenuItem("Glitter Pixel/Observe 18 medium catalog B")]
        public static void ObserveHardMedium()=>StartHard("medium",1);
        [MenuItem("Glitter Pixel/Observe 18 judgment algorithms")]
        public static void ObserveJudgmentAlgorithms()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing judgment algorithms.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/18-judgment-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel18ObserveJudgment",true);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 18 judgment feedback")]
        public static void ObserveJudgmentFeedback()=>StartJudgmentFeedback(false);
        [MenuItem("Glitter Pixel/Observe 18 feedback timing correction")]
        public static void ObserveFeedbackTiming()=>StartJudgmentFeedback(true);
        static void StartJudgmentFeedback(bool timingOnly)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing judgment feedback.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/18-feedback-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel18ObserveFeedback",true);SessionState.SetBool("GlitterPixel18FeedbackTimingOnly",timingOnly);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 18 stage progress")]
        public static void ObserveStageProgress()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing stage progress.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/18-progress-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel18ObserveProgress",true);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 18 feedback interfaces")]
        public static void ObserveFeedbackInterfaces()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing feedback interfaces.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/18-interface-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel18ObserveInterfaces",true);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 19 completion Gem")]
        public static void ObserveCompletionGem()=>StartCompletionSequence("gem");
        [MenuItem("Glitter Pixel/Observe 19 completion Yarn")]
        public static void ObserveCompletionYarn()=>StartCompletionSequence("yarn");
        [MenuItem("Glitter Pixel/Observe 19 completion Shimmer")]
        public static void ObserveCompletionShimmer()=>StartCompletionSequence("shimmer");
        [MenuItem("Glitter Pixel/Observe 19 completion tail")]
        public static void ObserveCompletionTail()=>StartCompletionSequence("tail");
        [MenuItem("Glitter Pixel/Observe 19 completion UI sound")]
        public static void ObserveCompletionUISound()=>StartCompletionUI(true);
        [MenuItem("Glitter Pixel/Observe 19 completion UI silent")]
        public static void ObserveCompletionUISilent()=>StartCompletionUI(false);
        [MenuItem("Glitter Pixel/Observe 19 completion UI cancel")]
        public static void ObserveCompletionUICancel()=>StartCompletionUI(false,true);
        [MenuItem("Glitter Pixel/Observe 19 replay Gem")]
        public static void ObserveReplayGem()=>StartReplayPreview("gem");
        [MenuItem("Glitter Pixel/Observe 19 replay Yarn")]
        public static void ObserveReplayYarn()=>StartReplayPreview("yarn");
        [MenuItem("Glitter Pixel/Observe 19 replay Shimmer")]
        public static void ObserveReplayShimmer()=>StartReplayPreview("shimmer");
        [MenuItem("Glitter Pixel/Observe 19 coins collect")]
        public static void ObserveCompletionCoinCollect()=>StartCompletionCoinPreview("collect");
        [MenuItem("Glitter Pixel/Observe 19 coins cancel")]
        public static void ObserveCompletionCoinCancel()=>StartCompletionCoinPreview("cancel");
        [MenuItem("Glitter Pixel/Observe 19 artwork natural")]
        public static void ObserveArtworkNatural()=>StartArtworkPreview("natural");
        [MenuItem("Glitter Pixel/Observe 19 artwork legacy")]
        public static void ObserveArtworkLegacy()=>StartArtworkPreview("legacy");
        [MenuItem("Glitter Pixel/Observe 19 artwork actions")]
        public static void ObserveArtworkActions()=>StartActionPreview("normal");
        [MenuItem("Glitter Pixel/Observe 19 artwork action cancel")]
        public static void ObserveArtworkActionCancel()=>StartActionPreview("cancel");
        [MenuItem("Glitter Pixel/Observe 19 artwork action IO failure")]
        public static void ObserveArtworkActionFailure()=>StartActionPreview("io-failure");
        [MenuItem("Glitter Pixel/Observe 19 continue next")]
        public static void ObserveCompletionNext()=>StartContinuePreview("next");
        [MenuItem("Glitter Pixel/Observe 19 continue home")]
        public static void ObserveCompletionHome()=>StartContinuePreview("home");
        [MenuItem("Glitter Pixel/Observe 19 continue wait cancel")]
        public static void ObserveCompletionWaitCancel()=>StartContinuePreview("wait-cancel");
        [MenuItem("Glitter Pixel/Observe 20 Home Gem")]
        public static void ObserveHomeGem()=>StartHomePreview("gem");
        [MenuItem("Glitter Pixel/Observe 20 Home Yarn")]
        public static void ObserveHomeYarn()=>StartHomePreview("yarn");
        [MenuItem("Glitter Pixel/Observe 20 Home Shimmer")]
        public static void ObserveHomeShimmer()=>StartHomePreview("shimmer");
        [MenuItem("Glitter Pixel/Observe 20 Home zero")]
        public static void ObserveHomeZero()=>StartHomePreview("zero");
        [MenuItem("Glitter Pixel/Observe 20 Home hard")]
        public static void ObserveHomeHard()=>StartHomePreview("hard");
        static void StartHomePreview(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing Home.");string original=mode=="zero"?JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json")).savePath:GlitterPlayer.SavePath;string folder=Path.GetFullPath("work/glitter-pixel/verification/20-home-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(original,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel20ObserveHome",mode);if(mode=="hard")SessionState.SetInt("GlitterPixel18PreviewGroup",2);EditorApplication.isPlaying=true;
        }
        [MenuItem("Glitter Pixel/Observe 19 integrated completion")]
        public static void ObserveIntegratedCompletion()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing the integrated completion flow.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/18-progress-runtime.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-integrated-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel19ObserveIntegrated",true);EditorApplication.isPlaying=true;
        }
        static void StartContinuePreview(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing completion navigation.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-continue-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveContinue",mode);EditorApplication.isPlaying=true;
        }
        static void StartActionPreview(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing artwork actions.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-artwork-natural.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-actions-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveActions",mode);EditorApplication.isPlaying=true;
        }
        static void StartArtworkPreview(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing artwork persistence.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText(mode=="natural"?"work/glitter-pixel/verification/18-progress-runtime.json":"work/glitter-pixel/verification/19-sequence-yarn.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-artwork-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveArtwork",mode);EditorApplication.isPlaying=true;
        }
        static void StartCompletionCoinPreview(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing coin collection.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-sequence-yarn.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-coins-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveCoins",mode);EditorApplication.isPlaying=true;
        }
        static void StartReplayPreview(string skin)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing independent replay.");var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-sequence-yarn.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-replay-profile-"+skin+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveReplay",skin);EditorApplication.isPlaying=true;
        }
        static void StartCompletionUI(bool sound,bool cancel=false)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing completion UI.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/19-sequence-yarn.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-ui-profile-"+(cancel?"cancel":sound?"sound":"silent")+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetInt("GlitterPixel19ObserveUI",cancel?3:sound?1:2);EditorApplication.isPlaying=true;
        }
        static void StartCompletionSequence(string skin)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing a completion sequence.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/18-progress-runtime.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/19-sequence-profile-"+skin+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel19ObserveSequence",skin);EditorApplication.isPlaying=true;
        }
        static void StartHard(string mode,int group)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before previewing a hard-level card.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/18-hard-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetInt("GlitterPixel18PreviewGroup",group);SessionState.SetString("GlitterPixel18ObserveHard",mode);EditorApplication.isPlaying=true;
        }
        static void StartFirstLifecycle(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing first-tutorial lifecycle.");
            string folder=Path.GetFullPath("work/glitter-pixel/verification/17-first-life-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");
            if(mode=="saved")File.Copy("work/glitter-pixel/verification/17-first-saved-input.json",path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel17ObserveFirstLifecycle",mode);EditorApplication.isPlaying=true;
        }
        static void StartStyle(string mode)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing a style guide.");
            string source=mode=="reading"?JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json")).savePath:SessionState.GetString("GlitterPixel17StyleCheckpoint","");
            string folder=Path.GetFullPath("work/glitter-pixel/verification/17-style-profile-"+mode+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel17ObserveStyle",mode);EditorApplication.isPlaying=true;
        }
        static void StartTool(string id)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before observing an isolated tool lesson.");
            var source=JsonUtility.FromJson<RecordedProfile>(File.ReadAllText("work/glitter-pixel/verification/17-zoom-reading.json"));string folder=Path.GetFullPath("work/glitter-pixel/verification/17-tool-profile-"+id+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
            Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source.savePath,path);SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetString("GlitterPixel17ObserveTool",id);EditorApplication.isPlaying=true;
        }
        static void StartZoom(string source,bool buttonPath)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before opening an isolated zoom tutorial.");
            string folder=Path.GetFullPath("work/glitter-pixel/verification/17-zoom-profile-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));Directory.CreateDirectory(folder);string path=Path.Combine(folder,"player.json");File.Copy(source,path);
            SessionState.SetString("GlitterPixel17PreviewSave",path);SessionState.SetBool("GlitterPixel17ObserveZoom",true);SessionState.SetBool("GlitterPixel17ZoomButtonPath",buttonPath);EditorApplication.isPlaying=true;
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel17ObserveFirst",false))
            {
                SessionState.SetBool("GlitterPixel17ObserveFirst",false);
                EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginFirstTutorial(app);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel17ObserveZoom",false))
            {
                SessionState.SetBool("GlitterPixel17ObserveZoom",false);bool buttonPath=SessionState.GetBool("GlitterPixel17ZoomButtonPath",false);
                EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginZoomTutorial(app,buttonPath);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel17ObserveTool","").Length>0)
            {
                string id=SessionState.GetString("GlitterPixel17ObserveTool","");SessionState.EraseString("GlitterPixel17ObserveTool");
                EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginToolTutorial(app,id);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel17ObserveStyle","").Length>0)
            {
                string mode=SessionState.GetString("GlitterPixel17ObserveStyle","");SessionState.EraseString("GlitterPixel17ObserveStyle");
                EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginStyleGuide(app,mode);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel17ObserveIdle",false))
            {
                SessionState.EraseBool("GlitterPixel17ObserveIdle");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginIdleGuide(app);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel17ObserveFirstLifecycle","").Length>0)
            {
                string mode=SessionState.GetString("GlitterPixel17ObserveFirstLifecycle","");SessionState.EraseString("GlitterPixel17ObserveFirstLifecycle");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginFirstLifecycle(app,mode);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel18ObserveHard","").Length>0)
            {
                string mode=SessionState.GetString("GlitterPixel18ObserveHard","");SessionState.EraseString("GlitterPixel18ObserveHard");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginHardIntro(app,mode);};
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel18ObserveJudgment",false))
            {SessionState.EraseBool("GlitterPixel18ObserveJudgment");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginJudgment(app);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel18ObserveFeedback",false))
            {SessionState.EraseBool("GlitterPixel18ObserveFeedback");bool timingOnly=SessionState.GetBool("GlitterPixel18FeedbackTimingOnly",false);SessionState.EraseBool("GlitterPixel18FeedbackTimingOnly");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginFeedback(app,timingOnly);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel18ObserveProgress",false))
            {SessionState.EraseBool("GlitterPixel18ObserveProgress");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginProgress(app);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel18ObserveInterfaces",false))
            {SessionState.EraseBool("GlitterPixel18ObserveInterfaces");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginFeedbackInterfaces(app);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveSequence","").Length>0)
            {string skin=SessionState.GetString("GlitterPixel19ObserveSequence","");SessionState.EraseString("GlitterPixel19ObserveSequence");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();var observer=app.gameObject.AddComponent<GlitterFillObservation>();if(skin=="tail")observer.BeginCompletionTail(app);else observer.BeginCompletionSequence(app,skin);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetInt("GlitterPixel19ObserveUI",0)>0)
            {int mode=SessionState.GetInt("GlitterPixel19ObserveUI",0);SessionState.EraseInt("GlitterPixel19ObserveUI");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginCompletionUI(app,mode==1,mode==3);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveReplay","").Length>0)
            {string skin=SessionState.GetString("GlitterPixel19ObserveReplay","");SessionState.EraseString("GlitterPixel19ObserveReplay");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginReplay(app,skin);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveCoins","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel19ObserveCoins","");SessionState.EraseString("GlitterPixel19ObserveCoins");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginCompletionCoins(app,mode);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveArtwork","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel19ObserveArtwork","");SessionState.EraseString("GlitterPixel19ObserveArtwork");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginArtwork(app,mode);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveActions","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel19ObserveActions","");SessionState.EraseString("GlitterPixel19ObserveActions");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginArtworkActions(app,mode);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel19ObserveContinue","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel19ObserveContinue","");SessionState.EraseString("GlitterPixel19ObserveContinue");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginCompletionNavigation(app,mode);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("GlitterPixel19ObserveIntegrated",false))
            {SessionState.EraseBool("GlitterPixel19ObserveIntegrated");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginCompletionIntegration(app);};}
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetString("GlitterPixel20ObserveHome","").Length>0)
            {string mode=SessionState.GetString("GlitterPixel20ObserveHome","");SessionState.EraseString("GlitterPixel20ObserveHome");EditorApplication.delayCall+=()=>{var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();app.gameObject.AddComponent<GlitterFillObservation>().BeginHome(app,mode);};}
            if(state==PlayModeStateChange.EnteredEditMode){SessionState.EraseString("GlitterPixel17PreviewSave");SessionState.EraseBool("GlitterPixel17ObserveFirst");SessionState.EraseBool("GlitterPixel17ObserveZoom");SessionState.EraseBool("GlitterPixel17ZoomButtonPath");SessionState.EraseString("GlitterPixel17ObserveTool");SessionState.EraseString("GlitterPixel17ObserveStyle");SessionState.EraseBool("GlitterPixel17ObserveIdle");SessionState.EraseString("GlitterPixel17ObserveFirstLifecycle");SessionState.EraseInt("GlitterPixel18PreviewGroup");SessionState.EraseString("GlitterPixel18ObserveHard");SessionState.EraseBool("GlitterPixel18ObserveJudgment");SessionState.EraseBool("GlitterPixel18ObserveFeedback");}
        }
    }
}
