#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterProgressArrival
    {public int visibleBefore,total;public int[] cells;public Vector2[] sources;public int[] milestoneCells;public Vector2[] milestoneSources;}
    public sealed partial class GlitterApp
    {public event Action<GlitterProgressArrival> ProgressArrivalObserved;}
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class ProgressSample
        {
            public float time,progress,displayed,from,age;public int count,visible,reached,lit,deferred,ribbons,particles;
            public bool animating;public float[] pulses;public ProgressTrail[] trails;
        }
        [Serializable] class ProgressTrail {public int index;public Vector2 source,target,control,head;public float age,length,scale;public bool arrived;}
        [Serializable] class ProgressShot {public string name;public ProgressSample sample;public Vector2[] vertices;public Color[] colors;}
        [Serializable] class ProgressEvidence
        {
            public string scope="18.5 genuine catalogB level11, leave group0 unfinished; real fills into 30/60/90; pause at first flight, natural second/third arrivals; copied profile and Editor callbacks, not physical Android",savePath,error;
            public int mainBefore,mainAfter,coinsBefore,coinsAfter,worldParticlesMax,localParticlesMax;
            public bool firstDeferred,pausedCleared,pausedSettled,resumedNoOldFlight,secondDeferred,secondArrived,thirdDeferred,thirdArrived,ended,stockUnchanged;
            public List<ProgressSample> samples=new List<ProgressSample>();public List<ProgressShot> poses=new List<ProgressShot>();public List<GlitterProgressArrival> arrivals=new List<GlitterProgressArrival>();public string[] screenshots;
        }
        ProgressEvidence progressEvidence;bool progressSampling,progressFillFinished;
        ProgressShot ProgressFrame(string name)
        {
            var mesh=app.progressRibbons.canvasRenderer.GetMesh();var rect=app.progressRibbons.rectTransform;return new ProgressShot{name=name,sample=ProgressNow(),vertices=mesh==null?Array.Empty<Vector2>():mesh.vertices.Select(v=>app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(v)))).ToArray(),colors=mesh==null?Array.Empty<Color>():mesh.colors};
        }
        ProgressSample ProgressNow()
        {
            var view=app.progressView;var type=typeof(GlitterStageProgress);const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;int particles=0,world=0,local=0;
            foreach(var slot in app.progressRibbons.effects)if(slot.active)foreach(var emitter in slot.flight.Concat(slot.arrival)){particles+=emitter.AliveCount;if(emitter.preset.localCoords)local+=emitter.AliveCount;else world+=emitter.AliveCount;}
            progressEvidence.worldParticlesMax=Math.Max(progressEvidence.worldParticlesMax,world);progressEvidence.localParticlesMax=Math.Max(progressEvidence.localParticlesMax,local);
            return new ProgressSample{time=Time.unscaledTime-started,progress=view.Progress,displayed=view.Displayed,from=(float)type.GetField("from",flags).GetValue(view),age=(float)type.GetField("age",flags).GetValue(view),animating=view.Animating,count=app.State.Count,visible=app.State.Visible,reached=view.ReachedMask,lit=view.LitMask,deferred=view.DeferredMask,ribbons=app.Ribbons.Count,particles=particles,pulses=(float[])view.Pulses.Clone(),trails=app.Ribbons.Select(t=>new ProgressTrail{index=t.index,source=t.source,target=t.target,control=t.control,head=t.Point(t.length*GlitterRibbon.Ease(t.age/.7f)),age=t.age,length=t.length,scale=t.scale,arrived=t.arrived}).ToArray()};
        }
        public void BeginProgress(GlitterApp owner)
        {app=owner;progressEvidence=new ProgressEvidence{savePath=GlitterPlayer.SavePath};itemId="18.5";Application.logMessageReceived+=ProgressLog;StartCoroutine(ObserveProgress());}
        void ProgressLog(string message,string stack,LogType type)
        {if(progressEvidence!=null&&string.IsNullOrEmpty(progressEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){progressEvidence.error=message;StopAllCoroutines();Finish();}}
        void RecordProgressArrival(GlitterProgressArrival item)=>progressEvidence.arrivals.Add(item);
        IEnumerator FillProgress(float ratio)
        {
            while(app.State.Count<Mathf.CeilToInt(app.State.Board.Total*ratio))
            {
                int cell=app.State.Board.Pixels.Skip(1).SelectMany(p=>p).First(app.State.CanFill),group=app.State.Board.Groups[cell];if(app.Selected!=group)app.SelectGroup(group,true);app.Tap(app.board.ScreenCenter(cell));yield return null;
            }
            while(app.State.Visible<app.State.Count)yield return null;
            progressFillFinished=true;
        }
        IEnumerator ObserveProgress()
        {
            while(app.State==null)yield return null;progressEvidence.mainBefore=app.Player.currentLevel;progressEvidence.coinsBefore=app.Player.coins;int[] stock={app.Player.hints,app.Player.bombs,app.Player.magic};app.LoadLevel(10);IsolateGuideInput();app.UseGem();app.ProgressArrivalObserved+=RecordProgressArrival;started=Time.unscaledTime;StartCoroutine(Capture());progressSampling=true;captureQueue.Enqueue("initial");
            progressFillFinished=false;StartCoroutine(FillProgress(.31f));while(!app.Ribbons.Any(t=>t.index==0))yield return null;progressEvidence.firstDeferred=(app.progressView.DeferredMask&1)!=0&&(app.progressView.LitMask&1)==0;captureQueue.Enqueue("first-deferred");
            while(app.Ribbons.First(t=>t.index==0).age<.25f)yield return null;captureQueue.Enqueue("first-flight-middle");yield return null;app.gameObject.SendMessage("OnApplicationPause",true,SendMessageOptions.RequireReceiver);progressEvidence.pausedCleared=app.Ribbons.Count==0&&app.progressRibbons.effects.All(e=>!e.active);progressEvidence.pausedSettled=(app.progressView.LitMask&1)!=0&&app.progressView.DeferredMask==0;captureQueue.Enqueue("pause-settled");yield return new WaitForSecondsRealtime(.12f);app.gameObject.SendMessage("OnApplicationPause",false,SendMessageOptions.RequireReceiver);yield return null;progressEvidence.resumedNoOldFlight=app.Ribbons.Count==0;
            while(!progressFillFinished)yield return null;progressFillFinished=false;StartCoroutine(FillProgress(.63f));while(!app.Ribbons.Any(t=>t.index==1))yield return null;progressEvidence.secondDeferred=(app.progressView.DeferredMask&2)!=0&&(app.progressView.LitMask&2)==0;captureQueue.Enqueue("second-deferred");while(app.Ribbons.First(t=>t.index==1).age<.35f)yield return null;captureQueue.Enqueue("second-flight-middle");while((app.progressView.LitMask&2)==0)yield return null;progressEvidence.secondArrived=(app.progressView.DeferredMask&2)==0&&app.progressView.Pulses[1]>0;captureQueue.Enqueue("second-arrived");yield return null;
            while(!progressFillFinished)yield return null;progressFillFinished=false;StartCoroutine(FillProgress(.91f));while(!app.Ribbons.Any(t=>t.index==2))yield return null;progressEvidence.thirdDeferred=(app.progressView.DeferredMask&4)!=0&&(app.progressView.LitMask&4)==0;captureQueue.Enqueue("third-deferred");while(app.Ribbons.First(t=>t.index==2).age<.4f)yield return null;captureQueue.Enqueue("third-flight-middle");while((app.progressView.LitMask&4)==0)yield return null;progressEvidence.thirdArrived=(app.progressView.DeferredMask&4)==0&&app.progressView.Pulses[2]>0;captureQueue.Enqueue("third-arrived");yield return null;while(!progressFillFinished)yield return null;
            while(app.Ribbons.Count>0||app.progressRibbons.effects.Any(e=>e.active)||app.progressView.Pulses.Any(p=>p>0))yield return null;progressEvidence.ended=app.progressView.LitMask==7&&app.progressView.DeferredMask==0&&!app.State.Complete;captureQueue.Enqueue("settled");progressSampling=false;progressEvidence.mainAfter=app.Player.currentLevel;progressEvidence.coinsAfter=app.Player.coins;progressEvidence.stockUnchanged=stock.SequenceEqual(new[]{app.Player.hints,app.Player.bombs,app.Player.magic});app.SaveProgress();yield return null;finishing=true;
        }
    }
}
#endif
