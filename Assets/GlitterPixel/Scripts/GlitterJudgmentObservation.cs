#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterJudgmentEntry {public int group,value;}
    [Serializable] public sealed class GlitterJudgmentTrace
    {
        public string op,tool,fingerprint;
        public int group,combo,count,tier,selected,componentGroup,componentCount;
        public bool manual;
        public int[] before,after,totals,groups;
        public GlitterOnePassSnapshot restore,onePass;
        public GlitterJudgmentEntry[] completedCounts,completedTiers;
    }
    public sealed partial class GlitterApp
    {
        public event Action<GlitterJudgmentTrace> JudgmentObserved;
        void ObserveJudgment(string op,int group=-1,bool manual=false,string tool="",int count=0,int tier=0,int[] before=null,int[] groups=null,GlitterOnePassSnapshot restore=null)
        {
            if(JudgmentObserved==null)return;
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var type=typeof(GlitterJudgmentStreak);
            GlitterJudgmentEntry[] Entries(string field)=>((Dictionary<int,int>)type.GetField(field,flags).GetValue(judgmentComponents)).OrderBy(p=>p.Key).Select(p=>new GlitterJudgmentEntry{group=p.Key,value=p.Value}).ToArray();
            JudgmentObserved(new GlitterJudgmentTrace{op=op,tool=tool,fingerprint=Levels[LevelIndex].CacheFingerprint,group=group,manual=manual,count=count,tier=tier,combo=combo,selected=Selected,before=before,after=(int[])State.GroupCount.Clone(),totals=State.Board.Pixels.Select(p=>p.Count).ToArray(),groups=groups,restore=restore,onePass=levelSave.onePass,componentGroup=(int)type.GetField("group",flags).GetValue(judgmentComponents),componentCount=(int)type.GetField("count",flags).GetValue(judgmentComponents),completedCounts=Entries("completedCounts"),completedTiers=Entries("completedTiers")});
        }
    }
    public sealed partial class GlitterFillObservation
    {
        [Serializable] class JudgmentEvidence
        {
            public string scope="18.3 actual catalogB level11 manual components, pending tier persistence, interrupted selection and genuine magic callback; copied save; Editor callbacks, not physical GUI/18.4 visuals",savePath,error;
            public int level=10,mainBefore,mainAfter,hintsBefore,hintsAfter,magicBefore,magicAfter;
            public bool pinnedTiers,manualEmptyKeptCombo,partialResetGlobal,arrivalTiersPreserved,interruptedFiveNotJudged,toolNotJudged,reloadedActiveGroup;
            public List<GlitterJudgmentTrace> steps=new List<GlitterJudgmentTrace>();
        }
        JudgmentEvidence judgmentEvidence;
        public void BeginJudgment(GlitterApp owner)
        {app=owner;judgmentEvidence=new JudgmentEvidence{savePath=GlitterPlayer.SavePath};itemId="18.3";Application.logMessageReceived+=JudgmentLog;StartCoroutine(ObserveJudgmentSequence());}
        void JudgmentLog(string message,string stack,LogType type)
        {if(judgmentEvidence!=null&&string.IsNullOrEmpty(judgmentEvidence.error)&&(type==LogType.Exception||type==LogType.Error)&&stack.Contains("GlitterPixel")){judgmentEvidence.error=message;finishing=true;}}
        void RecordJudgment(GlitterJudgmentTrace step)=>judgmentEvidence.steps.Add(step);
        void JudgmentTap(int group)
        {int cell=app.State.Board.Pixels[group].First(app.State.CanFill);app.Tap(app.board.ScreenCenter(cell));}
        void FinishJudgmentGroup(int group)
        {while(!app.State.IsComplete(group))JudgmentTap(group);}
        IEnumerator ObserveJudgmentSequence()
        {
            while(app.State==null)yield return null;
            judgmentEvidence.mainBefore=app.Player.currentLevel;judgmentEvidence.hintsBefore=app.Player.hints;judgmentEvidence.magicBefore=app.Player.magic;app.JudgmentObserved+=RecordJudgment;app.LoadLevel(10);IsolateGuideInput();started=Time.unscaledTime;StartCoroutine(Capture());
            app.SelectGroup(4,true);FinishJudgmentGroup(4);app.SelectGroup(3,true);judgmentEvidence.manualEmptyKeptCombo=FirstField<int>("combo")==1;FinishJudgmentGroup(3);
            var pending=judgmentEvidence.steps.Last();judgmentEvidence.pinnedTiers=pending.completedTiers.Any(p=>p.group==4&&p.value==1)&&pending.completedTiers.Any(p=>p.group==3&&p.value==2);
            app.SelectGroup(6,true);for(int i=0;i<8;i++)JudgmentTap(6);app.SelectGroup(5,true);judgmentEvidence.partialResetGlobal=FirstField<int>("combo")==0;
            while(app.State.Visible<app.State.Count)yield return null;
            judgmentEvidence.arrivalTiersPreserved=judgmentEvidence.steps.Any(s=>s.op=="arrive"&&s.group==4&&s.count==10&&s.tier==1&&s.combo==0)&&judgmentEvidence.steps.Any(s=>s.op=="arrive"&&s.group==3&&s.count==11&&s.tier==2&&s.combo==0);
            app.SelectGroup(6,true);FinishJudgmentGroup(6);while(app.State.Visible<app.State.Count)yield return null;
            judgmentEvidence.interruptedFiveNotJudged=judgmentEvidence.steps.Any(s=>s.op=="arrive"&&s.group==6&&s.count==5&&s.tier==0);
            app.SelectGroup(5,true);JudgmentTap(5);app.SaveProgress();app.LoadLevel(10);judgmentEvidence.reloadedActiveGroup=app.Selected==5;
            while(FirstField<int>("feedbacks")>0||app.board.HasGroupFeedback||app.board.Moving)yield return null;
            app.Magic();app.Tap(app.board.ScreenCenter(app.State.Board.Pixels[5].First(app.State.CanFill)));while(app.Armed.Length>0||app.State.Visible<app.State.Count)yield return null;
            judgmentEvidence.toolNotJudged=judgmentEvidence.steps.Any(s=>s.op=="fill"&&s.tool=="magic")&&judgmentEvidence.steps.Any(s=>s.op=="arrive"&&s.group==5&&s.count==0&&s.tier==0);
            judgmentEvidence.mainAfter=app.Player.currentLevel;judgmentEvidence.hintsAfter=app.Player.hints;judgmentEvidence.magicAfter=app.Player.magic;app.SaveProgress();finishing=true;
        }
    }
}
#endif
