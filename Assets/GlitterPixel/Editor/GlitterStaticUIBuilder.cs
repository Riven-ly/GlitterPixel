using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterStaticUIBuilder
    {
        const string Base="Assets/GlitterPixel/";
        static Font font;
        static GlitterApp app;
        static Transform root;
        static readonly List<Text> balances=new List<Text>();
        static Color Purple=new Color32(127,53,210,255),Brown=new Color32(145,94,82,255);
        [MenuItem("Glitter Pixel/Build static scene (explicit)")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Leave Play mode before authoring the scene.");
            string path=Base+"Scenes/GlitterPixel.unity";
            if(File.Exists(path))throw new InvalidOperationException("The authored scene already exists. Edit the static scene; this initial builder does not overwrite it.");
            PrepareTextures();
            font=AssetDatabase.LoadAssetAtPath<Font>(Base+"Resources/Original/assets/fonts/XQFont-3.ttf");
            if(font==null)throw new FileNotFoundException("Original XQFont-3.ttf");
            balances.Clear();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,0,-10);
            var cam=camera.GetComponent<Camera>();cam.orthographic=true;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.white;
            var canvasObject=new GameObject("GlitterPixelUI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1280);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            root=canvasObject.transform;app=canvasObject.AddComponent<GlitterApp>();app.canvas=canvas;
            app.board=canvasObject.AddComponent<GlitterBoardView>();app.soundSource=canvasObject.AddComponent<AudioSource>();app.soundSource.playOnAwake=false;
            app.loopSource=canvasObject.AddComponent<AudioSource>();app.loopSource.playOnAwake=false;
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            BuildGameplay();BuildHome();BuildCompletion();BuildGallery();BuildSettings();BuildSkins();BuildPurchase();BuildReward();BuildGuide();BuildUnlock();
            BuildEffects();
            GlitterGemAuthoring.BindDefaults(app);
            GlitterShimmerAuthoring.BindDefaults(app);
            GlitterToolAuthoring.BindDefaults(app);
            GlitterEconomyAuthoring.BindDefaults(app);
            GlitterFloatingAuthoring.BindDefaults(app);
            GlitterPreferencesAuthoring.BindDefaults(app);
            GlitterFeedbackAuthoring.BindHardIntro(app);
            GlitterFeedbackAuthoring.BindJudgment(app);
            GlitterFeedbackAuthoring.BindProgress(app);
            GlitterFeedbackAuthoring.BindCompletionPresentation(app);
            app.coinLabels=balances.ToArray();
            GlitterFeedbackAuthoring.BindHome(app);
            GlitterFeedbackAuthoring.BindCompletionUI(app);
            app.homePage.SetActive(false);app.completionPage.SetActive(false);app.galleryPage.SetActive(false);
            foreach(var p in new[]{app.settingsPanel,app.skinPanel,app.purchasePanel,app.rewardPanel,app.guidePanel,app.unlockPanel})p.SetActive(false);
            app.toolEffectIcon.gameObject.SetActive(false);app.floatingHint.SetActive(false);app.toastLabel.gameObject.SetActive(false);
            Directory.CreateDirectory(Base+"Scenes");Directory.CreateDirectory(Base+"Prefabs");
            PlayerSettings.companyName="LocalReconstruction";PlayerSettings.productName="Glitter Pixel";PlayerSettings.colorSpace=ColorSpace.Gamma;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.defaultScreenWidth=720;PlayerSettings.defaultScreenHeight=1280;
            EditorSceneManager.SaveScene(scene,path);
            PrefabUtility.SaveAsPrefabAsset(canvasObject,Base+"Prefabs/GlitterPixelUI.prefab");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true)};
            AssetDatabase.SaveAssets();Selection.activeGameObject=canvasObject;
            int missing=0;foreach(var component in canvasObject.GetComponentsInChildren<MonoBehaviour>(true))if(component==null)missing++;
            if(missing>0)throw new InvalidDataException("Missing scripts in authored scene: "+missing);
            var missingReferences=new List<string>();var serialized=new SerializedObject(app);var prop=serialized.GetIterator();
            while(prop.NextVisible(true))if(prop.propertyType==SerializedPropertyType.ObjectReference&&prop.objectReferenceValue==null&&prop.name!="m_Script")missingReferences.Add(prop.propertyPath);
            File.WriteAllText("work/glitter-pixel/verification/static-ui-result.json",JsonUtility.ToJson(new StaticResult{scene=path,missingReferences=missingReferences.ToArray(),objects=canvasObject.GetComponentsInChildren<Transform>(true).Length},true));
            Debug.Log("[GlitterPixel 04] Static scene and UI prefab saved. Missing references: "+string.Join(", ",missingReferences));
        }
        [Serializable] class StaticResult {public string scene;public string[] missingReferences;public int objects;}
        static void PrepareTextures()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{Base+"Resources/Original"}))
                {
                    string path=AssetDatabase.GUIDToAssetPath(guid);var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)continue;
                    importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;
                    importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
                    importer.mipmapEnabled=path.Contains("/board/")||path.EndsWith("/img_baoshi.png")||path.EndsWith("/img_baoshi_di.png");
                    importer.filterMode=path.Contains("/campaign/")?FilterMode.Point:importer.mipmapEnabled?FilterMode.Trilinear:FilterMode.Bilinear;
                    importer.wrapMode=TextureWrapMode.Clamp;importer.spritePixelsPerUnit=100;
                    importer.GetSourceTextureWidthAndHeight(out int w,out int h);
                    float border=Mathf.Min(24,w*.2f,h*.2f);importer.spriteBorder=new Vector4(border,border,border,border);importer.SaveAndReimport();
                }
            }
            finally{AssetDatabase.StopAssetEditing();}
        }
        static RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;
            r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);return r;
        }
        static RectTransform Full(string name,Transform parent)
        {
            var r=Rect(name,parent,0,0,720,1280);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        static Sprite Sprite(string path)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/"+path+".png");
            if(sprite==null)throw new FileNotFoundException("Original UI sprite: "+path);return sprite;
        }
        static Image Img(string name,Transform parent,string path,float x,float y,float w,float h,bool sliced=false)
        {
            var r=Rect(name,parent,x,y,w,h);var img=r.gameObject.AddComponent<Image>();img.sprite=Sprite(path);img.raycastTarget=false;
            if(sliced)img.type=Image.Type.Sliced;return img;
        }
        static Image Box(string name,Transform parent,Color color,float x,float y,float w,float h,bool hit=false)
        {
            var r=Rect(name,parent,x,y,w,h);var img=r.gameObject.AddComponent<Image>();img.color=color;img.raycastTarget=hit;return img;
        }
        static Text Label(string name,Transform parent,string text,float x,float y,float w,float h,int size,Color color,Color? outline=null,int outlineSize=0)
        {
            var r=Rect(name,parent,x,y,w,h);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=text;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.alignByGeometry=true;t.raycastTarget=false;
            if(outline.HasValue){var o=r.gameObject.AddComponent<Outline>();o.effectColor=outline.Value;o.effectDistance=new Vector2(outlineSize,-outlineSize);o.useGraphicAlpha=true;}
            return t;
        }
        static Button Button(string name,Transform parent,string path,float x,float y,float w,float h,UnityAction action)
        {
            var image=path.Length==0?Box(name,parent,Color.clear,x,y,w,h,true):Img(name,parent,path,x,y,w,h);image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.None};
            var c=button.colors;c.highlightedColor=Color.white;c.pressedColor=new Color(.92f,.92f,.92f);button.colors=c;
            if(action!=null)UnityEventTools.AddPersistentListener(button.onClick,action);return button;
        }
        static RawImage Raw(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=Rect(name,parent,x,y,w,h);var raw=r.gameObject.AddComponent<RawImage>();raw.raycastTarget=false;raw.uvRect=new Rect(0,1,1,-1);return raw;
        }
        static void Coins(Transform parent)
        {
            var r=Rect("CoinBalance",parent,548,30,160,46);
            Img("Background",r,"assets/ui/common/currency/balance_background",26,0,134,46,true);
            Img("Coin",r,"assets/ui/common/currency/coin",1,-4,54,54);
            balances.Add(Label("Amount",r,"200",55,-2.5f,92,46,32,Color.white));
        }
        static RectTransform Modal(string name)
        {
            var r=Full(name,root);var shade=Box("Shade",r,new Color(0,0,0,.8f),0,0,720,1280,true);
            shade.rectTransform.anchorMin=Vector2.zero;shade.rectTransform.anchorMax=Vector2.one;shade.rectTransform.offsetMin=shade.rectTransform.offsetMax=Vector2.zero;return r;
        }
        static void CloseButton(Transform parent,float x,float y,UnityAction action)
        {Button("Close",parent,"assets/ui/retention/profile/btn_guanbi",x,y,74,74,action);}
        static void BuildGameplay()
        {
            var page=Full("Gameplay",root);app.gamePage=page.gameObject;
            Box("WhiteBackground",page,Color.white,0,0,720,1280);
            Img("ReservedBottomBackground",page,"assets/ui/gameplay/img_bj",0,1140,720,140);
            var clip=Rect("BoardCanvasMask",page,0,0,720,952);clip.gameObject.AddComponent<RectMask2D>();
            var view=Rect("BoardViewport",clip,0,126,720,720);var hit=view.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            hit.raycastTarget=false;var canvasHit=clip.gameObject.AddComponent<Image>();canvasHit.color=Color.clear;canvasHit.raycastTarget=true;
            var input=clip.gameObject.AddComponent<GlitterBoardInput>();input.app=app;
            var image=Raw("BoardSurface",view,0,0,720,720);image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,.5f);image.rectTransform.pivot=new Vector2(.5f,.5f);image.rectTransform.anchoredPosition=Vector2.zero;
            app.board.image=image;app.board.viewport=view;
            var settings=Button("Settings",page,"assets/ui/gameplay/btn_shezhidi",18,12,80,80,app.OpenSettings);Img("Gear",settings.transform,"assets/ui/gameplay/img_shezhi",20,18,40,44);app.settingsEntry=settings.gameObject;
            var progress=Rect("StageProgress",page,225,0,270,102);
            Img("Track",progress,"assets/ui/gameplay/progress/track",14,40,242,24,true);
            app.progressFill=Img("Fill",progress,"assets/ui/gameplay/progress/fill",14,40,242,24);app.progressFill.type=Image.Type.Filled;app.progressFill.fillMethod=Image.FillMethod.Horizontal;app.progressFill.fillAmount=0;
            app.progressLabel=Label("Percent",progress,"0%",0,66,270,31,25,Color.white,new Color32(100,91,144,255),1);
            app.milestoneImages=new Image[3];
            for(int i=0;i<3;i++)
            {
                float cx=14+242*(i+1)*.3f;app.milestoneImages[i]=Img("Milestone"+(i+1),progress,"assets/ui/gameplay/progress/milestone_"+(i+1)+"_locked",cx-20,7,40,32);
                Img("Divider"+i,progress,"assets/ui/gameplay/progress/divider",cx-1,40,2,24);
            }
            Coins(page);
            var zoom=Button("Zoom",page,"assets/ui/gameplay/img_baoshixuhaodi",622,102,80,80,app.ToggleZoom);app.zoomButton=zoom.gameObject;
            var shadow=zoom.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0,0,.2f);shadow.effectDistance=new Vector2(0,-2);
            var zi=Full("FourArrows",zoom.transform).gameObject.AddComponent<GlitterZoomIcon>();zi.app=app;zi.color=new Color32(65,70,76,255);zi.raycastTarget=false;
            app.toolButtons=new Button[3];app.toolIcons=new Image[3];app.toolLocks=new Image[3];app.toolCounts=new Text[3];app.toolLockLabels=new Text[3];app.toolBadges=new Image[3];
            string[] ids={"hint","bomb","wand"};UnityAction[] actions={app.Hint,app.Bomb,app.Magic};
            for(int i=0;i<3;i++)
            {
                var button=Button("Tool_"+ids[i],page,"assets/ui/gameplay/tools/button_background",30+i*120,846,90,90,actions[i]);app.toolButtons[i]=button;
                app.toolIcons[i]=Img("Icon",button.transform,"assets/ui/gameplay/tools/"+ids[i],0,0,90,90);app.toolIcons[i].preserveAspect=true;
                app.toolLocks[i]=Img("Locked",button.transform,"assets/ui/gameplay/tools/lock",25,13,40,48);
                app.toolLockLabels[i]=Label("RequiredLevel",button.transform,"Lv."+(i*3+3),0,54,90,30,20,new Color32(135,119,194,255));
                var badge=Img("StockBadge",button.transform,"assets/ui/gameplay/img_hongdian",61,58,32,34);app.toolBadges[i]=badge;
                app.toolCounts[i]=Label("Count",badge.transform,"3",0,0,32,34,18,Color.white);
            }
            app.skinButton=Button("ChooseSkin",page,"assets/ui/gameplay/tools/button_background",610,746,90,90,app.OpenSkins).gameObject;
            Img("Icon",app.skinButton.transform,"assets/ui/gameplay/skins/choose_icon",0,0,90,90);
            app.cycleButton=Button("CycleSkin",page,"assets/ui/gameplay/tools/button_background",610,846,90,90,app.CycleSkin).gameObject;
            Img("Icon",app.cycleButton.transform,"assets/ui/gameplay/skins/cycle_icon",0,0,90,90);
            Img("PaletteBackground",page,"assets/ui/gameplay/img_sebandi",0,952,720,188).color=new Color(206f/224,203f/215,243f/247);
            var palette=Rect("Palette",page,0,958,720,182);app.paletteScroll=palette.gameObject.AddComponent<ScrollRect>();app.paletteScroll.horizontal=true;app.paletteScroll.vertical=false;
            var viewport=Full("Clip",palette);viewport.offsetMax=new Vector2(0,8);viewport.gameObject.AddComponent<RectMask2D>();app.paletteScroll.viewport=viewport;
            var content=Rect("Content",viewport,0,8,720,182);app.paletteContent=content;app.paletteScroll.content=content;app.paletteScroll.enabled=false;
            app.paletteMotion=palette.gameObject.AddComponent<GlitterPaletteScroll>();app.paletteMotion.app=app;app.paletteMotion.content=content;
            var edge=Rect("EdgeFeedback",palette,0,-6,720,188).gameObject.AddComponent<GlitterPaletteEdgeGraphic>();edge.raycastTarget=false;app.paletteMotion.edgeGraphic=edge;
            BuildPalette(content);
            var floating=Button("FloatingHint",page,"",18,144,112,112,app.ClaimFloatingHint);app.floatingHint=floating.gameObject;
        }
        static void BuildPalette(Transform parent)
        {
            Directory.CreateDirectory(Base+"Prefabs");
            var item=Rect("PaletteItem",parent,17,0,110,182);var p=item.gameObject.AddComponent<GlitterPaletteItem>();
            var hit=item.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;p.button=item.gameObject.AddComponent<Button>();p.button.targetGraphic=hit;
            p.button.navigation=new Navigation{mode=Navigation.Mode.None};
            p.selection=Img("Selection",item,"assets/ui/gameplay/img_baoshi_xuanzhong",55,114.35f,110.7f,110.7f);p.selection.rectTransform.pivot=new Vector2(.5f,0);
            var icon=Rect("Icon",item,55,64.5f,110,110);icon.pivot=new Vector2(.5f,.5f);p.iconRoot=icon;p.iconOpacity=icon.gameObject.AddComponent<CanvasGroup>();
            var gem=Rect("Gem",icon,0,0,110,110);p.gem=gem.gameObject;
            p.gemBase=Img("Body",gem,"assets/ui/gameplay/img_baoshi_di",0,0,110,110);p.gemHighlight=Img("Facets",gem,"assets/ui/gameplay/img_baoshi",0,0,110,110);
            p.gemCompositeTemplate=GlitterGemAuthoring.PaletteTemplate();p.gemBase.material=p.gemCompositeTemplate;p.gemHighlight.gameObject.SetActive(false);
            var yarn=Rect("Yarn",icon,0,0,110,110);p.yarn=yarn.gameObject;float f=110f/126,left=(110-80*f)*.5f;
            var ringTex=Sprite("assets/skins/yarn/palette/yarn_selection_base");Vector2 ringSize=ringTex.rect.size*f;
            p.yarnSelection=Img("YarnSelectionRing",yarn,"assets/skins/yarn/palette/yarn_selection_base",(110-ringSize.x)*.5f,110+8*f-ringSize.y,ringSize.x,ringSize.y);
            Img("SpoolBottom",yarn,"assets/skins/yarn/palette/yarn_spool_bottom",left,78*f,80*f,48*f);Img("SpoolStick",yarn,"assets/skins/yarn/palette/yarn_spool_stick",left+25*f,20*f,30*f,76*f);
            p.yarnLayers=new Image[5];
            for(int i=0;i<5;i++){p.yarnLayers[i]=Img("YarnPiece"+i,yarn,"assets/skins/yarn/palette/yarn_thread_wrap",left+10*f,(80-i*12)*f,60*f,28*f);Img("DarkDetail",p.yarnLayers[i].transform,"assets/skins/yarn/palette/yarn_thread_wrap_dark",0,0,60*f,28*f);}
            Img("SpoolTop",yarn,"assets/skins/yarn/palette/yarn_spool_top",left,12*f,80*f,34*f);
            var shimmer=Rect("Shimmer",icon,0,0,110,110);p.shimmer=shimmer.gameObject;p.shimmerBase=Img("Body",shimmer,"assets/skins/shimmer/palette/shimmer_color_base",0,0,110,110);p.shimmerDetail=Img("Detail",shimmer,"assets/skins/shimmer/palette/shimmer_color_detail",0,0,110,110);
            Img("NumberBackground",item,"assets/ui/gameplay/img_baoshixuhaodi",30,117,50,50);
            p.ring=Rect("RemainingRing",item,30,117,50,50).gameObject.AddComponent<GlitterRing>();p.ring.raycastTarget=false;
            p.number=Label("Number",item,"1",30,117,50,50,20,new Color32(119,98,86,255));
            GlitterYarnAuthoring.SetItem(p);
            GlitterShimmerAuthoring.SetItem(p,GlitterShimmerAuthoring.PaletteTemplate(),GlitterShimmerAuthoring.SelectionTemplate());
            var prefab=PrefabUtility.SaveAsPrefabAsset(item.gameObject,Base+"Prefabs/PaletteItem.prefab");UnityEngine.Object.DestroyImmediate(item.gameObject);
            app.paletteItems=new GlitterPaletteItem[64];
            for(int i=0;i<64;i++){var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);go.name="Color_"+(i+1).ToString("00");var r=(RectTransform)go.transform;r.anchoredPosition=new Vector2(17+i*110,0);app.paletteItems[i]=go.GetComponent<GlitterPaletteItem>();if(i>=6)go.SetActive(false);}
        }
        static void BuildEffects()
        {
            var fly=Full("FillFlights",root);
            foreach(string type in new[]{"Bodies","Highlights","Threads"})
            {var graphic=Full(type,fly).gameObject.AddComponent<GlitterFlightGraphic>();graphic.app=app;graphic.highlights=type=="Highlights";graphic.threads=type=="Threads";graphic.raycastTarget=false;}
            var layer=Full("Effects",root);app.effects=layer.gameObject.AddComponent<GlitterEffectsGraphic>();app.effects.app=app;app.effects.raycastTarget=false;
            app.toolEffectIcon=Img("ToolPresentation",layer,"assets/ui/gameplay/tools/wand",0,0,90,90);app.toolEffectIcon.preserveAspect=true;
            app.toastLabel=Label("Toast",root,"",110,1050,500,70,30,Color.white,new Color(.15f,.1f,.2f),3);
            var catalog=JsonUtility.FromJson<GlitterParticleCatalog>(File.ReadAllText(Base+"Resources/Effects/OriginalParticles.json"));
            app.effects.ribbonParticles=ParticleGroup(layer,catalog,"effect_jdt_tuowei");app.effects.ribbonArrivalParticles=ParticleGroup(layer,catalog,"effect_jdt_tuowei2");
            app.effects.fireworkParticles=Array.Empty<GlitterParticleGraphic>();
            // Put modal pages above the entire flight/effect hierarchy.
            foreach(var page in new[]{app.settingsPanel,app.skinPanel,app.purchasePanel,app.unlockPanel,app.rewardPanel,app.guidePanel})page.transform.SetAsLastSibling();
        }
        static GlitterParticleGraphic[] ParticleGroup(Transform parent,GlitterParticleCatalog catalog,string id)
        {
            var def=catalog.effects.FirstOrDefault(e=>e.id==id);if(def==null)return Array.Empty<GlitterParticleGraphic>();
            var group=Full(id,parent);var result=new List<GlitterParticleGraphic>();
            foreach(var preset in def.emitters)
            {
                var g=Full(preset.name,group).gameObject.AddComponent<GlitterParticleGraphic>();g.app=app;g.preset=preset;g.raycastTarget=false;
                g.particleTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Base+"Resources/Original/"+preset.texture+".png");
                if(preset.blendMode==1)
                {
                    string path=Base+"Materials/ParticlesAdditive.mat";Directory.CreateDirectory(Base+"Materials");
                    var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("GlitterPixel/ParticlesAdditive"));AssetDatabase.CreateAsset(material,path);}g.material=material;
                }
                result.Add(g);
            }
            return result.ToArray();
        }
    }
}
