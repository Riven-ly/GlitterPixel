using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterFloatingHint : MonoBehaviour
    {
        public enum Phase {Cooldown,Entering,Visible,Exiting,Disabled}
        public GlitterApp app;
        public RectTransform card,icon;
        public GlitterFloatingGraphic ring;
        public Phase CurrentPhase {get;private set;}=Phase.Disabled;
        public float VisibleElapsed {get;private set;}
        public float PhaseElapsed {get;private set;}
        public string ShownProgress=>string.Join(",",seen.Select(p=>p.ToString("0.####",CultureInfo.InvariantCulture)));
        public int PendingProgressCount=>pending.Count;
        readonly List<float> seen=new List<float>(),pending=new List<float>(),covered=new List<float>();
        List<float> points;
        GlitterLevelSave record;
        int attempt;
        float cooldown,afterExit,exitIconScale=1;
        bool gameplay;
        static long UnixMs=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        static List<float> Parse(string text)
        {
            var result=new List<float>();if(string.IsNullOrWhiteSpace(text)||text.Length>1024)return result;
            foreach(string part in text.Split(','))
            {
                if(!float.TryParse(part.Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out float point)||float.IsNaN(point)||float.IsInfinity(point)||point<=0||point>=100)return new List<float>();
                point=Mathf.Round(point*10000)/10000;if(point<=0||point>=100)return new List<float>();if(!result.Contains(point))result.Add(point);
            }
            result.Sort();return result;
        }
        bool Unlocked=>gameplay&&app.Player.currentLevel+1>=Mathf.Max(1,app.Config.unlockRDBoosterB)&&Math.Max(app.Player.currentLevel+1,app.LevelIndex+1)>=app.Config.HintUnlockLevel;
        bool CanEnter=>Unlocked&&app.gamePage.activeInHierarchy&&!app.Modal&&!app.ToolTutorialActive&&!app.State.Complete&&!app.Completing;
        public void Initialize(GlitterLevelSave save,bool actualGameplay)
        {
            FlushCovered();record=save;attempt=save.replayCount;gameplay=actualGameplay;seen.Clear();pending.Clear();covered.Clear();PhaseElapsed=VisibleElapsed=0;points=Parse(app.Config.RDTipBoosterProgressB);
            if(save.floatingAttempt==save.replayCount)seen.AddRange(Parse(save.floatingSeen));
            CurrentPhase=Phase.Disabled;card.gameObject.SetActive(false);
            if(!Unlocked)return;
            RefreshProgress();float initial=Mathf.Max(0,(app.Player.floatingAvailableUnixMs-UnixMs)/1000f);StartCooldown(initial);
        }
        void Persist(IEnumerable<float> additions)
        {
            foreach(float point in additions)if(!seen.Contains(point))seen.Add(point);seen.Sort();
            record.floatingAttempt=attempt;record.floatingSeen=string.Join(",",seen.Select(p=>p.ToString("0.####",CultureInfo.InvariantCulture)));app.Player.Save();
        }
        void FlushCovered(){if(covered.Count==0)return;Persist(covered);covered.Clear();}
        public void RefreshProgress()
        {
            if(record==null||points==null)return;pending.Clear();float percent=app.State.Progress*100;
            foreach(float point in points)if(percent+.000001f>=point&&!seen.Contains(point)&&!covered.Contains(point))pending.Add(point);
            if((CurrentPhase==Phase.Entering||CurrentPhase==Phase.Visible)&&CanEnter){covered.AddRange(pending);pending.Clear();}
        }
        public void Tick(float delta)
        {
            if(CurrentPhase==Phase.Disabled)return;
            if(!Unlocked||app.State.Complete){FlushCovered();CurrentPhase=Phase.Disabled;card.gameObject.SetActive(false);return;}
            FlushCovered();
            if(CurrentPhase!=Phase.Cooldown&&!CanEnter){card.gameObject.SetActive(false);return;}
            if(CurrentPhase!=Phase.Cooldown){card.gameObject.SetActive(true);RefreshProgress();}
            PhaseElapsed+=delta;
            switch(CurrentPhase)
            {
                case Phase.Cooldown:
                    if(PhaseElapsed>=cooldown&&pending.Count>0&&covered.Count==0&&CanEnter)
                    {Persist(pending);pending.Clear();CurrentPhase=Phase.Entering;PhaseElapsed=VisibleElapsed=0;card.gameObject.SetActive(true);Apply(-112,1,0);}
                    break;
                case Phase.Entering:
                    float entry=Mathf.Clamp01(PhaseElapsed/.5f);Apply(Mathf.Lerp(-112,0,entry),1,0);
                    if(entry>=1){CurrentPhase=Phase.Visible;PhaseElapsed=VisibleElapsed=0;}
                    break;
                case Phase.Visible:
                    VisibleElapsed+=delta;float pulse=VisibleElapsed%.9f;
                    float scale=pulse<=.45f?Mathf.Lerp(1,1.2f,pulse/.45f):Mathf.Lerp(1.2f,1,(pulse-.45f)/.45f);
                    Apply(0,scale,Mathf.Clamp01(VisibleElapsed/Mathf.Max(1,app.Config.RDTipBoostertimeB)));
                    if(VisibleElapsed>=Mathf.Max(1,app.Config.RDTipBoostertimeB))StartExit(app.Config.RDTipBoosterCDB);
                    break;
                case Phase.Exiting:
                    float exit=Mathf.Clamp01(PhaseElapsed/.3f);Apply(Mathf.Lerp(0,-112,exit),Mathf.Lerp(exitIconScale,1,exit),ring.progress);
                    if(exit>=1)StartCooldown(afterExit);
                    break;
            }
        }
        void Apply(float offset,float scale,float progress)
        {
            var viewport=app.board.viewport;var rect=viewport.rect;var top=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,viewport.TransformPoint(new Vector3(rect.xMin,rect.yMax,0)))).y;
            card.anchoredPosition=new Vector2(18+offset,-top-18);card.localScale=Vector3.one;icon.localScale=Vector3.one*scale;ring.progress=progress;ring.SetVerticesDirty();
        }
        void StartCooldown(float seconds)
        {
            CurrentPhase=Phase.Cooldown;PhaseElapsed=0;cooldown=Mathf.Max(0,seconds);app.Player.floatingAvailableUnixMs=UnixMs+(long)Math.Round(cooldown*1000);app.Player.Save();
            card.gameObject.SetActive(false);Apply(-112,1,0);
        }
        void StartExit(float seconds)
        {if(CurrentPhase==Phase.Exiting||CurrentPhase==Phase.Disabled)return;CurrentPhase=Phase.Exiting;PhaseElapsed=0;afterExit=Mathf.Max(0,seconds);exitIconScale=icon.localScale.x;}
        public void Claim()
        {
            if(CurrentPhase!=Phase.Visible||!CanEnter)return;
            float repeat=Mathf.Max(0,Mathf.Max(1,app.Config.RDTipBoostertimeB)-VisibleElapsed)+Mathf.Max(0,app.Config.RDTipBoosterCDB);
            int amount=Mathf.Max(1,app.Config.RDTipBoosteramountB);app.Click();StartExit(repeat);app.ClaimTool("hint",amount);
        }
        public void LeaveLevel(){FlushCovered();CurrentPhase=Phase.Disabled;card.gameObject.SetActive(false);}
    }
}
