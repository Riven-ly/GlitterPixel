#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class GalleryPose
        {public string name;public float offset,speed,total,page;public int columns,latest;public bool gallery,home,touching,dragging;}
        [Serializable] class GalleryLayoutCard {public int index;public Vector2 position;public float scale;}
        [Serializable] class GalleryNativeLayout {public float width,height;public int focus;public GalleryLayoutCard[] cards;}
        [Serializable] class GalleryNativeLayouts {public GalleryNativeLayout[] layouts;}
        [Serializable] class GalleryLayoutResult {public float width,height,maxDifference;public int focus;}
        [Serializable] class GalleryEvidence
        {
            public string scope="20.3 real copied current profile: original completed flags/prefix, static list/layout/focus/back; direct Editor touch lifecycle and button callbacks. One explicitly labelled unfinished-card component source texture input only; async preview/actual detail are 20.4/20.5, physical touch/fonts/raster are 23",savePath,error;
            public bool staticCards,states,unfinishedDisabled,completedRoute,layoutMatch,focused,wheel,deadzone,firstDelta,dragCancelsClick,releaseSpeed,settled,clamped,comingSoon,canceledOnExit,returned,reentered,mainUnchanged,coinsUnchanged,stockUnchanged;
            public int beforeMain,afterMain,beforeCoins,afterCoins,completed,latest,detailRequests,requestedIndex;
            public List<GalleryLayoutResult> layouts=new List<GalleryLayoutResult>();public List<GalleryPose> poses=new List<GalleryPose>();public string[] screenshots;
        }
        GalleryEvidence galleryEvidence;EventSystem galleryEvents;bool galleryEventsEnabled;
        public void BeginGallery(GlitterApp owner)
        {app=owner;galleryEvidence=new GalleryEvidence{savePath=GlitterPlayer.SavePath};itemId="20.3";Application.logMessageReceived+=GalleryLog;StartCoroutine(ObserveGallery());}
        void GalleryLog(string message,string stack,LogType type)
        {if(galleryEvidence!=null&&string.IsNullOrEmpty(galleryEvidence.error)&&(type==LogType.Error||type==LogType.Exception)&&stack.Contains("GlitterPixel")){galleryEvidence.error=message;StopAllCoroutines();Finish();}}
        void GalleryRequested(int index){galleryEvidence.detailRequests++;galleryEvidence.requestedIndex=index;}
        void ReleaseGalleryObservation()
        {Application.logMessageReceived-=GalleryLog;if(galleryEvents!=null)galleryEvents.enabled=galleryEventsEnabled;if(app!=null&&app.galleryView!=null){app.galleryView.DetailRequested-=GalleryRequested;app.galleryView.scroll.ObservationInputHeld=false;}}
        GalleryPose GalleryNow(string name)
        {var view=app.galleryView;return new GalleryPose{name=name,offset=view.scroll.Offset,speed=view.scroll.Speed,total=view.scroll.Total,page=view.scroll.Page,columns=view.Columns,latest=view.LatestCompleted,gallery=app.galleryPage.activeSelf,home=app.homePage.activeSelf,touching=view.scroll.Touching,dragging=view.scroll.BeyondDeadzone};}
        IEnumerator GalleryShot(string label)
        {captureQueue.Enqueue(label);while(!shots.Any(shot=>shot.name==label))yield return null;}
        Vector2 GalleryPointer(Vector2 local)=>RectTransformUtility.WorldToScreenPoint(null,app.galleryView.viewport.TransformPoint(local));
        IEnumerator ObserveGallery()
        {
            while(app.State==null)yield return null;
            galleryEvidence.beforeMain=app.Player.currentLevel;galleryEvidence.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};
            galleryEvents=EventSystem.current;galleryEventsEnabled=galleryEvents.enabled;galleryEvents.enabled=false;var view=app.galleryView;view.scroll.ObservationInputHeld=true;view.DetailRequested+=GalleryRequested;
            app.ShowHome();app.OpenGallery();yield return null;yield return null;StartCoroutine(Capture());var scroll=view.scroll;
            galleryEvidence.staticCards=view.cards.Length==100&&view.content.childCount==101&&view.comingSoon.gameObject.activeSelf;
            galleryEvidence.completed=view.cards.Count(card=>card.Entry.Completed);galleryEvidence.latest=view.LatestCompleted;
            galleryEvidence.states=view.cards.All(card=>card.Entry.Completed==(card.index<app.Player.currentLevel||app.Player.levels.Any(record=>record.id==card.Entry.Level.level_id&&record.artwork==card.Entry.Level.artwork_id&&record.completed))&&card.Entry.Status==(card.Entry.Completed?"pending":"unfinished"));
            galleryEvidence.unfinishedDisabled=view.cards.Where(card=>!card.Entry.Completed).All(card=>!card.button.interactable);
            float expected=view.LatestCompleted<0?0:Mathf.RoundToInt(Mathf.Clamp(-((RectTransform)view.cards[view.LatestCompleted].transform).anchoredPosition.y-20,0,scroll.MaxOffset));galleryEvidence.focused=scroll.Offset==expected;
            var native=JsonUtility.FromJson<GalleryNativeLayouts>(File.ReadAllText("work/glitter-pixel/verification/20-gallery-layout-native.json"));
            foreach(var sample in native.layouts)
            {
                view.LayoutCards(sample.width);float max=Mathf.Abs(view.ContentHeight-sample.height);
                foreach(var reference in sample.cards){var rect=reference.index==100?view.comingSoon:(RectTransform)view.cards[reference.index].transform;max=Mathf.Max(max,Mathf.Abs(rect.anchoredPosition.x-reference.position.x),Mathf.Abs(-rect.anchoredPosition.y-reference.position.y),Mathf.Abs(rect.localScale.x-reference.scale));}
                int focus=Mathf.RoundToInt(Mathf.Clamp(-((RectTransform)view.cards[10].transform).anchoredPosition.y-20,0,view.ContentHeight-1129));galleryEvidence.layouts.Add(new GalleryLayoutResult{width=sample.width,height=view.ContentHeight,focus=focus,maxDifference=max});
            }
            galleryEvidence.layoutMatch=galleryEvidence.layouts.Zip(native.layouts,(actual,reference)=>actual.maxDifference<.002f&&actual.focus==reference.focus).All(value=>value);view.Layout();view.FocusLatest();
            var state=app.State;int index=app.LevelIndex;view.cards[view.LatestCompleted].button.onClick.Invoke();view.cards[app.Player.currentLevel].button.onClick.Invoke();galleryEvidence.completedRoute=galleryEvidence.detailRequests==1&&galleryEvidence.requestedIndex==view.LatestCompleted&&app.galleryPage.activeSelf&&ReferenceEquals(state,app.State)&&app.LevelIndex==index;
            yield return GalleryShot("list-pending-source-layout");
            // Component input only. This does not mark a cache ready or replace the 20.4 loader.
            var unfinished=view.cards[app.Player.currentLevel];unfinished.SetPreview(GlitterAssets.Texture("assets/data/campaign/"+unfinished.Entry.Level.artwork_id),"unfinished");yield return GalleryShot("unfinished-gray-component-input");unfinished.SetPreview(null,"unfinished");
            float start=scroll.Offset;scroll.Wheel(-1);galleryEvidence.wheel=Mathf.Abs(scroll.Offset-(start+scroll.Page/8))<.001f;scroll.SetOffset(start);
            var origin=GalleryPointer(new Vector2(200,-300));scroll.BeginPointer(origin,0);scroll.MovePointer(origin+Vector2.up*(4*app.CanvasScale));scroll.Advance(.02f);scroll.MovePointer(origin+Vector2.up*(8*app.CanvasScale));scroll.Advance(.02f);galleryEvidence.deadzone=scroll.Offset==start&&!scroll.BeyondDeadzone;
            scroll.MovePointer(origin+Vector2.up*(12*app.CanvasScale));scroll.Advance(.02f);galleryEvidence.firstDelta=Mathf.Abs(scroll.Offset-(start+4))<.002f&&scroll.BeyondDeadzone;
            view.cards[view.LatestCompleted].button.onClick.Invoke();galleryEvidence.dragCancelsClick=galleryEvidence.detailRequests==1;
            scroll.MovePointer(origin+Vector2.up*(52*app.CanvasScale));scroll.Advance(.02f);scroll.EndPointer();galleryEvidence.releaseSpeed=Mathf.Abs(scroll.Speed-2000)<.1f&&scroll.Decelerating;yield return GalleryShot("scroll-inertia");
            while(scroll.Touching)yield return null;galleryEvidence.settled=scroll.Speed==0&&!scroll.Decelerating&&!scroll.BeyondDeadzone;yield return GalleryShot("scroll-settled");
            scroll.SetOffset(float.MaxValue);galleryEvidence.clamped=scroll.Offset==scroll.MaxOffset;galleryEvidence.comingSoon=Mathf.Abs(-view.comingSoon.anchoredPosition.y+338*view.comingSoon.localScale.y-scroll.Offset-(scroll.Page-24))<.01f;yield return GalleryShot("coming-soon-bottom");
            scroll.BeginPointer(origin,1);scroll.MovePointer(origin-Vector2.up*(50*app.CanvasScale));scroll.Advance(.02f);scroll.EndPointer();app.SystemBack();galleryEvidence.canceledOnExit=!scroll.Touching&&scroll.Speed==0;galleryEvidence.returned=app.homePage.activeSelf&&!app.galleryPage.activeSelf;yield return GalleryShot("returned-home");
            app.OpenGallery();yield return null;yield return null;galleryEvidence.reentered=app.galleryPage.activeSelf&&view.LatestCompleted==galleryEvidence.latest&&scroll.Offset==expected;yield return GalleryShot("reentered-focused");
            galleryEvidence.afterMain=app.Player.currentLevel;galleryEvidence.afterCoins=app.Player.coins;galleryEvidence.mainUnchanged=galleryEvidence.afterMain==galleryEvidence.beforeMain;galleryEvidence.coinsUnchanged=galleryEvidence.afterCoins==galleryEvidence.beforeCoins;galleryEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
