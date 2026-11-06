using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace GlitterPixel.Editor
{
    /// <summary>Audits authored references directly. It never runs a binder, a game session or player storage.</summary>
    public static class GlitterOwnedUIValidation
    {
        internal const string ScenePath="Assets/GlitterPixel/Scenes/GlitterPixel.unity";
        const string PrefabDirectory="Assets/Resources/UI/Panel";
        const string OwnedDirectory="Assets/GlitterPixel/UI/Owned";
        const string StaticReportPath="work/glitter-pixel/verification/owned-ui-static.json";
        static readonly Dictionary<string,int> Layers=new Dictionary<string,int>
        {
            {"LobbyScene",10},{"GameScene",200},{"Layer1",500},{"PlayerInfoUI",600},
            {"Layer2",700},{"GoldFlyLayer",800},{"TransitionMask",1000}
        };
        static readonly HashSet<string> RequiredViewTypes=new HashSet<string>
        {
            "GlitterHomeView","GlitterHomePreview","GlitterGalleryView","GlitterGalleryCard",
            "GlitterGalleryDetailView","GlitterCompletionView","GlitterCompletionReplay","GlitterCompletionCoinBalance",
            "GlitterCompletionCoinFlight","GlitterPreferencesView","GlitterSkinPickerView","GlitterEconomyView",
            "GlitterToolReceiptView","GlitterToolUnlockedView","GlitterFloatingHint","GlitterBoardView",
            "GlitterPaletteItem","GlitterPaletteScroll","GlitterShimmerFill","GlitterReferenceGuide",
            "GlitterStageProgress","GlitterJudgmentFeedback","GlitterProgressRibbons","GlitterEffectsGraphic",
            "GlitterRibbonParticleGraphic","GlitterGuideMask","GlitterImpactGroup"
        };
        // These fields have documented optional fallback paths in the gameplay presenter.
        static readonly HashSet<string> OptionalFields=new HashSet<string>
        {"GlitterGameplayPanel.gameplayShaders","GlitterGameplayPanel.guideInput","GlitterGameplayPanel.guideCapture","GlitterGameplayPanel.zoomIcon"};

        [Serializable] sealed class Report
        {
            public bool allPassed,runtimeHasNoLegacyApp,runtimeHasNoReferenceBinder,compositionRemoved,gameManagerOwnsNoUI,
                sceneInfrastructureValid,sceneContainsNoViews,prefabReferencesLocal,mandatoryReferencesPresent,eventsLocal,savedAssetsUntouched,
                logicalSpaceRemoved,nativePrefabGeometry,cameraCanRenderUI;
            public int panels,ownedAssets,components,objectReferences,mandatoryReferences,persistentListeners;
            public string scope="Saved scene and prefab assets; isolated additive scene copy; no Play, Initialize, binding repair, player profile or PlayerPrefs access.";
            public string[] errors;
        }

        [MenuItem("Glitter Pixel/Verification/Owned UI static")]
        static void RunFromMenu()=>Debug.Log(Run());

        public static string Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Run owned UI static checks in stable Edit mode.");
            var report=new Report();var errors=new List<string>();var snapshots=new Dictionary<string,byte[]>();
            void Capture(string message,string stack,LogType type)
            {if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)errors.Add("Unity log: "+message);}
            Application.logMessageReceived+=Capture;
            try
            {
                CheckRuntimeBoundary(report,errors);
                var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{PrefabDirectory}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path=>path).ToArray();
                Require(prefabs.Length>0,"No independently owned UI prefab assets exist.");
                CheckSavedScene(report,errors);
                var panelKeys=new HashSet<string>();
                foreach(string path in prefabs)
                {
                    snapshots[path]=File.ReadAllBytes(path);
                    try
                    {
                        var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);Require(root,"Cannot load UI prefab: "+path);
                        var controllers=root.GetComponents<UIBase>();
                        Require(controllers.Length==1&&controllers[0] is GlitterUIPanel&&controllers[0].GetType()!=typeof(GlitterUIPanel),"A page needs one concrete local panel controller: "+path);
                        var controller=controllers[0];string key=controller.GetType().Name;
                        Require(panelKeys.Add(key),"Duplicate panel key: "+key);
                        Require(Path.GetFileNameWithoutExtension(path)==key,"The page filename does not match its Resources panel key: "+path);
                        Require(Resources.Load<GameObject>("UI/Panel/"+key)==root,"The normal Resources path does not load the authored page prefab: "+path);
                        CheckPrefab(root,path,report,errors);report.panels++;
                    }
                    catch(Exception error){errors.Add(error.Message);}
                }
                var owned=AssetDatabase.FindAssets("t:Prefab",new[]{OwnedDirectory}).Select(AssetDatabase.GUIDToAssetPath).OrderBy(path=>path).ToArray();
                Require(owned.Length>0,"No gameplay-owned presentation prefab assets exist.");
                foreach(string path in owned)
                {
                    snapshots[path]=File.ReadAllBytes(path);
                    try
                    {
                        var root=AssetDatabase.LoadAssetAtPath<GameObject>(path);Require(root,"Cannot load gameplay-owned prefab: "+path);
                        Require(!root.GetComponentsInChildren<UIBase>(true).Any(),"A gameplay-owned subview must not be a globally managed panel: "+path);
                        CheckPrefab(root,path,report,errors);report.ownedAssets++;
                    }
                    catch(Exception error){errors.Add(error.Message);}
                }
                foreach(var snapshot in snapshots)Require(File.ReadAllBytes(snapshot.Key).SequenceEqual(snapshot.Value),"Static validation modified a prefab asset: "+snapshot.Key);
                report.savedAssetsUntouched=true;
                report.prefabReferencesLocal=!errors.Any(error=>error.StartsWith("Reference:",StringComparison.Ordinal));
                report.mandatoryReferencesPresent=!errors.Any(error=>error.StartsWith("Mandatory:",StringComparison.Ordinal));
                report.eventsLocal=!errors.Any(error=>error.StartsWith("Event:",StringComparison.Ordinal));
                report.nativePrefabGeometry=!errors.Any(error=>error.StartsWith("Native:",StringComparison.Ordinal));
            }
            catch(Exception error){errors.Add(error.ToString());}
            finally{Application.logMessageReceived-=Capture;}
            report.errors=errors.ToArray();report.allPassed=errors.Count==0;
            string json=JsonUtility.ToJson(report,true);Directory.CreateDirectory(Path.GetDirectoryName(StaticReportPath));File.WriteAllText(StaticReportPath,json);
            if(!report.allPassed)throw new InvalidOperationException("Owned UI static checks failed. "+string.Join(" | ",errors));
            return json;
        }

        static void CheckRuntimeBoundary(Report report,List<string> errors)
        {
            var runtime=typeof(GlitterUIPanel).Assembly;
            report.runtimeHasNoLegacyApp=runtime.GetType("GlitterPixel.GlitterApp",false)==null;
            report.runtimeHasNoReferenceBinder=runtime.GetType("GlitterPixel.GlitterUIReferenceBinder",false)==null;
            report.compositionRemoved=runtime.GetType("GlitterPixel.GlitterUIComposition",false)==null&&
                runtime.GetType("GlitterPixel.GlitterUIReferenceBinding",false)==null&&
                !File.Exists("Assets/GlitterPixel/UI/GlitterUIComposition.asset");
            report.logicalSpaceRemoved=runtime.GetType("GlitterPixel.GlitterUILogicalSpace",false)==null&&
                !File.Exists("Assets/GlitterPixel/Scripts/UI/GlitterUILogicalSpace.cs");
            if(!report.runtimeHasNoLegacyApp)errors.Add("Runtime still contains GlitterApp.");
            if(!report.runtimeHasNoReferenceBinder)errors.Add("Runtime still contains a reflection reference binder.");
            if(!report.compositionRemoved)errors.Add("The old composition type, binding data or composition asset remains.");
            if(!report.logicalSpaceRemoved)errors.Add("The obsolete logical-space type or runtime source remains.");
            var legacy=new Regex(@"\b(GlitterApp|GlitterUIReferenceBinder|GlitterUIReferenceBinding|GlitterUIObjectAddress|GlitterUIComposition|GlitterUILogicalSpace)\b");
            foreach(string path in Directory.EnumerateFiles("Assets/GlitterPixel/Scripts","*.cs",SearchOption.AllDirectories))
                if(legacy.IsMatch(File.ReadAllText(path)))errors.Add("Runtime source still references retired UI ownership: "+path);
            var manager=runtime.GetType("GlitterPixel.GlitterGameManager",false);Require(manager!=null,"The domain-only GlitterGameManager type is missing.");
            var fields=manager.GetFields(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly);
            var uiFields=fields.Where(field=>IsUIType(field.FieldType)).Select(field=>field.Name+":"+field.FieldType.Name).ToArray();
            report.gameManagerOwnsNoUI=uiFields.Length==0;
            if(uiFields.Length>0)errors.Add("GameManager owns presentation fields: "+string.Join(", ",uiFields));
        }

        static bool IsUIType(Type type)
        {
            if(type.IsArray)return IsUIType(type.GetElementType());
            if(type.IsGenericType&&type.GetGenericArguments().Any(IsUIType))return true;
            return typeof(Transform).IsAssignableFrom(type)||typeof(Canvas).IsAssignableFrom(type)||typeof(GameObject).IsAssignableFrom(type)||
                typeof(Graphic).IsAssignableFrom(type)||typeof(Selectable).IsAssignableFrom(type)||typeof(UIBase).IsAssignableFrom(type)||
                typeof(UIManager).IsAssignableFrom(type)||type.Name=="GlitterUIFlow"||type.Name.EndsWith("View",StringComparison.Ordinal);
        }

        static void CheckSavedScene(Report report,List<string> errors)
        {
            byte[] sceneBytes=File.ReadAllBytes(ScenePath);var originalActive=SceneManager.GetActiveScene();
            var setup=EditorSceneManager.GetSceneManagerSetup();Scene temporary=default;
            string temporaryPath="Assets/GlitterPixel/UI/GlitterOwnedUIValidation_"+Guid.NewGuid().ToString("N")+".unity";
            bool copied=false;
            try
            {
                Require(!File.Exists(temporaryPath),"The unique validation scene path already exists.");
                copied=AssetDatabase.CopyAsset(ScenePath,temporaryPath);Require(copied,"Cannot copy the saved scene for isolated validation.");
                temporary=EditorSceneManager.OpenScene(temporaryPath,OpenSceneMode.Additive);Require(SceneManager.SetActiveScene(temporary),"Cannot activate the isolated validation scene.");
                var roots=temporary.GetRootGameObjects();var all=roots.SelectMany(root=>root.GetComponentsInChildren<Component>(true)).ToArray();
                Require(all.All(component=>component),"A script is missing from the saved scene.");
                var managers=all.OfType<UIManager>().ToArray();var events=all.OfType<EventSystem>().ToArray();
                Require(managers.Length==1&&events.Length==1,"The scene must have one UIManager and one EventSystem.");
                var manager=managers[0];var eventSystem=events[0];
                var gameManagers=all.OfType<MonoBehaviour>().Where(component=>component.GetType().FullName=="GlitterPixel.GlitterGameManager").ToArray();
                var flows=all.OfType<MonoBehaviour>().Where(component=>component.GetType().FullName=="GlitterPixel.GlitterUIFlow").ToArray();
                Require(gameManagers.Length==1&&flows.Length==1,"The scene needs one domain GameManager and one UIFlow.");
                Require(flows[0].gameObject==manager.gameObject,"UIFlow belongs on the scene UIManager node.");
                Require(manager.gameObject!=gameManagers[0].gameObject&&manager.gameObject!=eventSystem.gameObject&&gameManagers[0].gameObject!=eventSystem.gameObject,"GameManager, UIManager and EventManager must be separate scene nodes.");
                Require(eventSystem.GetComponent<BaseInputModule>(),"EventManager has no input module.");
                foreach(var foundation in new Component[]{manager,eventSystem,gameManagers[0]})Require(!PrefabUtility.IsPartOfPrefabInstance(foundation),"A common manager is still a prefab instance: "+foundation.name);
                var localCanvas=manager.GetComponentInParent<Canvas>();
                if(!localCanvas&&manager.LobbyScene)localCanvas=manager.LobbyScene.GetComponentInParent<Canvas>();
                var canvas=localCanvas?localCanvas.rootCanvas:null;var scaler=canvas?canvas.GetComponent<CanvasScaler>():null;
                Require(canvas&&canvas.renderMode==RenderMode.ScreenSpaceCamera&&canvas.worldCamera,"The scene canvas requires ScreenSpaceCamera and its own UI camera.");
                Require(scaler&&scaler.uiScaleMode==CanvasScaler.ScaleMode.ScaleWithScreenSize&&scaler.referenceResolution==new Vector2(1080,1920)&&scaler.screenMatchMode==CanvasScaler.ScreenMatchMode.Expand,"The scene canvas must use 1080x1920 Expand.");
                Require(canvas.gameObject.scene==temporary&&canvas.worldCamera.gameObject.scene==temporary&&!PrefabUtility.IsPartOfPrefabInstance(canvas)&&!PrefabUtility.IsPartOfPrefabInstance(canvas.worldCamera),"Canvas and UI camera must be plain scene infrastructure.");
                foreach(var layer in Layers)
                {
                    var node=canvas.transform.Find(layer.Key);var sorting=node?node.GetComponent<Canvas>():null;
                    Require(sorting&&sorting.overrideSorting&&sorting.sortingOrder==layer.Value,"Wrong scene layer sorting: "+layer.Key);
                    Require(!PrefabUtility.IsPartOfPrefabInstance(node),"A scene layer remains a prefab instance: "+layer.Key);
                }
                Require(canvas.transform.Cast<Transform>().Count(node=>node.GetComponent<Canvas>()&&node.GetComponent<Canvas>().overrideSorting)==7,"The scene must contain exactly seven sorted layers.");
                Require(!canvas.GetComponentsInChildren<Transform>(true).Any(node=>node.name=="CashFlyLayer"||node.name=="ContentSpace"),"Deprecated CashFlyLayer or ContentSpace nodes remain.");
                Require(!all.Any(component=>component.GetType().FullName=="GlitterPixel.GlitterUILogicalSpace"),"The saved scene still contains a logical-space component.");
                var content=new[]{manager.LobbyScene,manager.GameScene,manager.UIPanelLayer1,manager.PlayerInfoUI,manager.UIPanelLayer2,manager.GoldFlyLayer};
                string[] names={"LobbyScene","GameScene","Layer1","PlayerInfoUI","Layer2","GoldFlyLayer"};
                for(int i=0;i<content.Length;i++)
                {
                    var node=content[i];Require(node&&node==canvas.transform.Find(names[i])&&node.parent==canvas.transform,"UIManager must point directly to the native scene layer: "+names[i]);
                    Require(UnitScale(node)&&node.GetComponent<GraphicRaycaster>(),"A native scene layer has root scaling or no raycaster: "+names[i]);
                }
                Require(manager.uiMask==canvas.transform.Find("TransitionMask")&&!manager.uiMask.gameObject.activeSelf,"The transition mask must be bound and initially inactive.");
                Require(!all.OfType<GlitterUIPanel>().Any()&&!all.OfType<Button>().Any(),"The saved scene contains a page or page button.");
                foreach(var graphic in all.OfType<Graphic>())
                {
                    bool mask=graphic.transform==manager.UIPanelLayer1||graphic.transform==canvas.transform.Find("Layer1")||graphic.transform==manager.uiMask;
                    Require(mask&&graphic is Image image&&!image.sprite&&image.color.a==0,"The saved scene contains page graphics: "+graphic.name);
                }
                Require(manager.GetType().Namespace!="StandaloneUI"&&typeof(UIBase).Namespace!="StandaloneUI"&&Resources.Load<GameObject>("UI/Panel/GlitterHomePanel"),"The scene must use the Manager UI core and its default UI/Panel Resources contract.");
                CheckUICameraVisibility(canvas,Resources.LoadAll<GameObject>("UI/Panel"));report.cameraCanRenderUI=true;
                report.sceneInfrastructureValid=report.sceneContainsNoViews=true;
            }
            catch(Exception error){errors.Add(error.ToString());}
            finally
            {
                // Keep log capture installed until every cleanup operation has finished.
                if(originalActive.IsValid()&&originalActive.isLoaded)try{Require(SceneManager.SetActiveScene(originalActive),"Cannot restore the active scene.");}catch(Exception error){errors.Add("Cleanup: "+error);}
                if(temporary.IsValid()&&temporary.isLoaded)try{Require(EditorSceneManager.CloseScene(temporary,true),"Cannot close the isolated scene.");}catch(Exception error){errors.Add("Cleanup: "+error);}
                if(copied&&File.Exists(temporaryPath))try{Require(AssetDatabase.DeleteAsset(temporaryPath),"Cannot delete the exact temporary scene asset.");}catch(Exception error){errors.Add("Cleanup: "+error);}
                if(!File.ReadAllBytes(ScenePath).SequenceEqual(sceneBytes))errors.Add("Static validation changed the saved scene.");
                var restored=EditorSceneManager.GetSceneManagerSetup();
                if(restored.Length!=setup.Length||restored.Where((item,index)=>item.path!=setup[index].path||item.isLoaded!=setup[index].isLoaded||item.isActive!=setup[index].isActive).Any())errors.Add("Static validation changed the user's loaded scene setup.");
            }
        }

        static void CheckPrefab(GameObject root,string path,Report report,List<string> errors)
        {
            CheckNativePrefab(root,path,errors);
            foreach(var component in root.GetComponentsInChildren<Component>(true))
            {
                if(!component){errors.Add("Reference: missing script in "+path);continue;}
                report.components++;
                if(component is Button button&&button.onClick.GetPersistentEventCount()!=0)
                    errors.Add("Event: button actions must be bound in code; Inspector On Click must be empty: "+path+"/"+button.name);
                var serialized=new SerializedObject(component);var property=serialized.GetIterator();
                while(property.NextVisible(true))
                {
                    if(property.propertyType!=SerializedPropertyType.ObjectReference)continue;
                    report.objectReferences++;var target=property.objectReferenceValue;
                    string label=path+"/"+component.name+":"+component.GetType().Name+"."+property.propertyPath;
                    if(!target&&property.objectReferenceInstanceIDValue!=0)errors.Add("Reference: broken serialized target "+label);
                    if(target)
                    {
                        var node=target is GameObject go?go.transform:(target as Component)?.transform;
                        if(node&&node!=root.transform&&!node.IsChildOf(root.transform)&&!IsResourceTemplate(component,property.propertyPath,target))errors.Add("Reference: a page targets another prefab or scene object "+label);
                        else if(!node&&!EditorUtility.IsPersistent(target))errors.Add("Reference: a page targets a non-asset external object "+label);
                    }
                    if(!property.propertyPath.EndsWith(".m_Target",StringComparison.Ordinal))continue;
                    string call=property.propertyPath.Substring(0,property.propertyPath.Length-"m_Target".Length);
                    string method=serialized.FindProperty(call+"m_MethodName")?.stringValue;
                    if(string.IsNullOrEmpty(method))continue;
                    report.persistentListeners++;
                    if(!target)errors.Add("Event: persistent method has no target "+label);
                    else if(!target.GetType().GetMethods(BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic).Any(info=>info.Name==method))errors.Add("Event: persistent target method no longer exists "+label+" -> "+method);
                }
                if(component is GlitterUIPanel||RequiredViewTypes.Contains(component.GetType().Name))CheckMandatory(component,path,report,errors);
            }
        }

        static void CheckNativePrefab(GameObject root,string path,List<string> errors)
        {
            void Native(bool valid,string message){if(!valid)errors.Add("Native: "+path+": "+message);}
            Native(UnitScale(root.transform),"the prefab root is scaled instead of using native pixels.");
            foreach(var node in root.GetComponentsInChildren<Transform>(true))Native(node.name!="ContentSpace","a ContentSpace wrapper remains.");
            foreach(var canvas in root.GetComponentsInChildren<Canvas>(true))Native(UnitScale(canvas.transform),"a local canvas has a legacy root scale: "+canvas.name);
            var home=root.GetComponentInChildren<GlitterHomeView>(true);
            if(home)
            {
                Native(Near(home.logoRect,new Rect(246,180,588,264)),"Home.logoRect was not saved in native 1080 coordinates.");
                Native(Near(home.previewRect,new Rect(97.5f,465,885,885))&&Near(home.playRect,new Rect(255,1575,570,177)),"Home preview/play rectangles still contain legacy coordinates.");
                Native(home.progressText&&home.progressText.fontSize==36&&home.levelText&&home.levelText.fontSize==75,"Home fonts were not authored at native sizes.");
            }
            var gameplay=root.GetComponentInChildren<GlitterGameplayPanel>(true);
            if(gameplay)
            {
                var rect=gameplay.transform as RectTransform;
                Native(rect&&UnitScale(rect)&&rect.anchorMin==Vector2.zero&&rect.anchorMax==Vector2.one&&rect.sizeDelta.sqrMagnitude<.0001f,"Gameplay must own an unscaled fullscreen native RectTransform.");
            }
            var purchase=root.GetComponentInChildren<GlitterEconomyView>(true);
            if(purchase)Native(purchase.purchaseTitle&&purchase.purchaseTitle.fontSize==90&&purchase.purchaseDescription&&purchase.purchaseDescription.fontSize==60&&purchase.purchasePrice&&purchase.purchasePrice.fontSize==75,"Purchase fonts were not saved at their native sizes.");
            var gallery=root.GetComponentInChildren<GlitterGalleryView>(true);
            if(gallery)
            {
                var templates=root.GetComponentsInChildren<GlitterGalleryCard>(true);
                Native(gallery.cards!=null&&gallery.cards.Length==1&&gallery.cards[0]&&templates.Length==1&&templates[0]==gallery.cards[0]&&gallery.cards[0].transform.IsChildOf(gallery.content),"Gallery must author exactly one local card template; runtime cards are a viewport pool.");
                var scroll=gallery.scroll;var scrollbar=scroll?scroll.verticalScrollbar:null;
                Native(scroll&&scroll.GetType()==typeof(ScrollRect)&&scroll.viewport==gallery.viewport&&scroll.content==gallery.content&&scroll.vertical&&!scroll.horizontal,"Gallery must reference the native vertical ScrollRect and its local viewport/content.");
                Native(scrollbar&&scrollbar.GetType()==typeof(Scrollbar)&&scrollbar.handleRect&&scrollbar.targetGraphic&&scrollbar.handleRect.IsChildOf(scrollbar.transform)&&scrollbar.transform.IsChildOf(root.transform),"Gallery must author a local native Scrollbar with its handle and target graphic.");
                Native(scrollbar&&scrollbar.GetComponentsInChildren<GlitterGalleryPanel>(true).Length==0&&scrollbar.targetGraphic is Image&&scrollbar.handleRect&&scrollbar.handleRect.GetComponent<Image>()==scrollbar.targetGraphic&&scrollbar.GetComponent<Image>(),"Gallery Scrollbar track and handle must use native Images without custom Gallery graphics.");
                Native(!root.GetComponentsInChildren<Component>(true).Any(component=>component&&component.GetType().Name=="GlitterGalleryScroll"),"Gallery retains the old custom scroll component.");
                Native(!scroll||scroll.onValueChanged.GetPersistentEventCount()==0,"Gallery ScrollRect actions must be connected in code.");
                Native(!scrollbar||scrollbar.onValueChanged.GetPersistentEventCount()==0,"Gallery Scrollbar actions must be connected in code.");
            }
        }
        internal static bool UnitScale(Transform node)=>node&&(node.localScale-Vector3.one).sqrMagnitude<.00000001f;
        internal static bool Near(Rect actual,Rect expected)=>Mathf.Abs(actual.x-expected.x)<.01f&&Mathf.Abs(actual.y-expected.y)<.01f&&Mathf.Abs(actual.width-expected.width)<.01f&&Mathf.Abs(actual.height-expected.height)<.01f;
        internal static void CheckUICameraVisibility(Canvas canvas,IEnumerable<GameObject> prefabs)
        {
            Require(canvas&&canvas.worldCamera,"The UI canvas has no rendering camera.");var camera=canvas.worldCamera;
            Require(camera.enabled&&camera.gameObject.activeInHierarchy,"The UI camera is disabled or inactive: "+camera.name);
            var layers=new HashSet<int>{canvas.gameObject.layer};
            foreach(var local in canvas.GetComponentsInChildren<Canvas>(true))layers.Add(local.gameObject.layer);
            foreach(var graphic in canvas.GetComponentsInChildren<Graphic>(true))layers.Add(graphic.gameObject.layer);
            foreach(var prefab in prefabs)
            {Require(prefab,"A UI camera coverage check received a missing page prefab.");foreach(var node in prefab.GetComponentsInChildren<Transform>(true))layers.Add(node.gameObject.layer);}
            foreach(int layer in layers)Require((camera.cullingMask&(1<<layer))!=0,"The UI camera "+camera.name+" excludes page/canvas layer "+layer+" ("+LayerMask.LayerToName(layer)+").");
        }

        static bool IsResourceTemplate(Component owner,string propertyPath,Object target)
        {
            // These are cloned effect resources, not borrowed controls. All view/control fields remain local-only.
            return owner is GlitterEffectsGraphic&&(propertyPath=="bombImpactPrefab"||propertyPath=="magicImpactPrefab")&&
                target is GlitterImpactGroup&&EditorUtility.IsPersistent(target)&&PrefabUtility.IsPartOfPrefabAsset(target);
        }

        static void CheckMandatory(Component component,string path,Report report,List<string> errors)
        {
            for(Type type=component.GetType();type!=null&&type.Namespace=="GlitterPixel";type=type.BaseType)
                foreach(var field in type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly))
                {
                    if(field.IsStatic||field.IsInitOnly||field.IsNotSerialized||(!field.IsPublic&&!Attribute.IsDefined(field,typeof(SerializeField))))continue;
                    if(OptionalFields.Contains(type.Name+"."+field.Name))continue;
                    Type element=field.FieldType.IsArray?field.FieldType.GetElementType():field.FieldType.IsGenericType&&field.FieldType.GetGenericTypeDefinition()==typeof(List<>)?field.FieldType.GetGenericArguments()[0]:null;
                    if(typeof(Object).IsAssignableFrom(field.FieldType))
                    {
                        report.mandatoryReferences++;
                        if(!(field.GetValue(component) is Object value)||!value)errors.Add("Mandatory: "+path+"/"+component.name+":"+type.Name+"."+field.Name+" is empty.");
                    }
                    else if(element!=null&&typeof(Object).IsAssignableFrom(element))
                    {
                        var values=field.GetValue(component) as IList;report.mandatoryReferences++;
                        if(values==null||values.Count==0){errors.Add("Mandatory: "+path+":"+type.Name+"."+field.Name+" has no local entries.");continue;}
                        for(int i=0;i<values.Count;i++){report.mandatoryReferences++;if(!(values[i] is Object value)||!value)errors.Add("Mandatory: "+path+":"+type.Name+"."+field.Name+"["+i+"] is empty.");}
                    }
                }
        }
        internal static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    }

    /// <summary>A reload-safe Play validation transaction. Every profile path is inside one disposable GUID directory.</summary>
    [InitializeOnLoad]
    public static class GlitterOwnedUIRuntimeValidation
    {
        const string Prefix="GlitterPixel.OwnedUIValidation.";
        const string SetupKey=Prefix+"Setup",PhaseKey=Prefix+"Phase",ReportKey=Prefix+"Report",LogKey=Prefix+"Logs";
        const string ProfileKey="GlitterPixel17PreviewSave";
        const string Unset="__GlitterOwnedUIValidation_Unset_27564974__";
        const string ReportPath="work/glitter-pixel/verification/owned-ui-runtime.json";
        const string ScreenshotDirectory="work/glitter-pixel/verification/native1080";
        [Serializable] sealed class SceneRow {public string path;public bool isLoaded,isActive;}
        [Serializable] sealed class Setup
        {
            public SceneRow[] scenes;public string preview,playStartScene,directory,profile;public bool paused;
        }
        [Serializable] sealed class Logs {public List<string> messages=new List<string>();}
        [Serializable] sealed class RuntimeReport
        {
            public bool allPassed,completed,startup,home,homeClickExactlyOnce,homeRaycast,gameplay,settings,skins,gallery,detail,detailReturn,
                goldLayer,goldTenArrivals,goldWalletUnchanged,localReferences,persistentTargetsLocal,presentationReopenDoesNotWrite,
                crossPageDomainUnchanged,commitBeforeArrival,arrivalExactlyOnce,oldArrivalRejected,hintTwoPhase,toolTwoPhase,oldTokensRejected,
                detailCacheCommittedOnLeave,restartPreservesWalletAndStock,floatingOfferSurvivesDomainTime,floatingClaimExactlyOnce,
                floatingViewSuspension,completionExportCancelledBeforePlatform,nativeRuntimeRoots,nativePageGeometry,
                settingsControlsVisible,skinsControlsVisible;
            public int stage,localPanels,persistentListeners,homeRequests,goldAmount,goldCoins,screenWidth,screenHeight,screenshotContentChecks;
            public float canvasWidth,canvasHeight;
            public List<string> screenshots=new List<string>();
            public string profilePath="",raycastHit="",settingsTopHit="",skinsTopHit="",error="",restorationError="";
            public string[] loggedErrors;
            public string scope="Real routed UI and game-session APIs in Play; GUID-only temporary profiles; no real profile or PlayerPrefs access. Navigation may force-save its own temporary profile; presentation-only reopen is checked byte-for-byte.";
        }
        static GlitterUIFlow flow;
        static GlitterGameSession business;
        static GlitterHomePanel watchedHome;
        static GlitterGoldFlightPanel watchedGold;
        static GlitterCompletionCoinFlight watchedFlight;
        static int stage,homeRequests,goldAmount,liveCommits,wallet,currentLevel,hints,bombs,magic;
        static string flightId;
        static DateTime deadline;
        static bool started,restoring,goldFinished;
        static int captureStage=-1,layoutFrame,captureFrame,captureWidth,captureHeight;
        static double captureReadyAt;
        static string capturePath;
        static bool captureRequested;

        static GlitterOwnedUIRuntimeValidation()
        {
            EditorApplication.playModeStateChanged+=OnPlayState;
            EditorApplication.update+=Tick;
            Application.logMessageReceived+=Capture;
            EditorApplication.delayCall+=Resume;
        }
        [MenuItem("Glitter Pixel/Verification/Owned UI runtime (isolated profile)")]
        public static void RunIsolated()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling)throw new InvalidOperationException("Start the owned UI runtime check from stable Edit mode.");
            if(SessionState.GetString(SetupKey,"").Length>0)throw new InvalidOperationException("An owned UI validation transaction is already active.");
            if(SessionState.GetBool("GlitterPixel.Console.Active",false)||SessionState.GetString("GlitterPixel.Console.Pending","").Length>0)throw new InvalidOperationException("Stop the development console before isolated validation.");
            var sceneSetup=EditorSceneManager.GetSceneManagerSetup();
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save or discard scene changes before isolated validation. No scene was changed.");
            if(sceneSetup.Any(scene=>string.IsNullOrEmpty(scene.path)))throw new InvalidOperationException("An untitled scene cannot be restored. No scene was saved or closed.");
            string directory=Path.Combine(TemporaryRoot(),Guid.NewGuid().ToString("N"));string profile=Path.Combine(directory,"player.json");
            Directory.CreateDirectory(directory);
            try{WriteFixture(profile,true);}
            catch{DeleteFixtureDirectory(directory);throw;}
            var setup=new Setup
            {
                scenes=sceneSetup.Select(scene=>new SceneRow{path=scene.path,isLoaded=scene.isLoaded,isActive=scene.isActive}).ToArray(),
                preview=SessionState.GetString(ProfileKey,Unset),
                playStartScene=AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene),paused=EditorApplication.isPaused,directory=directory,profile=profile
            };
            SessionState.SetString(SetupKey,JsonUtility.ToJson(setup));SessionState.SetString(ReportKey,JsonUtility.ToJson(new RuntimeReport{profilePath=profile}));
            SessionState.SetString(LogKey,JsonUtility.ToJson(new Logs()));SessionState.SetString(PhaseKey,"waiting");started=false;
            try
            {
                SessionState.SetString(ProfileKey,profile);
                EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(GlitterOwnedUIValidation.ScenePath);
                EditorSceneManager.OpenScene(GlitterOwnedUIValidation.ScenePath,OpenSceneMode.Single);
                EditorApplication.isPaused=false;EditorApplication.isPlaying=true;
            }
            catch(Exception error)
            {var report=ReadReport();report.error=error.ToString();SaveReport(report);SessionState.SetString(PhaseKey,"returning");Restore();throw;}
        }
        static void WriteFixture(string profile,bool completedHistory)
        {
            var player=new GlitterPlayer{version=GlitterProfileStorage.FormatVersion,currentLevel=1,skin="gem",tutorialDone=true,
                zoomTutorialDone=true,navigationDone=true,navigationVersion=5,navigationSuppressedOnUpgrade=true,styleTipShown=true,
                autoColorExplained=true,doubleTapHandled=true,doubleTapLearned=true,zoomHintShown=true,zoomButtonsShown=true,zoomButtonUsed=true};
            if(completedHistory)
            {
                var first=player.Level(GlitterLevel.Load()[0]);first.completed=first.coinsGranted=first.coinsCollected=true;
                first.completionSkin=player.skin;first.completionVariant=player.gemVariant;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(profile));File.WriteAllText(profile,JsonUtility.ToJson(player,true));
        }
        static void Resume()
        {
            if(SessionState.GetString(SetupKey,"").Length==0)return;
            if(EditorApplication.isPlaying)Begin();else if(!EditorApplication.isPlayingOrWillChangePlaymode)Restore();
        }
        static void OnPlayState(PlayModeStateChange state)
        {
            if(SessionState.GetString(SetupKey,"").Length==0)return;
            if(state==PlayModeStateChange.EnteredPlayMode)Begin();
            else if(state==PlayModeStateChange.ExitingPlayMode&&SessionState.GetString(PhaseKey,"")=="running")Finish(false,"Play exited before validation completed.");
            else if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Restore;
        }
        static void Begin()
        {
            if(started)return;started=true;stage=homeRequests=goldAmount=liveCommits=0;flow=null;business=null;watchedHome=null;watchedGold=null;watchedFlight=null;
            captureStage=-1;captureRequested=false;capturePath=null;
            deadline=DateTime.UtcNow.AddSeconds(120);SessionState.SetString(PhaseKey,"running");
        }
        static void Tick()
        {
            if(!EditorApplication.isPlaying||SessionState.GetString(PhaseKey,"")!="running")return;
            if(!started)Begin();
            try
            {
                Require(DateTime.UtcNow<=deadline,"Owned UI runtime validation timed out at stage "+stage+".");
                var report=ReadReport();report.stage=stage;
                if(stage==0)
                {
                    flow=Object.FindObjectOfType<GlitterUIFlow>();if(!flow||!flow.IsInitialized||flow.Session?.State==null)return;
                    var setup=ReadSetup();Require(SamePath(flow.Session.Player.LoadedProfilePath,setup.profile),"The running session did not bind the GUID profile; no actions were run.");
                    Require(SamePath(flow.Session.ProfileDirectory,setup.directory),"The running session escaped the GUID profile directory.");
                    flow.Session.FillCommitted+=OnLiveCommit;wallet=flow.Session.Coins;currentLevel=flow.Session.Player.currentLevel;
                    hints=flow.Session.CountTool("hint");bombs=flow.Session.CountTool("bomb");magic=flow.Session.CountTool("magic");
                    CheckNativeRuntimeInfrastructure(report);
                    report.startup=true;flow.ShowHome();stage=1;
                }
                else if(stage==1)
                {
                    watchedHome=UIManager.Instance.GetUI<GlitterHomePanel>();if(!watchedHome||!watchedHome.isOpen||!watchedHome.view.Ready)return;
                    report.home=true;report.raycastHit=CheckHomeRaycast(watchedHome);report.homeRaycast=true;
                    CheckNativeRuntimePanel(watchedHome);
                    Require(GlitterOwnedUIValidation.Near(watchedHome.view.logoRect,new Rect(246,180,588,264))&&watchedHome.view.progressText.fontSize==36&&watchedHome.view.levelText.fontSize==75,"Home did not retain authored native geometry/fonts at runtime.");
                    if(!CapturePage("home",watchedHome,report)){SaveReport(report);return;}
                    CheckPresentationReopen(watchedHome);report.presentationReopenDoesNotWrite=true;
                    watchedHome.PlayRequested+=OnHomeRequested;watchedHome.view.playButton.onClick.Invoke();watchedHome.view.playButton.onClick.Invoke();stage=2;
                }
                else if(stage==2)
                {
                    if(flow.CurrentPage!="Gameplay")return;var game=UIManager.Instance.GetUI<GlitterGameplayPanel>();if(!game||!game.isOpen||flow.Session.State==null)return;
                    CheckNativeRuntimePanel(game);
                    if(!CapturePage("gameplay",game,report)){SaveReport(report);return;}
                    CheckPaletteHitRegions(game);
                    report.homeRequests=homeRequests;Require(homeRequests==1,"The Home main button emitted more than one play request.");
                    report.homeClickExactlyOnce=report.gameplay=true;game.settingsEntry.GetComponent<Button>().onClick.Invoke();stage=3;
                }
                else if(stage==3)
                {
                    var panel=UIManager.Instance.GetUI<GlitterSettingsPanel>();if(!panel||!panel.isOpen)return;
                    var view=panel.GetComponentInChildren<GlitterPreferencesView>(true);Require(view,"Settings has no local native view.");if(view.SettingsState!=2)return;
                    CheckNativeRuntimePanel(panel);Require((view.settingsCard.rect.size-new Vector2(993,1044)).sqrMagnitude<.01f,"The Settings runtime layout is not native 1080 pixels.");
                    foreach(var knob in view.settingKnobs){var position=knob.rectTransform.anchoredPosition;Require((Mathf.Abs(position.x-85.5f)<.01f||Mathf.Abs(position.x-4.5f)<.01f)&&Mathf.Abs(position.y+4.5f)<.01f,"Settings toggle travel still uses legacy pixel dimensions.");}
                    if(!CapturePage("settings",panel,report)){SaveReport(report);return;}
                    report.settingsTopHit=CheckModalRaycast(panel,"Settings");report.settingsControlsVisible=true;
                    CheckSettingsButtonEvents(panel,view);
                    report.settings=true;panel.transform.Find("Root/Panel/Close").GetComponent<Button>().onClick.Invoke();stage=4;
                }
                else if(stage==4)
                {
                    if(flow.BlocksGameplayInput)return;UIManager.Instance.GetUI<GlitterGameplayPanel>().skinButton.GetComponent<Button>().onClick.Invoke();stage=5;
                }
                else if(stage==5)
                {
                    var panel=UIManager.Instance.GetUI<GlitterSkinPickerPanel>();if(!panel||!panel.isOpen)return;
                    CheckNativeRuntimePanel(panel);var view=panel.GetComponentInChildren<GlitterSkinPickerView>(true);
                    Require(view&&(view.skinCard.rect.size-new Vector2(945,966)).sqrMagnitude<.01f,"SkinPicker did not lay out in native pixels.");
                    if(!CapturePage("skins",panel,report)){SaveReport(report);return;}
                    report.skinsTopHit=CheckModalRaycast(panel,"SkinPicker");report.skinsControlsVisible=true;
                    report.skins=true;panel.transform.Find("Root/SkinList/Close").GetComponent<Button>().onClick.Invoke();stage=6;
                }
                else if(stage==6)
                {
                    if(flow.BlocksGameplayInput)return;flow.ShowGallery();stage=7;
                }
                else if(stage==7)
                {
                    var panel=UIManager.Instance.GetUI<GlitterGalleryPanelController>();if(!panel||!panel.isOpen||!panel.view.Ready)return;
                    CheckNativeRuntimePanel(panel);
                    GlitterGalleryView.CalculateLayout(1080,10,out int columns,out float edge,out float left,out _);
                    Require(columns==2&&Mathf.Abs(edge-507)<.01f&&Mathf.Abs(left-22.5f)<.01f,"The Gallery grid still uses legacy design units.");
                    if(!CapturePage("gallery",panel,report)){SaveReport(report);return;}
                    Require(panel.view.PoolCount==GlitterGalleryView.CardPoolSize,"Gallery must keep exactly twenty reusable cards.");
                    var first=panel.view.cards.FirstOrDefault(card=>card&&card.gameObject.activeInHierarchy&&card.Entry!=null&&card.Entry.Index==0);
                    Require(first&&first.Entry.Completed,"The isolated history fixture has no bound completed card for entry zero.");
                    report.gallery=true;first.button.onClick.Invoke();stage=8;
                }
                else if(stage==8)
                {
                    var panel=UIManager.Instance.GetUI<GlitterArtworkDetailPanel>();if(!panel||!panel.isOpen||!panel.view.Showing)return;
                    Require(panel.transform.parent==UIManager.Instance.UIPanelLayer2&&panel.view.Index==0,"Artwork detail did not open on its independent Layer2 root.");
                    if(panel.view.OpenAge<.3)return;CheckNativeRuntimePanel(panel);
                    Require((panel.view.panel.rect.size-new Vector2(915,999)).sqrMagnitude<.01f,"ArtworkDetail still uses legacy card dimensions.");
                    if(!CapturePage("detail",panel,report)){SaveReport(report);return;}
                    report.nativePageGeometry=true;panel.closeButton.onClick.Invoke();report.detail=true;stage=9;
                }
                else if(stage==9)
                {
                    var detail=UIManager.Instance.GetUI<GlitterArtworkDetailPanel>();if(detail&&detail.isOpen||flow.BlocksGameplayInput)return;
                    var gallery=UIManager.Instance.GetUI<GlitterGalleryPanelController>();Require(gallery&&gallery.isOpen&&gallery.view.Ready,"Closing detail lost the gallery page.");
                    gallery.backButton.onClick.Invoke();stage=10;
                }
                else if(stage==10)
                {
                    if(flow.CurrentPage!="Home")return;var home=UIManager.Instance.GetUI<GlitterHomePanel>();if(!home||!home.isOpen||!home.view.Ready)return;
                    Require(flow.Session.ArtworkCache.GalleryStatus(flow.Session.Levels[0])=="ready","Leaving the gallery did not commit its in-flight completed artwork cache.");
                    report.detailReturn=report.detailCacheCommittedOnLeave=true;BeginGold(report);stage=11;
                }
                else if(stage==11)
                {
                    if(!goldFinished||watchedFlight.Running)return;
                    report.goldAmount=goldAmount;report.goldCoins=watchedFlight.SentCount;
                    Require(goldAmount==10&&watchedFlight.SentCount==10,"GoldFly did not deliver exactly ten coins through its real update path.");
                    Require(flow.Session.Coins==wallet,"GoldFly presentation changed the business wallet.");
                    report.goldTenArrivals=report.goldWalletUnchanged=true;StopGold();stage=12;
                }
                else if(stage==12)
                {
                    CheckRuntimeLocalReferences(report);
                    Require(liveCommits==0&&flow.Session.Coins==wallet&&flow.Session.Player.currentLevel==currentLevel&&flow.Session.CountTool("hint")==hints&&flow.Session.CountTool("bomb")==bombs&&flow.Session.CountTool("magic")==magic,"Page navigation or presentation changed fill, progression, wallet or inventory.");
                    report.crossPageDomainUnchanged=true;CheckBusinessBoundaries(report);CheckLifecyclePolicies(report);SaveReport(report);Finish(true,"");return;
                }
                SaveReport(report);
            }
            catch(Exception error){Finish(false,error.ToString());}
        }
        static void OnHomeRequested()=>homeRequests++;
        static void OnLiveCommit(GlitterFillCommitted committed)=>liveCommits++;
        static void CheckPaletteHitRegions(GlitterGameplayPanel gameplay)
        {
            var palette=gameplay.paletteMotion;var view=(RectTransform)palette.transform;
            var contains=typeof(GlitterPaletteScroll).GetMethod("Contains",BindingFlags.Instance|BindingFlags.NonPublic);
            var hit=typeof(GlitterPaletteScroll).GetMethod("Hit",BindingFlags.Instance|BindingFlags.NonPublic);
            Require(contains!=null&&hit!=null,"Palette hit testing is unavailable.");
            float middle=GlitterUICoordinates.WorldToScreenPoint(view,view.TransformPoint(view.rect.center)).x;
            bool left=false,right=false;int checkedItems=0;
            for(int group=0;group<palette.items.Length;group++)
            {
                var item=palette.items[group];if(!item.gameObject.activeInHierarchy||item.Hidden||item.Removing)continue;
                var icon=item.iconRoot;var number=item.number.rectTransform;
                var iconPoint=GlitterUICoordinates.WorldToScreenPoint(icon,icon.TransformPoint(icon.rect.center+new Vector2(0,icon.rect.height*.35f)));
                var numberPoint=GlitterUICoordinates.WorldToScreenPoint(number,number.TransformPoint(number.rect.center));
                if(!GlitterUICoordinates.RectangleContainsScreenPoint(view,iconPoint)||!GlitterUICoordinates.RectangleContainsScreenPoint(view,numberPoint))continue;
                foreach(var point in new[]{iconPoint,numberPoint})
                {
                    Require((bool)contains.Invoke(palette,new object[]{point}),"A visible palette icon/number is excluded by its viewport hit test: "+group);
                    Require((int)hit.Invoke(palette,new object[]{point})==group,"A visible palette icon/number selects the wrong color: "+group);
                }
                left|=iconPoint.x<middle;right|=iconPoint.x>middle;checkedItems++;
            }
            Require(checkedItems>=2&&left&&right,"Palette hit validation must cover icons and numbers on both sides of the viewport.");
        }
        static void CheckSettingsButtonEvents(GlitterSettingsPanel panel,GlitterPreferencesView view)
        {
            int changes=0,sounds=0;
            void Changed(GlitterSettingId setting,bool value)=>changes++;
            void Sound(string resource,float volume)
            {
                Require(changes==sounds+1,"Settings played its click before committing the preference, or played it more than once.");
                Require(resource=="assets/audio/sfx/ui_tap"&&Mathf.Abs(volume-.7f)<.0001f,"Settings requested an inconsistent button click sound.");
                sounds++;
            }
            bool Value(int index)=>index==0?flow.Session.Sound:index==1?flow.Session.Vibration:index==2?flow.Session.Highlight:flow.Session.AutoSwitch;
            panel.Changed+=Changed;
            panel.SoundRequested+=Sound;
            try
            {
                for(int i=0;i<4;i++)
                {
                    var button=view.settingTracks[i].GetComponent<Button>();bool original=Value(i);int before=changes;
                    Require(button,"A Settings toggle is missing its local button: "+i);
                    button.onClick.Invoke();Require(changes==before+1&&sounds==changes&&Value(i)!=original,"A Settings button did not toggle and request its click exactly once: "+i);
                    button.onClick.Invoke();Require(changes==before+2&&sounds==changes&&Value(i)==original,"A Settings button did not restore and request its click exactly once: "+i);
                }
            }
            finally{panel.Changed-=Changed;panel.SoundRequested-=Sound;}
        }
        static void CheckNativeRuntimeInfrastructure(RuntimeReport report)
        {
            Canvas.ForceUpdateCanvases();var canvas=flow.Canvas.rootCanvas;var size=((RectTransform)canvas.transform).rect.size;
            Require(canvas.renderMode==RenderMode.ScreenSpaceCamera&&canvas.worldCamera,"The native UI has no camera canvas.");
            Require(UIManager.Instance.GetType().Namespace!="StandaloneUI"&&typeof(UIBase).Namespace!="StandaloneUI"&&Resources.Load<GameObject>("UI/Panel/GlitterHomePanel"),"Runtime ordinary pages must use the Manager UI core and its default UI/Panel Resources contract.");
            GlitterOwnedUIValidation.CheckUICameraVisibility(canvas,Resources.LoadAll<GameObject>("UI/Panel"));
            Require(size.x>=1079.5f&&size.y>=1919.5f,"The runtime root canvas is smaller than its native 1080x1920 reference space.");
            Require(typeof(GlitterUIPanel).Assembly.GetType("GlitterPixel.GlitterUILogicalSpace",false)==null,"The runtime still defines a logical-space adapter.");
            Require(!canvas.GetComponentsInChildren<Transform>(true).Any(node=>node.name=="ContentSpace"),"Runtime UI still creates a ContentSpace wrapper.");
            var layers=new[]{UIManager.Instance.LobbyScene,UIManager.Instance.GameScene,UIManager.Instance.UIPanelLayer1,UIManager.Instance.PlayerInfoUI,UIManager.Instance.UIPanelLayer2,UIManager.Instance.GoldFlyLayer};
            string[] names={"LobbyScene","GameScene","Layer1","PlayerInfoUI","Layer2","GoldFlyLayer"};
            for(int i=0;i<layers.Length;i++)Require(layers[i]&&layers[i].parent==canvas.transform&&layers[i].name==names[i]&&GlitterOwnedUIValidation.UnitScale(layers[i])&&layers[i].GetComponent<GraphicRaycaster>(),"A runtime UI layer is not a direct native canvas child: "+names[i]);
            var pixels=RenderPixelSize();report.screenWidth=pixels.x;report.screenHeight=pixels.y;report.canvasWidth=size.x;report.canvasHeight=size.y;
            report.nativeRuntimeRoots=true;
        }
        static Vector2Int RenderPixelSize()
        {
            // Screen in an EditorApplication callback can describe the last repainted Editor window.
            var canvas=flow.Canvas.rootCanvas;var camera=canvas.worldCamera;
            var size=camera?new Vector2Int(camera.pixelWidth,camera.pixelHeight):new Vector2Int(Mathf.RoundToInt(canvas.pixelRect.width),Mathf.RoundToInt(canvas.pixelRect.height));
            Require(size.x>0&&size.y>0,"The UI camera has no valid render pixel dimensions.");return size;
        }
        static void CheckNativeRuntimePanel(GlitterUIPanel panel)
        {
            Require(panel&&GlitterOwnedUIValidation.UnitScale(panel.transform),"A runtime page is scaled instead of using native pixels.");
            var canvas=flow.Canvas.rootCanvas;var size=((RectTransform)canvas.transform).rect.size;
            Require((((RectTransform)panel.transform).rect.size-size).sqrMagnitude<.25f,"A runtime page is using a reduced logical rectangle: "+panel.name);
            for(var node=panel.transform.parent;node&&node!=canvas.transform;node=node.parent)
                Require(node.name!="ContentSpace"&&GlitterOwnedUIValidation.UnitScale(node),"A page inherits a logical wrapper or root scale: "+panel.name);
        }
        static bool CapturePage(string name,GlitterUIPanel panel,RuntimeReport report)
        {
            // CaptureScreenshot reads the frame at its end. Keep this page open until a later frame and a complete PNG exist.
            if(captureStage!=stage)
            {
                captureStage=stage;captureRequested=false;var pixels=RenderPixelSize();captureWidth=pixels.x;captureHeight=pixels.y;
                string directory=Path.Combine(ScreenshotDirectory,captureWidth+"x"+captureHeight);Directory.CreateDirectory(directory);
                capturePath=Path.GetFullPath(Path.Combine(directory,"native1080-"+name+".png"));if(File.Exists(capturePath))File.Delete(capturePath);
                Canvas.ForceUpdateCanvases();LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)panel.transform);Canvas.ForceUpdateCanvases();
                layoutFrame=Time.frameCount;captureReadyAt=EditorApplication.timeSinceStartup+.3;return false;
            }
            if(!captureRequested)
            {
                if(Time.frameCount-layoutFrame<3||EditorApplication.timeSinceStartup<captureReadyAt)return false;
                Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(capturePath);captureFrame=Time.frameCount;captureRequested=true;return false;
            }
            if(Time.frameCount<=captureFrame||!File.Exists(capturePath))return false;
            byte[] png;try{png=File.ReadAllBytes(capturePath);}catch(IOException){return false;}
            if(png.Length<32||png[png.Length-8]!=73||png[png.Length-7]!=69||png[png.Length-6]!=78||png[png.Length-5]!=68)return false;
            Require(png[0]==137&&png[1]==80&&png[2]==78&&png[3]==71,"The page screenshot is not PNG: "+name);
            int width=(png[16]<<24)|(png[17]<<16)|(png[18]<<8)|png[19],height=(png[20]<<24)|(png[21]<<16)|(png[22]<<8)|png[23];
            Require(width==captureWidth&&height==captureHeight,"The page screenshot dimensions differ from its actual Game view: "+name);
            CheckScreenshotContent(png,name);
            string relative=capturePath.Substring(Path.GetFullPath(".").TrimEnd(Path.DirectorySeparatorChar).Length+1).Replace('\\','/');
            if(!report.screenshots.Contains(relative)){report.screenshots.Add(relative);report.screenshotContentChecks++;}
            var size=((RectTransform)flow.Canvas.rootCanvas.transform).rect.size;
            report.screenWidth=captureWidth;report.screenHeight=captureHeight;report.canvasWidth=size.x;report.canvasHeight=size.y;
            return true;
        }
        static void CheckScreenshotContent(byte[] png,string name)
        {
            Texture2D image=null;
            try
            {
                image=new Texture2D(2,2,TextureFormat.RGBA32,false){name="Owned UI screenshot verification"};
                Require(ImageConversion.LoadImage(image,png,false),"Cannot decode the page screenshot: "+name);
                var pixels=image.GetPixels32();int step=Math.Max(1,pixels.Length/4096),samples=0,nonWhite=0;
                var colors=new HashSet<uint>();
                for(int i=0;i<pixels.Length;i+=step)
                {
                    var color=pixels[i];if(color.a<8)continue;samples++;
                    if(color.r<248||color.g<248||color.b<248)nonWhite++;
                    colors.Add((uint)(color.r<<16|color.g<<8|color.b));
                }
                Require(samples>=32&&nonWhite>=Math.Max(4,samples/100)&&colors.Count>=8,
                    "The page screenshot is white, transparent or visually empty: "+name+" (samples="+samples+", nonWhite="+nonWhite+", colors="+colors.Count+").");
            }
            finally{if(image)Object.DestroyImmediate(image);}
        }
        static string CheckModalRaycast(GlitterUIPanel panel,string label)
        {
            Button button=null;var hits=new List<RaycastResult>();Vector2 center=default;
            var camera=flow.Canvas.rootCanvas.worldCamera;
            try
            {
                Canvas.ForceUpdateCanvases();
                var buttons=panel.GetComponentsInChildren<Button>(true).Where(candidate=>candidate.isActiveAndEnabled&&candidate.gameObject.activeInHierarchy&&candidate.IsInteractable()).ToArray();
                button=buttons.FirstOrDefault(candidate=>candidate.name.Equals("Close",StringComparison.OrdinalIgnoreCase))??buttons.FirstOrDefault();
                Require(button,"The modal has no active interactive local button.");
                var graphic=button.targetGraphic;
                Require(graphic&&graphic.isActiveAndEnabled&&graphic.color.a>.001f&&graphic.canvasRenderer.GetInheritedAlpha()>.001f&&!graphic.canvasRenderer.cull&&graphic.depth>=0,"The modal button graphic is hidden, transparent or culled.");
                var rect=(RectTransform)button.transform;center=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
                Require(camera&&camera.pixelRect.Contains(center)&&EventSystem.current,"The modal button center is outside its event camera.");
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=center},hits);
                Require(hits.Count>0,"The modal button has no raycast result.");var top=hits[0].gameObject;
                Require(top&&(top.transform==panel.transform||top.transform.IsChildOf(panel.transform)),"The modal is covered by another page or mask: "+(top?top.name:"<null>"));
                Require(top==button.gameObject||top.transform.IsChildOf(button.transform),"The modal's local button is covered by its own content: "+top.name);
                return Hierarchy(top.transform);
            }
            catch(Exception error)
            {throw new InvalidOperationException(label+" visibility/raycast failed: "+error.Message+"\n"+ModalDiagnostics(panel,button,camera,center,hits),error);}
        }
        static string ModalDiagnostics(GlitterUIPanel modal,Button button,Camera camera,Vector2 center,List<RaycastResult> hits)
        {
            var text=new StringBuilder();
            text.AppendLine("Camera="+(camera?Hierarchy(camera.transform):"<none>")+" pixelRect="+(camera?camera.pixelRect.ToString():"<none>")+" buttonCenter="+center);
            foreach(var panel in Object.FindObjectsOfType<GlitterUIPanel>(true).Where(candidate=>candidate.gameObject.scene==flow.gameObject.scene))
            {
                text.AppendLine("PANEL "+panel.GetType().Name+" open="+panel.isOpen+" active="+panel.gameObject.activeInHierarchy+" chain="+TransformChain(panel.transform));
                foreach(var canvas in panel.GetComponentsInChildren<Canvas>(true).Concat(panel.GetComponentsInParent<Canvas>(true)).Distinct())
                    text.AppendLine(" CANVAS "+Hierarchy(canvas.transform)+" enabled="+canvas.enabled+" active="+canvas.gameObject.activeInHierarchy+" mode="+canvas.renderMode+" overrideSorting="+canvas.overrideSorting+" sortingLayer="+canvas.sortingLayerID+" sortingOrder="+canvas.sortingOrder+" renderOrder="+canvas.renderOrder+" isRoot="+canvas.isRootCanvas+" rootCanvas="+(canvas.rootCanvas?Hierarchy(canvas.rootCanvas.transform):"<none>")+" camera="+(canvas.worldCamera?canvas.worldCamera.name:"<none>")+" chain="+TransformChain(canvas.transform));
            }
            foreach(var group in modal.GetComponentsInChildren<CanvasGroup>(true).Concat(modal.GetComponentsInParent<CanvasGroup>(true)).Distinct())
                text.AppendLine("GROUP "+Hierarchy(group.transform)+" alpha="+group.alpha+" interactable="+group.interactable+" raycasts="+group.blocksRaycasts+" ignoreParents="+group.ignoreParentGroups);
            if(button)text.AppendLine("BUTTON "+Hierarchy(button.transform)+" worldScreenBounds="+ScreenBounds((RectTransform)button.transform,camera)+" chain="+TransformChain(button.transform));
            foreach(var graphic in modal.GetComponentsInChildren<Graphic>(true))
                text.AppendLine("GRAPHIC "+Hierarchy(graphic.transform)+" enabled="+graphic.enabled+" active="+graphic.gameObject.activeInHierarchy+" alpha="+graphic.color.a+" inheritedAlpha="+graphic.canvasRenderer.GetInheritedAlpha()+" depth="+graphic.depth+" cull="+graphic.canvasRenderer.cull+" raycast="+graphic.raycastTarget+" canvas="+(graphic.canvas?Hierarchy(graphic.canvas.transform):"<none>")+" bounds="+ScreenBounds(graphic.rectTransform,camera));
            foreach(var hit in hits.Take(12))text.AppendLine("HIT "+(hit.gameObject?Hierarchy(hit.gameObject.transform):"<none>")+" sortingLayer="+hit.sortingLayer+" sortingOrder="+hit.sortingOrder+" depth="+hit.depth+" distance="+hit.distance+" module="+(hit.module?hit.module.GetType().Name:"<none>"));
            return text.ToString();
        }
        static string Hierarchy(Transform node)
        {var names=new List<string>();for(var current=node;current;current=current.parent)names.Add(current.name);names.Reverse();return string.Join("/",names);}
        static string TransformChain(Transform node)
        {var rows=new List<string>();for(var current=node;current;current=current.parent)rows.Add(current.name+"[localZ="+current.localPosition.z+", worldZ="+current.position.z+", active="+current.gameObject.activeInHierarchy+"]");return string.Join(" <- ",rows);}
        static Rect ScreenBounds(RectTransform rect,Camera camera)
        {
            var corners=new Vector3[4];rect.GetWorldCorners(corners);var first=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);Vector2 min=first,max=first;
            for(int i=1;i<corners.Length;i++){var point=RectTransformUtility.WorldToScreenPoint(camera,corners[i]);min=Vector2.Min(min,point);max=Vector2.Max(max,point);}return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        static string CheckHomeRaycast(GlitterHomePanel panel)
        {
            var button=panel.view.playButton;Require(button&&button.interactable,"Home play is not interactive.");Canvas.ForceUpdateCanvases();
            var canvas=button.GetComponentInParent<Canvas>().rootCanvas;var camera=canvas.worldCamera;
            Require(canvas.renderMode==RenderMode.ScreenSpaceCamera&&camera,"Home is not rendered through its UI camera.");
            var rect=(RectTransform)button.transform;Vector2 screen=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            Require(camera.pixelRect.Contains(screen)&&EventSystem.current,"The Home button or EventSystem is outside the camera input setup.");
            var results=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=screen},results);
            Require(results.Count>0,"Home has no camera raycast hit.");var hit=results[0].gameObject;
            Require(hit==button.gameObject||hit.transform.IsChildOf(button.transform),"Home play is blocked by "+hit.name+".");return hit.name;
        }
        static void CheckPresentationReopen(GlitterHomePanel panel)
        {
            var session=flow.Session;session.Save();var setup=ReadSetup();byte[] before=File.ReadAllBytes(setup.profile);
            long token=session.SessionId;int count=session.State.Count,visible=session.State.Visible;
            var data=new GlitterHomeSnapshot{Index=session.LevelIndex,Coins=session.Coins,Hard=session.CurrentLevel.IsHard,Skin=session.Skin,PreviewState=session.State};
            panel.Refresh(data);panel.Refresh(data);panel.Hide();panel.Open(data);
            Require(session.SessionId==token&&session.State.Count==count&&session.State.Visible==visible&&File.ReadAllBytes(setup.profile).SequenceEqual(before),"Refreshing or reopening the Home presentation wrote business state.");
        }
        static void BeginGold(RuntimeReport report)
        {
            flightId="owned-ui-validation-"+Guid.NewGuid().ToString("N");goldAmount=0;goldFinished=false;
            Vector2 center=Screen.safeArea.center;
            UIManager.Instance.OpenUI<GlitterGoldFlightPanel>(new GlitterGoldFlightData{ReceiptId=flightId,Amount=10,ScreenFrom=center+new Vector2(-100,-100),ScreenTo=center+new Vector2(100,160)});
            watchedGold=UIManager.Instance.GetUI<GlitterGoldFlightPanel>();Require(watchedGold,"The Resources GoldFlight page did not open.");
            watchedFlight=watchedGold.GetComponentInChildren<GlitterCompletionCoinFlight>(true);
            Require(watchedFlight&&watchedGold.transform.parent==UIManager.Instance.GoldFlyLayer&&UIManager.Instance.GoldFlyLayer.name=="GoldFlyLayer","The independent GoldFlight prefab is outside the native GoldFlyLayer.");
            // A positive flight emits arrivals on later Update ticks; attach before yielding this opening tick.
            watchedGold.Arrived+=OnGoldArrived;watchedGold.Finished+=OnGoldFinished;
            Require(watchedFlight.Running,"The real GoldFlight animation did not start.");report.goldLayer=true;
        }
        static void OnGoldArrived(string id,int amount){if(id==flightId)goldAmount+=amount;}
        static void OnGoldFinished(string id){if(id==flightId)goldFinished=true;}
        static void StopGold()
        {
            if(watchedGold){watchedGold.Arrived-=OnGoldArrived;watchedGold.Finished-=OnGoldFinished;watchedGold.Cancel(flightId);}
            if(watchedFlight){watchedFlight.Stop();Require(watchedFlight.AliveParticles==0,"Cancelling GoldFlight left arrival particles alive.");}
            watchedGold=null;watchedFlight=null;flightId=null;
        }
        static void CheckRuntimeLocalReferences(RuntimeReport report)
        {
            var panels=Object.FindObjectsOfType<GlitterUIPanel>(true).Where(panel=>panel.gameObject.scene==flow.gameObject.scene).ToArray();
            foreach(var panel in panels)
            {
                var serialized=new SerializedObject(panel);var view=serialized.FindProperty("view");
                if(view!=null)
                {
                    var local=view.objectReferenceValue as Component;
                    Require(local&&(local.transform==panel.transform||local.transform.IsChildOf(panel.transform)),"A panel's authored local view is missing or external: "+panel.name);
                }
                foreach(var button in panel.GetComponentsInChildren<Button>(true))
                {
                    int listeners=button.onClick.GetPersistentEventCount();report.persistentListeners+=listeners;
                    Require(listeners==0,"A runtime button still has Inspector On Click bindings: "+panel.name+"/"+button.name);
                }
            }
            Require(panels.Length>=6&&report.persistentListeners==0,"The routed page instances must have local references and no persistent button handlers.");
            report.localPanels=panels.Length;report.localReferences=report.persistentTargetsLocal=true;
        }

        static void CheckBusinessBoundaries(RuntimeReport report)
        {
            var setup=ReadSetup();string profile=Path.Combine(setup.directory,"business","player.json");WriteFixture(profile,false);
            string current=SessionState.GetString(ProfileKey,Unset);
            try{SessionState.SetString(ProfileKey,profile);business=new GlitterGameSession();}
            finally{if(current==Unset)SessionState.EraseString(ProfileKey);else SessionState.SetString(ProfileKey,current);}
            Require(SamePath(business.Player.LoadedProfilePath,profile),"The independent business session did not bind its own temporary profile.");
            business.LoadLevel(1,true);GlitterFillCommitted committed=null;int arrivalEvents=0,commitEvents=0;
            business.FillCommitted+=value=>{committed=value;commitEvents++;};business.FillArrived+=value=>arrivalEvents++;
            int seed=Seed(business);business.SelectGroup(business.State.Board.Groups[seed],true);
            int beforeCount=business.State.Count,beforeVisible=business.State.Visible;
            Require(business.TryFill(seed,"",4242)&&committed!=null&&committed.RequestId==4242&&committed.Targets.Length>0,"The real fill request produced no committed operation.");
            Require(business.State.Count==beforeCount+committed.Targets.Length&&business.State.Visible==beforeVisible,"Business commit must precede visual arrival.");report.commitBeforeArrival=true;
            business.AcknowledgeArrival(committed.SessionId+1,committed.OperationId,committed.Targets);Require(business.State.Visible==beforeVisible,"A forged arrival session was accepted.");
            business.AcknowledgeArrival(committed.SessionId,committed.OperationId,new[]{committed.Targets[0],committed.Targets[0],-1});
            Require(business.State.Visible==beforeVisible+1&&arrivalEvents==1,"A duplicate arrival cell advanced visibility more than once.");
            business.AcknowledgeArrival(committed.SessionId,committed.OperationId,committed.Targets);int settled=business.State.Visible,events=arrivalEvents;
            business.AcknowledgeArrival(committed.SessionId,committed.OperationId,committed.Targets);
            Require(settled==beforeVisible+committed.Targets.Length&&business.State.Visible==settled&&arrivalEvents==events,"A repeated operation advanced completed arrivals.");report.arrivalExactlyOnce=true;
            seed=Seed(business);business.SelectGroup(business.State.Board.Groups[seed],true);Require(business.TryFill(seed,"",4243),"Cannot create the pending operation used by the stale-session check.");var old=committed;
            int hintIndex=Math.Max(0,business.Config.HintUnlockLevel-1);business.LoadLevel(hintIndex,true);beforeCount=business.State.Count;beforeVisible=business.State.Visible;
            business.AcknowledgeArrival(old.SessionId,old.OperationId,old.Targets);
            Require(business.State.Count==beforeCount&&business.State.Visible==beforeVisible,"An old scene's arrival token changed the newly loaded board.");report.oldArrivalRejected=true;
            seed=Seed(business);int stock=business.CountTool("hint"),uses=business.HintUses;
            long hint=business.BeginHint(seed);Require(hint!=0&&business.CountTool("hint")==stock&&business.HintUses==uses,"Beginning a hint consumed inventory before its commit.");business.CancelHint(hint);Require(!business.CommitHint(hint)&&business.CountTool("hint")==stock,"A cancelled hint charged inventory.");
            hint=business.BeginHint(seed);Require(hint!=0&&business.CommitHint(hint)&&business.CountTool("hint")==stock-1&&business.HintUses==uses+1,"A committed hint did not charge once.");
            Require(!business.CommitHint(hint)&&business.CountTool("hint")==stock-1&&business.State.Count==beforeCount&&business.State.Visible==beforeVisible,"A duplicate hint charged again or filled the board.");report.hintTwoPhase=true;
            hint=business.BeginHint(seed);business.LoadLevel(hintIndex,true);stock=business.CountTool("hint");Require(!business.CommitHint(hint)&&business.CountTool("hint")==stock,"A stale hint token survived reloading.");
            int bombIndex=Math.Max(0,business.Config.BombUnlockLevel-1);business.LoadLevel(bombIndex,true);seed=Seed(business);stock=business.CountTool("bomb");beforeCount=business.State.Count;beforeVisible=business.State.Visible;
            long tool=business.BeginTool("bomb",seed);Require(tool!=0&&business.CountTool("bomb")==stock&&business.State.Count==beforeCount,"Beginning a tool consumed inventory or filled cells.");business.CancelTool(tool);Require(!business.CommitTool(tool)&&business.CountTool("bomb")==stock,"A cancelled tool charged inventory.");
            tool=business.BeginTool("bomb",seed);Require(tool!=0&&business.CommitTool(tool)&&business.CountTool("bomb")==stock-1&&business.State.Count>beforeCount&&business.State.Visible==beforeVisible,"The committed tool did not preserve the commit/arrival boundary.");
            Require(!business.CommitTool(tool)&&business.CountTool("bomb")==stock-1,"A duplicate tool token charged again.");report.toolTwoPhase=true;
            seed=Seed(business);tool=business.BeginTool("bomb",seed);Require(tool!=0,"Cannot begin the tool used for the stale-token check.");business.LoadLevel(bombIndex,true);stock=business.CountTool("bomb");
            Require(!business.CommitTool(tool)&&business.CountTool("bomb")==stock,"A stale tool token survived reloading.");report.oldTokensRejected=true;
            int coins=business.Coins,hintStock=business.CountTool("hint"),magicStock=business.CountTool("magic"),fills=commitEvents;long sessionId=business.SessionId;
            business.Restart();Require(business.SessionId!=sessionId&&business.State.Count==0&&business.State.Visible==0&&business.Coins==coins&&business.CountTool("hint")==hintStock&&business.CountTool("bomb")==stock&&business.CountTool("magic")==magicStock&&commitEvents==fills,"Restart replayed a business fill or charged wallet/inventory.");
            report.restartPreservesWalletAndStock=true;
            business.Dispose();business=null;
        }
        static int Seed(GlitterGameSession session)
        {for(int i=0;i<session.State.Board.Groups.Length;i++)if(session.State.CanFill(i))return i;throw new InvalidOperationException("The isolated test board has no available cell.");}

        static void CheckLifecyclePolicies(RuntimeReport report)
        {
            var setup=ReadSetup();string profile=Path.Combine(setup.directory,"policies","player.json");WriteFixture(profile,false);
            string current=SessionState.GetString(ProfileKey,Unset);
            try{SessionState.SetString(ProfileKey,profile);business=new GlitterGameSession();}
            finally{if(current==Unset)SessionState.EraseString(ProfileKey);else SessionState.SetString(ProfileKey,current);}
            Require(SamePath(business.Player.LoadedProfilePath,profile),"Policy checks did not bind their separate temporary profile.");
            // Change only this fixture session's in-memory configuration, not project resources or the routed session.
            business.Config.unlockRDBoosterB=1;business.Config.HintUnlockLevel=1;business.Config.RDTipBoosterProgressB="0.0001";
            business.Config.RDTipBoostertimeB=2;business.Config.RDTipBoosterCDB=5;business.Player.floatingAvailableUnixMs=0;
            business.LoadLevel(1,true);GlitterFillCommitted fill=null;business.FillCommitted+=value=>fill=value;
            int seed=Seed(business);business.SelectGroup(business.State.Board.Groups[seed],true);
            Require(business.TryFill(seed,"",8791)&&fill!=null,"Cannot establish real visible progress for the floating offer.");
            business.AcknowledgeArrival(fill.SessionId,fill.OperationId,fill.Targets);
            GlitterFloatingOffer offer=null;int offered=0,hidden=0;
            business.FloatingOffered+=value=>{offer=value;offered++;};business.FloatingHidden+=()=>hidden++;
            business.Tick(0);Require(offer!=null&&offered==1,"The fixture's real progress threshold produced no floating offer.");
            int stock=business.CountTool("hint"),coins=business.Coins;
            business.Tick(offer.Duration+3);
            Require(offered==1&&hidden==0&&business.CountTool("hint")==stock,"Domain time expired, recreated or granted the view-timed offer.");
            const float visibleAge=.25f;long before=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var grant=business.ClaimFloating(offer.Id,visibleAge);long after=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Require(grant!=null&&grant.Tool=="hint"&&grant.Amount==offer.Amount&&business.CountTool("hint")==stock+offer.Amount&&business.Coins==coins,"The retained floating offer could not be claimed exactly once.");
            long remaining=(long)((offer.Duration-visibleAge+business.Config.RDTipBoosterCDB)*1000);
            Require(business.Player.floatingAvailableUnixMs>=before+remaining&&business.Player.floatingAvailableUnixMs<=after+remaining,"Floating cooldown did not use the supplied visible age.");
            Require(business.ClaimFloating(offer.Id,visibleAge)==null&&business.CountTool("hint")==stock+offer.Amount,"A repeated floating claim granted a second reward.");
            report.floatingOfferSurvivesDomainTime=report.floatingClaimExactlyOnce=true;
            CheckFloatingViewTiming(report);

            // Build an actual complete v3 progress file, then load it through the normal session path.
            business.LoadLevel(0,true);var level=business.CurrentLevel;var board=business.State.Board;
            int[] order=Enumerable.Range(0,board.Groups.Length).Where(index=>board.Groups[index]>=0).ToArray();
            business.SetGameplayActive(false);
            var snapshot=GlitterProgressSlots.Save(business.ProgressStore.DirectoryFor(level.level_id),board.Width,board.Height,
                GlitterProgressSlots.BitsFromOrder(board.Width,board.Height,order),order,true);
            Require(snapshot!=null,"Cannot create the isolated complete v3 progress fixture.");
            business.LoadLevel(0,true);Require(business.ProgressStore.LastLoadSource=="v3"&&business.State.Complete&&business.State.Visible==business.State.Board.Total,"The completion cancellation fixture was not restored from full v3 progress.");
            // Reuse the valid completed image produced by this run's real Gallery upgrade, avoiding a second render.
            var source=flow.Session.ArtworkCache.DescribeGallery(flow.Session.Levels[0]);var target=business.ArtworkCache.DescribeGallery(level);
            Require(source.Ready&&File.Exists(source.Completion),"The current run has no completed image for its cancellation fixture.");
            Directory.CreateDirectory(Path.GetDirectoryName(target.Mapping));File.Copy(source.Mapping,target.Mapping,true);File.Copy(source.Cover,target.Cover,true);
            string imageDirectory=Path.Combine(Path.GetDirectoryName(target.Mapping),Path.GetFileName(Path.GetDirectoryName(source.Completion)));
            Directory.CreateDirectory(imageDirectory);File.Copy(source.Completion,Path.Combine(imageDirectory,Path.GetFileName(source.Completion)),true);
            Require(business.FinalizeCompletion()!=null&&business.CurrentArtworkJob!=null&&business.CurrentArtworkJob.Completed&&business.CurrentArtworkJob.Success&&business.CurrentArtworkJob.FromCache,"Cancellation needs a real successful completed-artwork job, not an absent or failed export.");
            string saved=Path.Combine(business.ProfileDirectory,"SavedArtwork");Require(!Directory.Exists(saved),"The fresh cancellation fixture already contains saved artwork.");
            bool cancelled=false;
            using(var cancellation=new System.Threading.CancellationTokenSource())
            {
                cancellation.Cancel();var export=business.ExportCompletionAsync(true,cancellation.Token);
                Require(export.IsCompleted,"A pre-cancelled ready export unexpectedly entered asynchronous platform work.");
                try{export.GetAwaiter().GetResult();}catch(OperationCanceledException){cancelled=true;}
            }
            Require(cancelled&&!Directory.Exists(saved),"A cancelled completion export reached the platform save path.");
            report.completionExportCancelledBeforePlatform=true;business.Dispose();business=null;
        }

        static void CheckFloatingViewTiming(RuntimeReport report)
        {
            var prefab=Resources.Load<GameObject>("UI/Panel/GlitterFloatingHintPanel");Require(prefab&&prefab.GetComponent<GlitterFloatingHintPanel>(),"The normal Resources path has no floating hint panel prefab.");
            GameObject clone=null;
            try
            {
                // The clone is never registered with UIManager or wired to domain reward callbacks.
                clone=Object.Instantiate(prefab,UIManager.Instance.UIPanelLayer2,false);clone.name="Owned UI floating timing fixture";clone.SetActive(true);
                var panel=clone.GetComponent<GlitterFloatingHintPanel>();var view=clone.GetComponentInChildren<GlitterFloatingHint>(true);
                Require(panel&&view,"The independent floating prefab has no local presenter/view.");
                view.enabled=false;panel.Refresh(new GlitterFloatingPanelData{OfferId="view-timing",Amount=2,Duration=2,ScreenAnchor=Screen.safeArea.center});
                view.Tick(.25f);Require(view.CurrentPhase==GlitterFloatingHint.Phase.Entering&&view.VisibleElapsed==0,"Floating lifetime started before the half-second entrance finished.");
                view.Tick(.25f);Require(view.CurrentPhase==GlitterFloatingHint.Phase.Visible&&view.VisibleElapsed==0,"The half-second entrance did not start a fresh visible lifetime.");
                view.Tick(.4f);float age=view.VisibleElapsed,phaseAge=view.PhaseElapsed;
                panel.SetSuspended(true);view.Tick(10);
                Require(view.CurrentPhase==GlitterFloatingHint.Phase.Visible&&view.VisibleElapsed==age&&view.PhaseElapsed==phaseAge,"Suspending a floating offer advanced or reset its phase/lifetime.");
                var opacity=view.GetComponent<CanvasGroup>();Require(opacity&&opacity.alpha==0&&!opacity.interactable&&!opacity.blocksRaycasts,"Suspended floating presentation still renders or accepts input.");
                panel.SetSuspended(false);Require(view.VisibleElapsed==age&&view.PhaseElapsed==phaseAge&&opacity.alpha==1&&opacity.interactable&&opacity.blocksRaycasts,"Resuming a floating offer restarted it or left it blocked.");
                view.Tick(.2f);Require(Mathf.Abs(view.VisibleElapsed-(age+.2f))<.00001f,"Resuming did not continue the same visible lifetime.");
                age=view.VisibleElapsed;view.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);view.Tick(10);
                Require(view.VisibleElapsed==age&&view.CurrentPhase==GlitterFloatingHint.Phase.Visible,"Application pause consumed the floating view's lifetime.");
                view.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);view.Tick(.1f);
                Require(Mathf.Abs(view.VisibleElapsed-(age+.1f))<.00001f,"Application resume did not continue the same offer without Show.");
                report.floatingViewSuspension=true;
            }
            finally{if(clone){clone.GetComponent<GlitterFloatingHintPanel>().Hide();Object.Destroy(clone);}}
        }
        static void Finish(bool passed,string error)
        {
            if(SessionState.GetString(SetupKey,"").Length==0)return;var report=ReadReport();report.stage=stage;report.completed=passed;if(error.Length>0)report.error=error;
            try{StopGold();}catch(Exception cleanup){report.completed=false;report.error+="\nGold cleanup: "+cleanup;}
            try{business?.Dispose();business=null;}catch(Exception cleanup){report.completed=false;report.error+="\nBusiness cleanup: "+cleanup;}
            if(watchedHome)watchedHome.PlayRequested-=OnHomeRequested;if(flow&&flow.Session!=null)flow.Session.FillCommitted-=OnLiveCommit;
            SaveReport(report);SessionState.SetString(PhaseKey,"returning");EditorApplication.isPlaying=false;
        }
        static void Capture(string message,string stack,LogType type)
        {
            if(SessionState.GetString(SetupKey,"").Length==0||(type!=LogType.Error&&type!=LogType.Assert&&type!=LogType.Exception))return;
            var logs=JsonUtility.FromJson<Logs>(SessionState.GetString(LogKey,JsonUtility.ToJson(new Logs())));logs.messages.Add(message);SessionState.SetString(LogKey,JsonUtility.ToJson(logs));
        }
        static void Restore()
        {
            if(restoring||EditorApplication.isPlayingOrWillChangePlaymode)return;string json=SessionState.GetString(SetupKey,"");if(json.Length==0)return;restoring=true;
            var setup=JsonUtility.FromJson<Setup>(json);var report=ReadReport();
            try{EditorSceneManager.RestoreSceneManagerSetup(setup.scenes.Select(scene=>new SceneSetup{path=scene.path,isLoaded=scene.isLoaded,isActive=scene.isActive}).ToArray());}
            catch(Exception error){report.restorationError=error.ToString();}
            finally
            {
                // Restore every key even when restoring a scene or deleting a test fixture fails.
                try{if(setup.preview==Unset)SessionState.EraseString(ProfileKey);else SessionState.SetString(ProfileKey,setup.preview);}catch(Exception error){report.restorationError+="\nProfile override: "+error;}
                try{EditorSceneManager.playModeStartScene=string.IsNullOrEmpty(setup.playStartScene)?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(setup.playStartScene);EditorApplication.isPaused=setup.paused;}catch(Exception error){report.restorationError+="\nEditor state: "+error;}
                try
                {
                    DeleteFixtureDirectory(setup.directory);
                }
                catch(Exception error){report.restorationError+="\nTemporary fixture cleanup: "+error;}
                // All teardown logs have now been captured; only then compute the final result.
                report.loggedErrors=JsonUtility.FromJson<Logs>(SessionState.GetString(LogKey,JsonUtility.ToJson(new Logs()))).messages.ToArray();
                report.allPassed=report.completed&&report.startup&&report.home&&report.homeClickExactlyOnce&&report.homeRaycast&&report.gameplay&&report.settings&&report.skins&&report.settingsControlsVisible&&report.skinsControlsVisible&&report.gallery&&report.detail&&report.detailReturn&&report.detailCacheCommittedOnLeave&&report.goldLayer&&report.goldTenArrivals&&report.goldWalletUnchanged&&report.localReferences&&report.persistentTargetsLocal&&report.presentationReopenDoesNotWrite&&report.crossPageDomainUnchanged&&report.commitBeforeArrival&&report.arrivalExactlyOnce&&report.oldArrivalRejected&&report.hintTwoPhase&&report.toolTwoPhase&&report.oldTokensRejected&&report.restartPreservesWalletAndStock&&report.floatingOfferSurvivesDomainTime&&report.floatingClaimExactlyOnce&&report.floatingViewSuspension&&report.completionExportCancelledBeforePlatform&&report.nativeRuntimeRoots&&report.nativePageGeometry&&report.screenshots.Count==6&&report.screenshotContentChecks==6&&report.error.Length==0&&report.restorationError.Length==0&&report.loggedErrors.Length==0;
                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true));
                SessionState.EraseString(SetupKey);SessionState.EraseString(PhaseKey);SessionState.EraseString(ReportKey);SessionState.EraseString(LogKey);
                started=restoring=false;flow=null;watchedHome=null;watchedGold=null;watchedFlight=null;business=null;
            }
            if(report.allPassed)Debug.Log("[Owned UI] Isolated runtime validation passed. "+ReportPath);
            else Debug.LogError("[Owned UI] Isolated runtime validation failed. "+ReportPath+" "+report.error+" "+report.restorationError);
        }
        static RuntimeReport ReadReport()=>JsonUtility.FromJson<RuntimeReport>(SessionState.GetString(ReportKey,JsonUtility.ToJson(new RuntimeReport())));
        static Setup ReadSetup()=>JsonUtility.FromJson<Setup>(SessionState.GetString(SetupKey,""));
        static void SaveReport(RuntimeReport report)=>SessionState.SetString(ReportKey,JsonUtility.ToJson(report));
        static string TemporaryRoot()=>Path.GetFullPath(Path.Combine(Path.GetTempPath(),"GlitterOwnedUIRuntimeValidation"));
        static void DeleteFixtureDirectory(string path)
        {
            string directory=Path.GetFullPath(path);Require(SamePath(Path.GetDirectoryName(directory),TemporaryRoot())&&Guid.TryParseExact(Path.GetFileName(directory),"N",out _),"The runtime fixture is outside its GUID cleanup root.");
            if(Directory.Exists(directory))Directory.Delete(directory,true);
        }
        static bool SamePath(string a,string b)=>!string.IsNullOrEmpty(a)&&!string.IsNullOrEmpty(b)&&string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);
        static void Require(bool condition,string message)=>GlitterOwnedUIValidation.Require(condition,message);
    }
}
