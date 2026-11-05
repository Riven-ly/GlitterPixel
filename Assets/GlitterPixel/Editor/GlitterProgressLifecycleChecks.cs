using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    [InitializeOnLoad]
    public static class GlitterProgressLifecycleChecks
    {
        const string SessionPrefix="GlitterPixel.ProgressLifecycleChecks.";
        const string SetupKey=SessionPrefix+"SceneSetup",PhaseKey=SessionPrefix+"Phase",ResultKey=SessionPrefix+"Result";
        static readonly MethodInfo ClearFlights=typeof(GlitterApp).GetMethod("ClearProgressFlights",BindingFlags.Instance|BindingFlags.NonPublic);
        [Serializable] sealed class SavedScene {public string path;public bool isLoaded,isActive;}
        [Serializable] sealed class SavedSetup {public SavedScene[] scenes;public string playModeStartScene;public bool paused;}
        [Serializable] sealed class CheckResult {public bool passed;public string message;}

        static GlitterProgressLifecycleChecks()
        {
            EditorApplication.playModeStateChanged+=OnPlayModeChanged;
            EditorApplication.delayCall+=ResumeAfterReload;
        }

        [MenuItem("Glitter Pixel/Verification/Progress lifecycle from Edit mode (isolated)")]
        public static void RunIsolated()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)
                throw new InvalidOperationException("Start the isolated lifecycle check from stable Edit mode.");
            if(SessionState.GetString(SetupKey,"").Length>0)
                throw new InvalidOperationException("An isolated lifecycle check is already restoring its scene setup.");
            for(int i=0;i<SceneManager.sceneCount;i++)
                if(SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("The isolated lifecycle check requires every loaded scene to be clean. No scenes were saved or closed.");
            var scenes=EditorSceneManager.GetSceneManagerSetup();
            var saved=new SavedSetup{scenes=new SavedScene[scenes.Length],playModeStartScene=AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),paused=EditorApplication.isPaused};
            for(int i=0;i<scenes.Length;i++)
            {
                // A clean untitled scene still has no asset from which its contents can be restored.
                if(string.IsNullOrEmpty(scenes[i].path))throw new InvalidOperationException("The isolated lifecycle check cannot restore an untitled scene without saving it. No scenes were saved or closed.");
                saved.scenes[i]=new SavedScene{path=scenes[i].path,isLoaded=scenes[i].isLoaded,isActive=scenes[i].isActive};
            }
            SessionState.SetString(SetupKey,JsonUtility.ToJson(saved));SessionState.SetString(PhaseKey,"waiting-for-play");SessionState.EraseString(ResultKey);
            try
            {
                // Respect a configured startup scene after the check, but never run it for this check.
                EditorSceneManager.playModeStartScene=null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                EditorApplication.isPaused=false;EditorApplication.isPlaying=true;
            }
            catch(Exception error)
            {
                SessionState.SetString(ResultKey,JsonUtility.ToJson(new CheckResult{passed=false,message=error.ToString()}));
                RestoreSceneSetup();throw;
            }
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if(SessionState.GetString(SetupKey,"").Length==0)return;
            if(state==PlayModeStateChange.EnteredPlayMode)EditorApplication.delayCall+=VerifyIsolatedSession;
            else if(state==PlayModeStateChange.EnteredEditMode)RestoreSceneSetup();
        }

        static void ResumeAfterReload()
        {
            if(SessionState.GetString(SetupKey,"").Length==0)return;
            if(EditorApplication.isPlaying)EditorApplication.delayCall+=VerifyIsolatedSession;
            else if(!EditorApplication.isPlayingOrWillChangePlaymode)RestoreSceneSetup();
        }

        static void VerifyIsolatedSession()
        {
            if(!EditorApplication.isPlaying||SessionState.GetString(SetupKey,"").Length==0||SessionState.GetString(PhaseKey,"")!="waiting-for-play")return;
            SessionState.SetString(PhaseKey,"verifying");
            try{SessionState.SetString(ResultKey,JsonUtility.ToJson(new CheckResult{passed=true,message=Verify()}));}
            catch(Exception error){SessionState.SetString(ResultKey,JsonUtility.ToJson(new CheckResult{passed=false,message=error.ToString()}));}
            finally{SessionState.SetString(PhaseKey,"returning-to-edit");EditorApplication.isPlaying=false;}
        }

        static void RestoreSceneSetup()
        {
            string setupJson=SessionState.GetString(SetupKey,"");if(setupJson.Length==0||EditorApplication.isPlayingOrWillChangePlaymode)return;
            var resultJson=SessionState.GetString(ResultKey,"");var result=resultJson.Length>0?JsonUtility.FromJson<CheckResult>(resultJson):new CheckResult{passed=false,message="The isolated check ended before verification completed."};
            SavedSetup saved=null;
            try
            {
                SessionState.SetString(PhaseKey,"restoring");saved=JsonUtility.FromJson<SavedSetup>(setupJson);
                var scenes=new SceneSetup[saved.scenes.Length];
                for(int i=0;i<scenes.Length;i++){var scene=saved.scenes[i];scenes[i]=new SceneSetup{path=scene.path,isLoaded=scene.isLoaded,isActive=scene.isActive};}
                EditorSceneManager.RestoreSceneManagerSetup(scenes);
            }
            catch(Exception error){result.passed=false;result.message+="\nScene restoration failed: "+error;}
            finally
            {
                if(saved!=null){EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(saved.playModeStartScene)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(saved.playModeStartScene);EditorApplication.isPaused=saved.paused;}
                SessionState.EraseString(SetupKey);SessionState.EraseString(PhaseKey);SessionState.EraseString(ResultKey);
            }
            if(result.passed)Debug.Log("[GlitterPixel] Isolated progress lifecycle PASSED; original scene setup restored. "+result.message);
            else Debug.LogError("[GlitterPixel] Isolated progress lifecycle FAILED. "+result.message);
        }

        [MenuItem("Glitter Pixel/Verification/Progress lifecycle (isolated)")]
        public static void Run()=>Debug.Log(Verify());

        // Synchronous, temporary UI only: the inactive app never starts or loads a player profile.
        public static string Verify()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play mode to exercise the runtime dimension-change callbacks.");
            GameObject appRoot=null,canvasRoot=null;RectTransform stageRoot=null;
            var errors=new List<string>();
            void Capture(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error||type==LogType.Assert)errors.Add(message);}
            Application.logMessageReceived+=Capture;
            try
            {
                appRoot=new GameObject("ProgressLifecycleChecks App"){hideFlags=HideFlags.HideAndDontSave};appRoot.SetActive(false);
                var app=appRoot.AddComponent<GlitterApp>();app.enabled=false;
                stageRoot=Rect("ProgressLifecycleChecks Stage",null);
                var view=stageRoot.gameObject.AddComponent<GlitterStageProgress>();
                var ribbonRoot=Rect("Ribbons",stageRoot);ribbonRoot.anchorMin=Vector2.zero;ribbonRoot.anchorMax=Vector2.one;
                var ribbons=ribbonRoot.gameObject.AddComponent<GlitterProgressRibbons>();

                // These callbacks also happen before serialized references have been assigned.
                view.SetProgress(.4f,false);view.SettleFlights();view.MilestoneScreen(0);ribbons.Clear();Resize(stageRoot);
                ClearFlights.Invoke(app,null);
                app.progressView=view;app.progressRibbons=ribbons;view.app=app;ribbons.app=app;
                view.Render();Resize(stageRoot);ClearFlights.Invoke(app,null);

                canvasRoot=new GameObject("ProgressLifecycleChecks Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)){hideFlags=HideFlags.HideAndDontSave};
                app.canvas=canvasRoot.GetComponent<Canvas>();app.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                stageRoot.SetParent(canvasRoot.transform,false);
                // A canvas can exist before the rest of the progress view has been bound.
                view.Render();Resize(stageRoot);
                view.track=Image("Track",stageRoot);view.fill=Image("Fill",stageRoot);view.feedbackImage=Image("Feedback",stageRoot);
                view.nodes=new Image[3];view.dividers=new Image[3];view.locked=new Sprite[3];view.reached=new Sprite[3];view.feedback=new Sprite[3];
                for(int i=0;i<3;i++){view.nodes[i]=Image("Node "+i,stageRoot);view.dividers[i]=Image("Divider "+i,stageRoot);}
                view.caption=Rect("Caption",stageRoot).gameObject.AddComponent<Text>();view.caption.gameObject.AddComponent<GlitterTextOutline>();
                // Include partially torn-down effect slots as well as an entirely unbound effects array.
                ribbons.effects=new[]{null,new GlitterRibbonEffectSlot{flight=new GlitterRibbonParticleGraphic[]{null}}};
                view.SetProgress(0,false);view.MilestoneReached+=view.Defer;view.SetProgress(.4f,true,.1f);view.Tick(.1f);
                Require(view.DeferredMask==1&&view.LitMask==0,"Milestone was not deferred before resize.");
                app.Ribbons.Add(new GlitterRibbon());Resize(stageRoot);
                Require(app.Ribbons.Count==0&&view.DeferredMask==0&&view.LitMask==1,"Resize did not settle the deferred milestone.");
                Require(Mathf.Abs(view.Displayed-.4f)<.0001f,"Resize changed the fill progress.");

                // Render changes the parent's size again, reentering the dimension callback.
                ribbons.enabled=false;Resize(stageRoot);ribbons.enabled=true;app.Ribbons.Add(new GlitterRibbon());view.Render();
                Require(app.Ribbons.Count==0,"Render did not exercise the nested ribbon resize callback.");
                app.canvas.scaleFactor=2;canvasRoot.GetComponent<CanvasScaler>().enabled=false;
                app.canvas.enabled=false;Resize(stageRoot);view.SettleFlights();view.Render();
                canvasRoot.SetActive(false);view.SettleFlights();view.MilestoneScreen(0);
                canvasRoot.SetActive(true);app.canvas.enabled=true;view.Render();
                Require(view.caption.text=="40%","Progress did not render correctly after reactivation.");

                stageRoot.SetParent(null,false);view.SettleFlights();view.MilestoneScreen(0);
                UnityEngine.Object.DestroyImmediate(canvasRoot);view.SetProgress(.65f,false);ClearFlights.Invoke(app,null);
                Require(Mathf.Abs(view.Displayed-.65f)<.0001f,"State updates stopped after canvas destruction.");
                UnityEngine.Object.DestroyImmediate(appRoot);ribbons.Clear();view.SettleFlights();Resize(stageRoot);
            }
            finally
            {
                try
                {
                    DestroyTemporary(stageRoot!=null?stageRoot.gameObject:null,errors);
                    DestroyTemporary(canvasRoot,errors);
                    DestroyTemporary(appRoot,errors);
                }
                finally{Application.logMessageReceived-=Capture;}
            }
            Require(errors.Count==0,"UI lifecycle logged errors: "+string.Join(" | ",errors));
            return "[GlitterPixel] Progress lifecycle checks passed: unbound references, nested resize, CanvasScaler/Canvas disable, reactivation, detached hierarchy and destroyed owners. No profile I/O.";
        }
        static void DestroyTemporary(GameObject root,List<string> errors)
        {if(root!=null)try{UnityEngine.Object.DestroyImmediate(root);}catch(Exception error){errors.Add("Temporary UI cleanup failed: "+error);}}
        static RectTransform Rect(string name,Transform parent)
        {
            var root=new GameObject(name,typeof(RectTransform)){hideFlags=HideFlags.HideAndDontSave};
            var rect=(RectTransform)root.transform;if(parent!=null)rect.SetParent(parent,false);return rect;
        }
        static Image Image(string name,Transform parent)=>Rect(name,parent).gameObject.AddComponent<Image>();
        static void Resize(RectTransform rect)=>rect.sizeDelta+=Vector2.one;
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }
}
