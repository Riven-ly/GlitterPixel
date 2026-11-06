using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace GlitterPixel.Editor
{
    /// <summary>Temporary presentation fixtures only: no session, repository, profile or saved scene writes.</summary>
    public static class GlitterGalleryVirtualizationValidation
    {
        const string PrefabPath="Assets/Resources/UI/Panel/GlitterGalleryPanelController.prefab";
        const string ReportPath="work/glitter-pixel/verification/gallery-virtualization.json";
        const int FixedPoolSize=20;
        [Serializable] sealed class Preparation
        {public bool saved;public int templates,deletedCards,nodes;}
        [Serializable] sealed class Sample
        {public string name;public int entries,pool,columns,visibleChecks;public float width,height,viewportHeight,maxOffset;}
        [Serializable] sealed class Report
        {
            public bool allPassed,prefabUntouched,userScenesUntouched,nativeScroll,nativeWheel,nativeDrag,recycledClick,stalePreviewRejected,overlapPreviewRetained,reopened,empty,single,markedOnly;
            public int actualCatalogCount,maxPool;
            public string scope="Synchronous Edit-mode preview-scene fixtures; viewport dimensions are explicit test inputs, independent of user safe-area logic. No profile/session or real artwork changes.";
            public List<Sample> samples=new List<Sample>();public string[] errors;
        }

        static void StableEdit()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)
                throw new InvalidOperationException("Gallery validation requires stable Edit mode.");
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}

        [MenuItem("Glitter Pixel/Verification/Prepare Gallery template")]
        static void PrepareMenu()=>Debug.Log(PreparePrefab());
        public static string PreparePrefab()
        {
            StableEdit();var report=new Preparation();GameObject contents=null;
            try
            {
                contents=PrefabUtility.LoadPrefabContents(PrefabPath);
                var view=contents.GetComponentInChildren<GlitterGalleryView>(true);
                Require(view&&view.cards!=null&&view.cards.Length>0&&view.cards[0],"Gallery has no local card template.");
                var template=view.cards[0];var all=contents.GetComponentsInChildren<GlitterGalleryCard>(true);
                Require(template.transform.IsChildOf(view.content)&&view.comingSoon,"Gallery template/content/ComingSoon references are invalid.");
                foreach(var card in all)
                {
                    if(card==template)continue;
                    Require(!template.transform.IsChildOf(card.transform)&&!view.comingSoon.IsChildOf(card.transform),"Removing a card would also remove the template or ComingSoon.");
                    Object.DestroyImmediate(card.gameObject);report.deletedCards++;
                }
                view.cards=new[]{template};template.name="LevelCardTemplate";template.gameObject.SetActive(false);
                view.comingSoon.gameObject.SetActive(true);
                report.templates=contents.GetComponentsInChildren<GlitterGalleryCard>(true).Length;
                Require(report.templates==1,"Gallery must contain exactly one card component after conversion.");
                report.nodes=contents.GetComponentsInChildren<Transform>(true).Length;
                PrefabUtility.SaveAsPrefabAsset(contents,PrefabPath,out bool saved);report.saved=saved;
                Require(saved,"Gallery template prefab could not be saved.");
                return JsonUtility.ToJson(report,true);
            }
            finally{if(contents)PrefabUtility.UnloadPrefabContents(contents);}
        }

        [MenuItem("Glitter Pixel/Verification/Gallery virtualization")]
        static void RunMenu()=>Debug.Log(Run());
        public static string Run()
        {
            StableEdit();var report=new Report();var errors=new List<string>();Fixture fixture=null;
            byte[] before=File.ReadAllBytes(PrefabPath);var scenes=EditorSceneManager.GetSceneManagerSetup();
            void Capture(string message,string stack,LogType type)
            {if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)errors.Add("Unity log: "+message);}
            Application.logMessageReceived+=Capture;
            try
            {
                var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);Require(asset,"Gallery prefab is missing.");
                var authored=asset.GetComponentInChildren<GlitterGalleryView>(true);
                Require(authored&&authored.cards.Length==1&&asset.GetComponentsInChildren<GlitterGalleryCard>(true).Length==1,"Run PreparePrefab before virtualization validation.");
                var native=authored.scroll;var bar=native?native.verticalScrollbar:null;
                Require(native&&native.GetType()==typeof(ScrollRect)&&native.viewport==authored.viewport&&native.content==authored.content&&native.vertical&&!native.horizontal,"Gallery requires a native vertical ScrollRect with local content and viewport.");
                Require(bar&&bar.GetType()==typeof(Scrollbar)&&bar.handleRect&&bar.targetGraphic&&bar.transform.IsChildOf(asset.transform),"Gallery requires a local native Scrollbar and handle.");
                Require(bar.GetComponentsInChildren<GlitterGalleryPanel>(true).Length==0&&bar.targetGraphic is Image&&bar.handleRect.GetComponent<Image>()==bar.targetGraphic&&bar.GetComponent<Image>(),"Gallery Scrollbar track and handle must use native Images without custom Gallery graphics.");
                Require(!asset.GetComponentsInChildren<Component>(true).Any(component=>component&&component.GetType().Name=="GlitterGalleryScroll"),"The custom Gallery scroll component remains.");
                Require(native.onValueChanged.GetPersistentEventCount()==0&&bar.onValueChanged.GetPersistentEventCount()==0&&asset.GetComponentsInChildren<Button>(true).All(button=>button.onClick.GetPersistentEventCount()==0),"Gallery input actions must be connected in code.");report.nativeScroll=true;
                var real=GlitterLevel.Load();Require(real!=null&&real.Length>0,"The real level catalog is empty.");report.actualCatalogCount=real.Length;
                fixture=new Fixture(asset);
                var sizes=new[]{new Vector2(1080,1920),new Vector2(1080,2400),new Vector2(1440,1920),new Vector2(1920,1080)};
                foreach(var size in sizes)
                {
                    int previousLargePool=-1;
                    foreach(int count in new[]{real.Length,1000,10000})
                    {
                        var entries=Entries(count,real);fixture.Show(size,entries);
                        var sample=new Sample{name=count==real.Length?"real catalog":"synthetic "+count,entries=count,pool=fixture.View.PoolCount,columns=fixture.View.Columns,width=size.x,height=size.y,viewportHeight=fixture.View.viewport.rect.height,maxOffset=fixture.View.GalleryMaxOffset};
                        report.samples.Add(sample);report.maxPool=Mathf.Max(report.maxPool,sample.pool);
                        foreach(float fraction in new[]{0f,.5f,1f})
                        {fixture.Offset(fixture.View.GalleryMaxOffset*fraction);sample.visibleChecks+=CheckWindow(fixture,entries);}
                        fixture.View.FocusLatest();
                        float lastY=((count-1)/fixture.View.Columns)*(fixture.View.Edge+21);
                        float focused=Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(lastY,0,fixture.View.GalleryMaxOffset)),0,fixture.View.GalleryMaxOffset);
                        float focusTolerance=Mathf.Max(.1f,fixture.View.ContentHeight*2e-7f);
                        Require(Mathf.Abs(fixture.View.GalleryOffset-focused)<focusTolerance,"FocusLatest did not use the final data row: actual="+fixture.View.GalleryOffset+", expected="+focused+", tolerance="+focusTolerance+".");
                        if(count>=1000){Require(sample.pool==FixedPoolSize,"Large datasets must use exactly 20 reusable cards.");if(previousLargePool>=0)Require(previousLargePool==sample.pool,"Increasing data count must preserve the fixed 20-card pool.");previousLargePool=sample.pool;}
                    }
                }
                Require(report.samples.First(s=>s.width==1920).columns>report.samples.First(s=>s.width==1080).columns,"Landscape resize did not add columns.");
                Require(report.maxPool==FixedPoolSize,"All canvas sizes must preserve the fixed 20-card pool.");
                CheckNativeInput(fixture,Entries(1000,real),report);
                CheckReuse(fixture,Entries(1000,real),report);
                fixture.Show(sizes[0],Array.Empty<GlitterGalleryEntry>());CheckWindow(fixture,Array.Empty<GlitterGalleryEntry>());
                Require(fixture.View.cards.All(c=>c.Entry==null&&!c.gameObject.activeSelf),"Empty gallery retained a bound card.");report.empty=true;
                var one=Entries(1,real);fixture.Show(sizes[0],one);CheckWindow(fixture,one);
                Require(fixture.View.BoundCard(0)&&fixture.View.PoolCount==FixedPoolSize&&fixture.View.cards.Count(c=>c.Entry!=null&&c.gameObject.activeSelf)==1,"One-entry gallery needs one bound card and 19 unused hidden slots.");report.single=true;
                var unmarked=new[]{new GlitterGalleryEntry(0,real[0],99999,false)};fixture.Show(sizes[0],unmarked);
                Require(!fixture.View.BoundCard(0).Entry.Completed&&!fixture.View.BoundCard(0).button.interactable,"Current level must not substitute for an explicit completion marker.");report.markedOnly=true;
            }
            catch(Exception error){errors.Add(error.ToString());}
            finally
            {
                try{fixture?.Dispose();}catch(Exception error){errors.Add("Fixture cleanup: "+error);}
                Application.logMessageReceived-=Capture;
                report.prefabUntouched=before.SequenceEqual(File.ReadAllBytes(PrefabPath));
                var after=EditorSceneManager.GetSceneManagerSetup();
                report.userScenesUntouched=scenes.Length==after.Length&&scenes.Zip(after,(a,b)=>a.path==b.path&&a.isLoaded==b.isLoaded&&a.isActive==b.isActive).All(value=>value);
                if(!report.prefabUntouched)errors.Add("Validation changed the source prefab.");if(!report.userScenesUntouched)errors.Add("Validation changed the user's scene setup.");
            }
            report.errors=errors.ToArray();report.allPassed=errors.Count==0&&report.nativeScroll&&report.nativeWheel&&report.nativeDrag&&report.recycledClick&&report.stalePreviewRejected&&report.overlapPreviewRetained&&report.reopened&&report.empty&&report.single&&report.markedOnly;
            string json=JsonUtility.ToJson(report,true);Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));File.WriteAllText(ReportPath,json);return json;
        }

        static GlitterGalleryEntry[] Entries(int count,GlitterLevel[] real)
        {
            var result=new GlitterGalleryEntry[count];
            for(int i=0;i<count;i++)result[i]=new GlitterGalleryEntry(i,real[i%real.Length],-1,true);
            return result;
        }
        static int CheckWindow(Fixture fixture,GlitterGalleryEntry[] entries)
        {
            var view=fixture.View;float pitch=view.Edge+21,h=view.viewport.rect.height;
            Require(view.EntriesCount==entries.Length&&view.PoolCount==FixedPoolSize,"Gallery must retain exactly 20 reusable cards for every data count and canvas size.");
            Require(view.cards.Distinct().Count()==view.PoolCount&&view.content.GetComponentsInChildren<GlitterGalleryCard>(true).Length==view.PoolCount,"Pool contains duplicate slots or orphaned card instances.");
            Require(view.cards.All(card=>(card.Entry!=null)==card.gameObject.activeSelf),"Unused pool cards must be unbound and hidden.");
            var bound=view.cards.Where(card=>card.Entry!=null&&card.gameObject.activeSelf).ToArray();
            Require(bound.Select(card=>card.Entry.Index).Distinct().Count()==bound.Length,"A data entry is bound more than once.");
            GlitterGalleryView.CalculateLayout(((RectTransform)view.transform).rect.width,entries.Length+1,out int columns,out float edge,out float left,out float height);
            Require(columns==view.Columns&&Mathf.Abs(edge-view.Edge)<.01f&&Mathf.Abs(height-view.ContentHeight)<.1f,"Content geometry depends on pool size instead of data count.");
            int checks=0;
            for(int position=0;position<entries.Length;position++)
            {
                float top=30+(position/columns)*pitch;
                bool visible=top+edge>view.GalleryOffset+.01f&&top<view.GalleryOffset+h-.01f;
                if(!visible)continue;
                Require(view.TryGetBoundCard(entries[position].Index,out var card),"Visible row has a missing card at data index "+entries[position].Index+".");checks++;
                Require(ReferenceEquals(card.Entry,entries[position])&&card.caption.text=="Level "+(entries[position].Index+1),"A recycled card displays another entry.");
            }
            var boxes=new List<Rect>();
            foreach(var card in bound)
            {
                int position=Array.IndexOf(entries,card.Entry);Require(position>=0,"Pool retained an entry from an earlier snapshot.");
                var box=Box((RectTransform)card.transform,view.content);var expected=new Rect(left+(position%columns)*pitch,30+(position/columns)*pitch,edge,edge);
                Require(Near(box,expected),"A bound card is outside its data grid cell: "+card.Entry.Index+" actual="+box+" expected="+expected);
                foreach(var other in boxes)Require(!box.Overlaps(other),"Grid cards overlap after resize.");boxes.Add(box);
            }
            Require(view.comingSoon.gameObject.activeSelf&&view.content.GetComponentsInChildren<Transform>(true).Count(t=>t==view.comingSoon)==1,"ComingSoon must remain one authored node.");
            Require(Near(Box(view.comingSoon,view.content),new Rect(left+(entries.Length%columns)*pitch,30+(entries.Length/columns)*pitch,edge,edge)),"ComingSoon is not positioned after the final data entry.");
            Require(fixture.LastRequested.All(index=>bound.Any(card=>card.Entry.Index==index))&&fixture.LastRequested.Length<=view.PoolCount,"Preview requests include unbound data or the entire catalog.");
            return checks;
        }
        static Rect Box(RectTransform rect,RectTransform parent)
        {
            Vector3 topLeft=parent.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.xMin,rect.rect.yMax)));
            Vector3 bottomRight=parent.InverseTransformPoint(rect.TransformPoint(new Vector3(rect.rect.xMax,rect.rect.yMin)));
            return new Rect(topLeft.x-parent.rect.xMin,parent.rect.yMax-topLeft.y,bottomRight.x-topLeft.x,topLeft.y-bottomRight.y);
        }
        static bool Near(Rect a,Rect b)=>Mathf.Abs(a.x-b.x)<.2f&&Mathf.Abs(a.y-b.y)<.2f&&Mathf.Abs(a.width-b.width)<.2f&&Mathf.Abs(a.height-b.height)<.2f;
        static int[] BoundIndices(GlitterGalleryView view)=>view.cards.Where(card=>card.Entry!=null&&card.gameObject.activeSelf).Select(card=>card.Entry.Index).OrderBy(index=>index).ToArray();
        static void CheckNativeInput(Fixture fixture,GlitterGalleryEntry[] entries,Report report)
        {
            fixture.Show(new Vector2(1080,1920),entries);fixture.Offset(0);fixture.NativeFrame();var view=fixture.View;var scroll=view.scroll;
            int changes=0;void Changed(Vector2 value){changes++;}scroll.onValueChanged.AddListener(Changed);
            try
            {
                var before=BoundIndices(view);float distance=4*(view.Edge+21),offset=view.GalleryOffset;
                Require(scroll.scrollSensitivity>0,"Native wheel sensitivity must be positive.");
                var pointer=new PointerEventData(fixture.Events){button=PointerEventData.InputButton.Left,scrollDelta=new Vector2(0,-distance/scroll.scrollSensitivity)};
                ((IScrollHandler)scroll).OnScroll(pointer);fixture.NativeFrame();
                Require(view.GalleryOffset>offset+1&&changes>0&&!before.SequenceEqual(BoundIndices(view)),"Native wheel input did not publish onValueChanged and rebind the pool.");CheckWindow(fixture,entries);report.nativeWheel=true;
                fixture.Offset(0);fixture.NativeFrame();changes=0;before=BoundIndices(view);offset=view.GalleryOffset;
                Vector2 center=GlitterUICoordinates.WorldToScreenPoint(view.viewport,view.viewport.TransformPoint(view.viewport.rect.center));
                pointer=new PointerEventData(fixture.Events){button=PointerEventData.InputButton.Left,position=center,pressPosition=center};
                ((IInitializePotentialDragHandler)scroll).OnInitializePotentialDrag(pointer);((IBeginDragHandler)scroll).OnBeginDrag(pointer);
                pointer.position=center+Vector2.up*distance;pointer.delta=Vector2.up*distance;
                ((IDragHandler)scroll).OnDrag(pointer);((IEndDragHandler)scroll).OnEndDrag(pointer);scroll.StopMovement();fixture.NativeFrame();
                Require(view.GalleryOffset>offset+1&&changes>0&&!before.SequenceEqual(BoundIndices(view)),"Native drag input did not publish onValueChanged and rebind the pool.");CheckWindow(fixture,entries);report.nativeDrag=true;
            }
            finally{scroll.onValueChanged.RemoveListener(Changed);scroll.StopMovement();}
        }
        static void CheckReuse(Fixture fixture,GlitterGalleryEntry[] entries,Report report)
        {
            fixture.Show(new Vector2(1080,1920),entries);fixture.Offset(0);var view=fixture.View;var slot=view.BoundCard(0);
            Require(slot,"First entry was not initially bound.");view.PreviewReady(0,fixture.CurrentTexture,"test current");
            fixture.Offset((view.Edge+21)*.25f);
            Require(view.BoundCard(0)==slot&&slot.artwork.texture==fixture.CurrentTexture,"Overlapping scroll discarded a still-bound card or preview.");report.overlapPreviewRetained=true;
            fixture.Offset(view.GalleryMaxOffset);Require(slot.Entry!=null&&slot.Entry.Index!=0,"The reusable first slot was not rebound at the end.");
            int actual=slot.Entry.Index,clicks=0,clicked=-1;void Click(int value){clicks++;clicked=value;}
            view.DetailRequested+=Click;
            try
            {
                view.ResetScrollMotion();slot.button.onClick.Invoke();Require(clicks==1&&clicked==actual,"Recycled native Button did not route its current data index exactly once.");report.recycledClick=true;
                view.PreviewReady(actual,fixture.CurrentTexture,"current");view.PreviewReady(0,fixture.StaleTexture,"old callback");view.PreviewEvicted(0);
                Require(slot.Entry.Index==actual&&slot.artwork.texture==fixture.CurrentTexture,"An old data index overwrote a recycled slot.");
                Require(!slot.SetPreview(0,fixture.StaleTexture,"stale card callback")&&slot.artwork.texture==fixture.CurrentTexture,"Card accepted a mismatched async preview index.");report.stalePreviewRejected=true;
                int previousPool=view.PoolCount;var panel=fixture.Instance.GetComponent<GlitterGalleryPanelController>();
                Require(panel&&!panel.panelAnim,"Synchronous hide validation requires this page's immediate Hide path.");panel.Hide();Require(!fixture.Instance.activeSelf,"Gallery did not hide.");fixture.Instance.SetActive(true);
                fixture.Show(new Vector2(1080,1920),entries);fixture.Offset(0);view.ResetScrollMotion();clicks=0;clicked=-1;view.BoundCard(0).button.onClick.Invoke();
                Require(view.PoolCount==previousPool&&clicks==1&&clicked==0,"Reopening duplicated pool instances or button handlers.");report.reopened=true;
            }
            finally{view.DetailRequested-=Click;}
        }

        sealed class Fixture : IDisposable
        {
            readonly Scene scene;readonly GameObject canvasObject,eventObject;readonly RectTransform canvasRect;
            public readonly GameObject Instance;public readonly GlitterGalleryView View;
            public readonly EventSystem Events;
            public readonly Texture2D CurrentTexture,StaleTexture;
            public int[] LastRequested=Array.Empty<int>();
            public Fixture(GameObject asset)
            {
                scene=EditorSceneManager.NewPreviewScene();
                eventObject=new GameObject("Gallery validation EventSystem",typeof(EventSystem));SceneManager.MoveGameObjectToScene(eventObject,scene);Events=eventObject.GetComponent<EventSystem>();
                canvasObject=new GameObject("Gallery validation Canvas",typeof(RectTransform),typeof(Canvas));SceneManager.MoveGameObjectToScene(canvasObject,scene);
                canvasRect=(RectTransform)canvasObject.transform;canvasObject.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                Instance=(GameObject)PrefabUtility.InstantiatePrefab(asset,scene);Instance.transform.SetParent(canvasRect,false);Instance.SetActive(true);
                View=Instance.GetComponentInChildren<GlitterGalleryView>(true);Require(View,"Temporary gallery view is missing.");View.VisibleItemsRequested+=Requested;
                CurrentTexture=new Texture2D(2,2){name="Gallery validation current",hideFlags=HideFlags.HideAndDontSave};
                StaleTexture=new Texture2D(2,2){name="Gallery validation stale",hideFlags=HideFlags.HideAndDontSave};
            }
            void Requested(IReadOnlyList<GlitterGalleryPreviewLoader.Item> items)=>LastRequested=items.Select(item=>item.Index).ToArray();
            public void Show(Vector2 size,GlitterGalleryEntry[] entries)
            {
                canvasRect.sizeDelta=size;GlitterUILayout.SetRect((RectTransform)Instance.transform,new Rect(Vector2.zero,size));
                if(View.transform!=Instance.transform)GlitterUILayout.SetRect((RectTransform)View.transform,new Rect(Vector2.zero,size));
                View.Show(new GlitterGallerySnapshot{Entries=entries});Canvas.ForceUpdateCanvases();
                // The user owns safe-area authoring. This fixture supplies only a measured viewport.
                float top=226.5f*Mathf.Min(size.x/1080,size.y/1920);
                GlitterUILayout.SetRect(View.viewport,new Rect(0,top,size.x,size.y-top));
                View.LayoutCards(size.x);View.RebuildScrollLayout();Offset(0);
            }
            public void Offset(float value){View.SetScrollOffset(value);Canvas.ForceUpdateCanvases();}
            public void NativeFrame()
            {
                // ScrollRect dispatches its value event in this native lifecycle method, not Rebuild.
                // Edit-mode fixtures invoke that implementation directly; no input algorithm is replaced.
                typeof(ScrollRect).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(View.scroll,null);Canvas.ForceUpdateCanvases();
            }
            public void Dispose()
            {
                if(View)View.VisibleItemsRequested-=Requested;
                if(Instance)Object.DestroyImmediate(Instance);if(canvasObject)Object.DestroyImmediate(canvasObject);
                if(eventObject)Object.DestroyImmediate(eventObject);
                if(CurrentTexture)Object.DestroyImmediate(CurrentTexture);if(StaleTexture)Object.DestroyImmediate(StaleTexture);
                if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
