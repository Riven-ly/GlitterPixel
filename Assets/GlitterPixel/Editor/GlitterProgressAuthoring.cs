using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 18 stage progress")]
        public static void ApplyProgress()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindProgress(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindProgress(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 18.5] Static stage progress and ribbon geometry saved.");
        }
        static Image ProgressImage(Transform parent,string name,string file)
        {
            var rect=Child(parent,name,0,0,1,1);rect.pivot=new Vector2(0,1);var image=rect.GetComponent<Image>();if(image==null)image=rect.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/gameplay/progress/"+file+".png");image.raycastTarget=false;image.maskable=false;image.type=Image.Type.Simple;image.preserveAspect=false;image.color=Color.white;return image;
        }
        public static void BindProgress(GlitterApp app)
        {
            var root=(RectTransform)app.progressFill.transform.parent;root.anchorMin=root.anchorMax=new Vector2(0,1);root.pivot=new Vector2(0,1);root.anchoredPosition=new Vector2(222,0);root.sizeDelta=new Vector2(276,102);
            var view=root.GetComponent<GlitterStageProgress>();if(view==null)view=root.gameObject.AddComponent<GlitterStageProgress>();app.progressView=view;view.app=app;
            view.track=ProgressImage(root,"Track","track");view.fill=app.progressFill=ProgressImage(root,"Fill","fill");view.fill.type=Image.Type.Filled;view.fill.fillMethod=Image.FillMethod.Horizontal;view.fill.fillOrigin=0;
            view.nodes=new Image[3];view.dividers=new Image[3];view.locked=new Sprite[3];view.reached=new Sprite[3];view.feedback=new Sprite[3];
            for(int i=0;i<3;i++)
            {
                string prefix="milestone_"+(i+1);view.nodes[i]=ProgressImage(root,"Milestone"+(i+1),prefix+"_locked");view.dividers[i]=ProgressImage(root,"Divider"+i,"divider");view.locked[i]=view.nodes[i].sprite;view.reached[i]=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/gameplay/progress/"+prefix+"_reached.png");view.feedback[i]=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/gameplay/progress/"+prefix+"_feedback.png");
            }
            app.milestoneImages=view.nodes;view.feedbackImage=ProgressImage(root,"MilestoneFeedback","milestone_1_feedback");view.feedbackImage.gameObject.SetActive(false);view.caption=app.progressLabel;var caption=view.caption;caption.alignment=TextAnchor.UpperCenter;caption.raycastTarget=false;caption.horizontalOverflow=HorizontalWrapMode.Overflow;caption.verticalOverflow=VerticalWrapMode.Overflow;caption.color=Color.white;caption.rectTransform.anchorMin=caption.rectTransform.anchorMax=new Vector2(0,1);caption.rectTransform.pivot=new Vector2(0,1);
            var outline=caption.GetComponent<GlitterTextOutline>();if(outline==null)outline=caption.gameObject.AddComponent<GlitterTextOutline>();outline.stroke=new Color32(100,91,144,255);outline.radius=4;
            var flight=Child(app.effects.transform.parent,"ProgressRibbonFlight",0,0,720,1280);flight.anchorMin=Vector2.zero;flight.anchorMax=Vector2.one;flight.offsetMin=flight.offsetMax=Vector2.zero;var ribbons=flight.GetComponent<GlitterProgressRibbons>();if(ribbons==null)ribbons=flight.gameObject.AddComponent<GlitterProgressRibbons>();ribbons.app=app;ribbons.raycastTarget=false;ribbons.maskable=false;app.progressRibbons=ribbons;
            if(flight.GetComponent<CanvasRenderer>()==null)flight.gameObject.AddComponent<CanvasRenderer>();
            var catalog=JsonUtility.FromJson<GlitterRibbonParticleCatalog>(Resources.Load<TextAsset>("Effects/ProgressParticles").text);ribbons.effects=new GlitterRibbonEffectSlot[36];
            GlitterRibbonParticleGraphic[] Emitters(Transform parent,string name,string id)
            {
                var group=Child(parent,name,0,0,720,1280);group.anchorMin=Vector2.zero;group.anchorMax=Vector2.one;group.offsetMin=group.offsetMax=Vector2.zero;var presets=catalog.effects.First(e=>e.id==id).emitters;var result=new GlitterRibbonParticleGraphic[presets.Length];
                for(int i=0;i<presets.Length;i++)
                {
                    var rect=Child(group,"Emitter"+i,0,0,720,1280);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;if(rect.GetComponent<CanvasRenderer>()==null)rect.gameObject.AddComponent<CanvasRenderer>();var emitter=rect.GetComponent<GlitterRibbonParticleGraphic>();if(emitter==null)emitter=rect.gameObject.AddComponent<GlitterRibbonParticleGraphic>();emitter.app=app;emitter.preset=presets[i];emitter.particleTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+presets[i].texture+".png");emitter.raycastTarget=false;emitter.maskable=false;emitter.material=presets[i].blendMode==1?AssetDatabase.LoadAssetAtPath<Material>(Base+"Materials/ParticlesAdditive.mat"):null;result[i]=emitter;
                }
                return result;
            }
            for(int i=0;i<ribbons.effects.Length;i++)
            {var slot=Child(flight,"EffectSlot"+i.ToString("00"),0,0,720,1280);slot.anchorMin=Vector2.zero;slot.anchorMax=Vector2.one;slot.offsetMin=slot.offsetMax=Vector2.zero;ribbons.effects[i]=new GlitterRibbonEffectSlot{flight=Emitters(slot,"Flight","effect_jdt_tuowei"),arrival=Emitters(slot,"Arrival","effect_jdt_tuowei2")};}
            view.SetProgress(0,false);EditorUtility.SetDirty(app);EditorUtility.SetDirty(view);EditorUtility.SetDirty(ribbons);
        }
    }
}
