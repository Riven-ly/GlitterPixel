using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static class GlitterToolAuthoring
    {
        const string Base="Assets/GlitterPixel/";
        [MenuItem("Glitter Pixel/Apply 12 Bomb presentation")]
        public static void Apply()
        {
            string path=Base+"Prefabs/GlitterPixelUI.prefab";var root=PrefabUtility.LoadPrefabContents(path);BindDefaults(root.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(root,path);PrefabUtility.UnloadPrefabContents(root);
            BindDefaults(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            Debug.Log("[GlitterPixel 12] Original Bomb impact prefab, tool audio and board-canvas clipping saved.");
        }
        [MenuItem("Glitter Pixel/Apply 13 Magic presentation")]
        public static void ApplyMagic()=>Apply();
        static RectTransform Rect(Transform parent,string name,bool full)
        {
            var found=parent.Find(name);if(found!=null)return (RectTransform)found;
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            if(full){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
            else {r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=Vector2.zero;}
            return r;
        }
        static GlitterImpactGroup ImpactPrefab(string name,string effectId)
        {
            string path=Base+"Prefabs/"+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing.GetComponent<GlitterImpactGroup>();
            var catalog=JsonUtility.FromJson<GlitterParticleCatalog>(File.ReadAllText(Base+"Resources/Effects/OriginalParticles.json"));var source=catalog.effects.Single(e=>e.id==effectId);
            var root=new GameObject(name,typeof(RectTransform));var r=(RectTransform)root.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var group=root.AddComponent<GlitterImpactGroup>();var emitters=new List<GlitterParticleGraphic>();
            foreach(var preset in source.emitters)
            {
                var node=Rect(r,preset.name,true);var g=node.gameObject.AddComponent<GlitterParticleGraphic>();g.preset=preset;g.raycastTarget=false;
                g.particleTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+preset.texture+".png");
                if(preset.blendMode==1)g.material=AssetDatabase.LoadAssetAtPath<Material>(Base+"Materials/ParticlesAdditive.mat");emitters.Add(g);
            }
            group.emitters=emitters.ToArray();var saved=PrefabUtility.SaveAsPrefabAsset(root,path);Object.DestroyImmediate(root);return saved.GetComponent<GlitterImpactGroup>();
        }
        public static void BindDefaults(GlitterApp app)
        {
            if(app.toolSource==null){app.toolSource=app.gameObject.AddComponent<AudioSource>();app.toolSource.playOnAwake=false;}
            foreach(var button in app.toolButtons)button.transition=Selectable.Transition.None;
            var mask=Rect(app.effects.transform,"ToolCanvasMask",false);mask.sizeDelta=new Vector2(720,952);
            if(mask.GetComponent<RectMask2D>()==null)mask.gameObject.AddComponent<RectMask2D>();
            var visual=Rect(mask,"OriginalToolEffects",true);var graphic=visual.GetComponent<GlitterToolEffectsGraphic>();if(graphic==null)graphic=visual.gameObject.AddComponent<GlitterToolEffectsGraphic>();graphic.app=app;graphic.raycastTarget=false;
            app.effects.toolClip=mask;app.effects.toolVisual=graphic;app.effects.bombImpactPrefab=ImpactPrefab("BombImpact","effcet_daoju_zd");app.effects.magicImpactPrefab=ImpactPrefab("MagicImpact","effcet_daoju_mfb");
            app.toolEffectIcon.transform.SetParent(mask,false);app.toolEffectIcon.raycastTarget=false;
            var old=app.effects.transform.Find("effcet_daoju_zd");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var magic=mask.Find("effcet_daoju_mfb");if(magic!=null)Object.DestroyImmediate(magic.gameObject);
            EditorUtility.SetDirty(graphic);EditorUtility.SetDirty(app.effects);EditorUtility.SetDirty(app);
        }
        [MenuItem("Glitter Pixel/Observe 12 Bomb use")]
        public static void Observe()
        {
            var app=Object.FindObjectOfType<GlitterApp>();int seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            if(app.Armed!="bomb")app.Bomb();app.gameObject.AddComponent<GlitterFillObservation>().BeginPalette(app,seed,"12");
        }
        [MenuItem("Glitter Pixel/Observe 12 Bomb cancellation")]
        public static void ObserveCancellation()
        {var app=Object.FindObjectOfType<GlitterApp>();app.StartCoroutine(CancelTool(app,"bomb","12"));}
        [MenuItem("Glitter Pixel/Observe 13 Magic use")]
        public static void ObserveMagic()
        {
            var app=Object.FindObjectOfType<GlitterApp>();int seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            if(app.Armed!="magic")app.Magic();app.gameObject.AddComponent<GlitterFillObservation>().BeginPalette(app,seed,"13");
        }
        [MenuItem("Glitter Pixel/Observe 13 Magic cancellation")]
        public static void ObserveMagicCancellation()
        {var app=Object.FindObjectOfType<GlitterApp>();app.StartCoroutine(CancelTool(app,"magic","13"));}
        static IEnumerator CancelTool(GlitterApp app,string id,string systemId)
        {
            int count=app.Player.Count(id),filled=app.State.Count,seed=app.State.Board.Pixels[app.Selected].First(app.State.CanFill);
            if(app.Armed!=id)app.UseTool(id);app.Tap(app.board.ScreenCenter(seed));
            float age=app.ToolAge;app.CancelTool();yield return new WaitForSecondsRealtime(.32f);
            File.WriteAllText("work/glitter-pixel/verification/"+systemId+"-"+id+"-cancel.json",JsonUtility.ToJson(new Cancellation
            {age=age,beforeInventory=count,afterInventory=app.Player.Count(id),beforeFilled=filled,afterFilled=app.State.Count,presentation=app.PresentingTool,soundPlaying=app.toolSource.isPlaying},true));
            Debug.Log("[GlitterPixel "+systemId+"] Tool cancellation observation recorded.");
        }
        [System.Serializable] sealed class Cancellation
        {public float age;public int beforeInventory,afterInventory,beforeFilled,afterFilled;public string presentation;public bool soundPlaying;}
    }
}
