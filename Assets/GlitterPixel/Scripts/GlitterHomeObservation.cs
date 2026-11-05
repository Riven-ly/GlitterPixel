#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class HomeSample
        {public string skin,percent,levelCaption;public int index,filled;public bool home,game,transition;public float clock;public Rect coins,settings;public Vector2 previewSize;}
        [Serializable] class HomeShot {public string name;public HomeSample sample;}
        [Serializable] class HomeEvidence
        {
            public string scope="20.2 copied current real profile; normal skin callbacks/Home/Play and Editor pointer/pause callbacks. hard mode is original C catalog component preview without changing player progression; not Android physical UI/font/raster validation",mode,savePath,error,artwork,progressFile,maskFile;
            public bool ready,independent,mainStopped,bitmapCount,headerSeparated,pressTint,exitRestored,modalTint,pauseFrozen,resumed,continuedOnce,loadedSavedOrder,released,reentered,stockUnchanged,mainUnchanged,coinsUnchanged,hardFixture;
            public int beforeMain,afterMain,beforeCoins,afterCoins,index,total,filled,playRequests;public int[] order;public List<HomeShot> poses=new List<HomeShot>();public string[] screenshots;
        }
        HomeEvidence homeEvidence;EventSystem homeEvents;bool homeEventsEnabled;
        Rect HomeDesignRect(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);var a=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,corners[1]));var b=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,corners[3]));return new Rect(a,b-a);}
        HomeSample HomeNow()=>new HomeSample{skin=app.homeView.preview.Skin,percent=app.homeView.progressText.text,levelCaption=app.homeView.levelText.text,index=app.homeView.LevelIndex,filled=app.homeView.preview.ColoredCount,home=app.homePage.activeSelf,game=app.gamePage.activeSelf,transition=app.HomeTransitioning,clock=app.homeView.preview.SurfaceClock,coins=HomeDesignRect((RectTransform)app.homeView.coinBalance.transform),settings=HomeDesignRect(app.homeView.settingsEntry),previewSize=app.homeView.preview.image.rectTransform.rect.size};
        public void BeginHome(GlitterApp owner,string mode)
        {app=owner;homeEvidence=new HomeEvidence{mode=mode,savePath=GlitterPlayer.SavePath};itemId="20.2";Application.logMessageReceived+=HomeLog;app.HomePlayRequestedObserved+=CountHomePlay;StartCoroutine(ObserveHome());}
        void CountHomePlay()=>homeEvidence.playRequests++;
        void ReleaseHomeObservation(){Application.logMessageReceived-=HomeLog;if(homeEvents!=null)homeEvents.enabled=homeEventsEnabled;if(app!=null)app.HomePlayRequestedObserved-=CountHomePlay;}
        void HomeLog(string message,string stack,LogType type)
        {if(homeEvidence!=null&&string.IsNullOrEmpty(homeEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){homeEvidence.error=message;StopAllCoroutines();Finish();}}
        static byte[] HomePixels(Texture2D texture,bool redOnly)
        {
            var pixels=texture.GetPixels32();int w=texture.width,h=texture.height;var bytes=new byte[w*h*(redOnly?1:4)];for(int y=0;y<h;y++)for(int x=0;x<w;x++){var c=pixels[(h-1-y)*w+x];int i=y*w+x;if(redOnly)bytes[i]=c.r;else{bytes[i*4]=c.r;bytes[i*4+1]=c.g;bytes[i*4+2]=c.b;bytes[i*4+3]=c.a;}}return bytes;
        }
        IEnumerator ObserveHome()
        {
            while(app.State==null)yield return null;homeEvidence.beforeMain=app.Player.currentLevel;homeEvidence.beforeCoins=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};homeEvents=EventSystem.current;homeEventsEnabled=homeEvents.enabled;homeEvents.enabled=false;string skin=homeEvidence.mode=="zero"?"shimmer":homeEvidence.mode=="hard"?"gem":homeEvidence.mode;
            if(app.Player.skin!=skin){app.LoadLevel(app.Player.currentLevel);if(skin=="gem")app.UseGem();else if(skin=="yarn")app.UseYarn();else app.UseShimmer();while(app.SkinSwitching)yield return null;}app.ShowHome();StartCoroutine(Capture());var view=app.homeView;
            if(homeEvidence.mode=="hard")
            {int index=Array.FindIndex(app.Levels,l=>l.IsHard);var state=new GlitterState(GlitterBoard.Load(app.Levels[index].artwork_id),app.Player.Level(app.Levels[index]).order);view.Show(index,state);homeEvidence.hardFixture=view.Hard&&view.hardLevelText.gameObject.activeSelf&&view.hardCaption.gameObject.activeSelf&&!view.levelText.gameObject.activeSelf;captureQueue.Enqueue("original-C-hard-preview");yield return null;}
            else
            {
                homeEvidence.index=app.LevelIndex;homeEvidence.artwork=app.Levels[app.LevelIndex].artwork_id;homeEvidence.order=app.State.Order.ToArray();homeEvidence.filled=app.State.Visible;homeEvidence.total=app.State.Board.Total;homeEvidence.ready=view.Ready&&app.homePage.activeSelf;homeEvidence.independent=view.preview.ProgressTexture!=app.board.image.texture&&view.preview.PreviewMaterial!=app.board.DisplayMaterial;homeEvidence.mainStopped=!app.board.enabled;homeEvidence.bitmapCount=view.preview.ColoredCount==app.State.Visible;homeEvidence.headerSeparated=!HomeDesignRect((RectTransform)view.coinBalance.transform).Overlaps(HomeDesignRect(view.settingsEntry));homeEvidence.progressFile="work/glitter-pixel/verification/20-home-"+homeEvidence.mode+"-progress.rgba";homeEvidence.maskFile="work/glitter-pixel/verification/20-home-"+homeEvidence.mode+"-mask.r8";File.WriteAllBytes(homeEvidence.progressFile,HomePixels(view.preview.ProgressTexture,false));File.WriteAllBytes(homeEvidence.maskFile,HomePixels(view.preview.ColoredMask,true));yield return new WaitForSecondsRealtime(.15f);captureQueue.Enqueue("home-"+skin);yield return null;
                var pointer=new PointerEventData(homeEvents){button=PointerEventData.InputButton.Left};ExecuteEvents.Execute(view.previewButton.gameObject,pointer,ExecuteEvents.pointerDownHandler);var press=view.previewButton.GetComponent<GlitterHomePreviewPress>();homeEvidence.pressTint=press.graphics.All(g=>Mathf.Abs(g.color.r-.96f)<.0001f);captureQueue.Enqueue("preview-pressed");yield return null;ExecuteEvents.Execute(view.previewButton.gameObject,pointer,ExecuteEvents.pointerExitHandler);ExecuteEvents.Execute(view.previewButton.gameObject,pointer,ExecuteEvents.pointerUpHandler);homeEvidence.exitRestored=press.graphics.All(g=>g.color==Color.white);
                app.OpenSettings();ExecuteEvents.Execute(view.previewButton.gameObject,pointer,ExecuteEvents.pointerDownHandler);homeEvidence.modalTint=app.Modal&&press.graphics.All(g=>g.color==Color.white);while(app.preferencesView.SettingsState==1)yield return null;captureQueue.Enqueue("home-settings");yield return null;app.CloseSettings();while(app.Modal)yield return null;
                if(skin=="shimmer"&&homeEvidence.filled>0){float clock=view.preview.SurfaceClock;app.gameObject.BroadcastMessage("OnApplicationPause",true,SendMessageOptions.DontRequireReceiver);yield return new WaitForSecondsRealtime(.12f);homeEvidence.pauseFrozen=view.preview.SurfaceClock==clock;app.gameObject.BroadcastMessage("OnApplicationPause",false,SendMessageOptions.DontRequireReceiver);yield return new WaitForSecondsRealtime(.12f);homeEvidence.resumed=view.preview.SurfaceClock>clock;}
                view.playButton.onClick.Invoke();view.playButton.onClick.Invoke();while(app.homePage.activeSelf)yield return null;homeEvidence.continuedOnce=homeEvidence.playRequests==1&&app.gamePage.activeSelf&&app.LevelIndex==homeEvidence.index;homeEvidence.loadedSavedOrder=app.State.Order.SequenceEqual(homeEvidence.order);homeEvidence.released=view.preview.ProgressTexture==null&&view.preview.PreviewMaterial==null;captureQueue.Enqueue("continued-game");yield return null;app.ShowHome();yield return null;homeEvidence.reentered=view.Ready&&view.preview.ColoredCount==homeEvidence.filled;captureQueue.Enqueue("reentered-home");yield return null;
            }
            homeEvidence.afterMain=app.Player.currentLevel;homeEvidence.afterCoins=app.Player.coins;homeEvidence.mainUnchanged=homeEvidence.afterMain==homeEvidence.beforeMain;homeEvidence.coinsUnchanged=homeEvidence.afterCoins==homeEvidence.beforeCoins;homeEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});finishing=true;
        }
    }
}
#endif
