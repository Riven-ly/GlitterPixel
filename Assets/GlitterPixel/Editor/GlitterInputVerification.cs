using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace GlitterPixel.Editor
{
    public static class GlitterInputVerification
    {
        const string Root="work/glitter-pixel/verification/";
        [MenuItem("Glitter Pixel/Verification/05 Align static input region")]
        public static void Align()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before modifying static UI.");
            var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();Fix(app.gameObject);
            var prefab=UnityEditor.PrefabUtility.LoadPrefabContents("Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab");
            try{Fix(prefab);PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/GlitterPixel/Prefabs/GlitterPixelUI.prefab");}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 05] Static hit region aligned with original board canvas.");
        }
        static void Fix(GameObject root)
        {
            var app=root.GetComponent<GlitterApp>();var mask=app.board.viewport.parent.gameObject;
            foreach(var input in root.GetComponentsInChildren<GlitterBoardInput>(true))
                if(input.gameObject!=mask)UnityEngine.Object.DestroyImmediate(input);
            var image=app.board.viewport.GetComponent<Image>();if(image!=null)image.raycastTarget=false;
            var hit=mask.GetComponent<Image>();if(hit==null)hit=mask.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            var listener=mask.GetComponent<GlitterBoardInput>();if(listener==null)listener=mask.AddComponent<GlitterBoardInput>();listener.app=app;
        }
        [Serializable] class Reference {public float rubberDistance;public Vector2 reboundMiddle,reboundEnd;}
        [Serializable] class Sample {public float time;public Vector2 pan;public bool rebounding;}
        [Serializable] class Result
        {
            public bool referenceMathEqual,elasticBeyondBoundary,settledAtBoundary,mouseDragDidNotFill,pinchAnchorPreserved;
            public string scope="05 camera math and actual Play-mode rebound; physical Android touch integration not claimed";
            public List<Sample> samples=new List<Sample>();
            public string[] poseFiles;
        }
        [MenuItem("Glitter Pixel/Verification/05 Original input math and rebound")]
        public static void Verify()
        {
            if(!EditorApplication.isPlaying)throw new InvalidOperationException("Enter Play mode for the camera trajectory.");
            var reference=JsonUtility.FromJson<Reference>(File.ReadAllText(Root+"05-original-math.json"));
            if(Mathf.Abs(GlitterCameraMath.RubberDistance(8,5)-reference.rubberDistance)>.00001f||
               Vector2.Distance(GlitterCameraMath.Rebound(new Vector2(12,-9),new Vector2(2,3),.06f),reference.reboundMiddle)>.00001f||
               Vector2.Distance(GlitterCameraMath.Rebound(new Vector2(12,-9),new Vector2(2,3),.12f),reference.reboundEnd)>.00001f)
                throw new InvalidDataException("Camera math differs from original GDScript.");
            var app=UnityEngine.Object.FindObjectOfType<GlitterApp>();var board=app.board;
            if(!app.gamePage.activeInHierarchy||app.Modal||app.Completing||app.GesturesBlocked)
                throw new InvalidOperationException("05 requires a visible, interactive gameplay page. Existing progress is preserved; use the authored ContinueLevel button first.");
            float savedZoom=board.Zoom;Vector2 savedPan=board.Pan;bool guide=app.guidePanel.activeSelf;app.guidePanel.SetActive(false);
            board.CancelMove();board.Zoom=1;board.Pan=Vector2.zero;board.ApplyTransform();
            var offset=new Vector2(30,10);var focal=RectTransformUtility.WorldToScreenPoint(null,board.viewport.TransformPoint(new Vector3(offset.x,-offset.y,0)));
            var before=board.Pan+offset/board.CellSize;board.BeginPan();board.Pinch(1.2f,focal,Vector2.zero);var after=board.Pan+offset/board.CellSize;
            bool anchored=Vector2.Distance(before,after)<.0001f;board.EndPan();
            board.Zoom=1.8f;Vector4 bounds=board.PanBounds(board.Zoom);board.Pan=new Vector2(bounds.z,bounds.w);board.ApplyTransform();
            int colored=app.State.Count;var listener=board.viewport.parent.GetComponent<GlitterBoardInput>();
            var pointer=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=new Vector2(Screen.width*.5f,Screen.height*.5f)};
            listener.OnPointerDown(pointer);pointer.position+=new Vector2(-120,90)*app.CanvasScale;listener.OnDrag(pointer);
            var target=board.ClampPan(board.Pan,board.Zoom);var overshoot=board.Pan;listener.OnPointerUp(pointer);
            var result=new Result{referenceMathEqual=true,elasticBeyondBoundary=board.Pan.x>target.x&&board.Pan.y>target.y,mouseDragDidNotFill=colored==app.State.Count,pinchAnchorPreserved=anchored};
            float started=Time.unscaledTime;
            EditorApplication.CallbackFunction tick=null;
            tick=()=>
            {
                float elapsed=Time.unscaledTime-started;result.samples.Add(new Sample{time=elapsed,pan=board.Pan,rebounding=board.Rebounding});
                if(elapsed<.15f)return;
                result.settledAtBoundary=Vector2.Distance(board.Pan,target)<.0001f&&!board.Rebounding;EditorApplication.update-=tick;
                CapturePoses(app,board,result,overshoot,target,savedZoom,savedPan,guide);
            };
            EditorApplication.update+=tick;
        }
        static void CapturePoses(GlitterApp app,GlitterBoardView board,Result result,Vector2 start,Vector2 end,float savedZoom,Vector2 savedPan,bool guide)
        {
            // Readback may stall the Editor longer than the 0.12s animation.
            // Record its live trajectory first, then capture the exact source-matched poses separately.
            string directory=Root+"05-poses-"+DateTime.UtcNow.ToString("HHmmssfff");Directory.CreateDirectory(directory);
            var poses=new[]{start,GlitterCameraMath.Rebound(start,end,.06f),end};string[] names={"start","middle","end"};
            result.poseFiles=new string[3];int stage=0;bool requested=false;float posedAt=Time.unscaledTime;
            board.BeginPan();board.Pan=poses[0];board.ApplyTransform();
            EditorApplication.CallbackFunction capture=null;
            capture=()=>
            {
                string path=directory+"/"+names[stage]+".png";
                if(!requested)
                {
                    if(Time.unscaledTime-posedAt<.05f)return;
                    ScreenCapture.CaptureScreenshot(path);requested=true;return;
                }
                if(!File.Exists(path)||new FileInfo(path).Length==0)return;
                result.poseFiles[stage]=path;stage++;
                if(stage<poses.Length){board.Pan=poses[stage];board.ApplyTransform();posedAt=Time.unscaledTime;requested=false;return;}
                File.WriteAllText(Root+"05-input-result.json",JsonUtility.ToJson(result,true));EditorApplication.update-=capture;
                board.EndPan();board.MoveTo(savedZoom,savedPan,.001f,false,()=>app.guidePanel.SetActive(guide));
                Debug.Log("[GlitterPixel 05] Original math, live rebound trace and three fixed-view poses recorded.");
            };
            EditorApplication.update+=capture;
        }
    }
}
