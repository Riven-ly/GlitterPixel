using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        public event Action ColorCompleted;
        readonly Dictionary<int,long> operationByCell=new Dictionary<int,long>();
        readonly Dictionary<long,Vector2> requestSources=new Dictionary<long,Vector2>();
        readonly Dictionary<int,bool> arrivalEffects=new Dictionary<int,bool>();
        readonly Dictionary<int,Vector2> colorRewardSources=new Dictionary<int,Vector2>();
        readonly HashSet<int> arrivingGroups = new HashSet<int>();
        readonly Dictionary<int,int> shimmerJudgmentTiers = new Dictionary<int,int>();
        const int OpeningGemBatchLimit = 48;
        const float OpeningGemLaunchWindow = .65f;
        public bool TryTakeColorRewardSource(int group,out Vector2 source)
        {
            source=Vector2.zero;
            if(silentPresentation||!isActiveAndEnabled)return false;
            if(!colorRewardSources.TryGetValue(group,out source))source=PaletteSource(group);
            colorRewardSources.Remove(group);return true;
        }
        bool Pending(int cell)=>operationByCell.ContainsKey(cell)&&!State.Arrived[cell];
        void Fill(int seed, Vector2 source)
        {
            long request=--nextRequestId;requestSources[request]=source;
            if(!session.TryFill(seed,"",request))requestSources.Remove(request);
        }
        void OnFillCommitted(GlitterFillCommitted message)
        {
            if(message.SessionId!=session.SessionId||silentPresentation)return;
            ClearDoubleTap();NavigationFill();if(!firstNextPending)DismissFirstNext();
            Vector2 source=requestSources.TryGetValue(message.RequestId,out var requested)?requested:toolSourceScreen;
            requestSources.Remove(message.RequestId);var targets=message.Targets.ToList();int group=message.Group;
            foreach(int cell in targets){operationByCell[cell]=message.OperationId;pendingFillSources[cell]=source;}
            foreach(int committedGroup in targets.Select(i=>(int)State.Board.Groups[i]).Distinct())NavigationGroupCommitted(committedGroup);
            board.MarkDirty();if(tutorialPhase==3)CompleteFirstTutorial();
            if(message.Tool=="magic")
            {if(session.AutoSwitch&&State.IsComplete(group)&&Selected!=group)SelectGroup(group,false);Arrive(targets,false,source);return;}
            if(message.Tool=="bomb")
            {
                if(session.AutoSwitch){var complete=targets.Select(i=>(int)State.Board.Groups[i]).Where(State.IsComplete).ToList();if(complete.Count>0&&Selected!=complete.Max())SelectGroup(complete.Max(),false);}
                var origin=State.Board.Cell(message.Seed);GlitterBombOrder.Sort(targets,State.Board,origin);
                bombWaves.Add(new GlitterBombWave{origin=origin,cells=targets,started=Time.unscaledTime,source=source});return;
            }
            if(session.Skin=="yarn"||session.Skin=="gem"&&session.GemVariant=="multiline")ScheduleThreads(GlitterRules.OrderPath(State.Board,targets,message.Seed),group);
            else ScheduleFlights(targets,group);
        }
        void Acknowledge(List<int> cells)
        {
            // Each arrival retains the operation that committed it, even when animations overlap.
            foreach(var batch in cells.Where(Pending).Distinct().GroupBy(cell=>operationByCell[cell]).ToArray())
                session.AcknowledgeArrival(session.SessionId,batch.Key,batch.ToArray());
        }
        void OnFillArrived(GlitterFillArrived message)
        {
            if(message.SessionId!=session.SessionId)return;
            var cells=message.Cells.ToList();
            if(!silentPresentation)
            {
                arrivingGroups.Clear();
                foreach (int cell in cells) arrivingGroups.Add(State.Board.Groups[cell]);
                foreach(int group in arrivingGroups)
                    if(!State.Hidden[group]&&State.VisibleCount[group]>=State.Board.Pixels[group].Count)
                        colorRewardSources[group]=PaletteSource(group);
            }
            foreach(int cell in cells){operationByCell.Remove(cell);if(!silentPresentation)board.OnArrival(cell,arrivalEffects.TryGetValue(cell,out var effect)?effect:session.Skin!="shimmer");arrivalEffects.Remove(cell);}
            if(silentPresentation)return;
            board.NotifyArrivals(cells);float now=Time.unscaledTime;
            if(now-lastPlaced>=.04f){if(session.Skin!="yarn")PlaySound("assets/audio/sfx/gem_land",.7f);lastPlaced=now;}
            ProgressArrived(cells);
            foreach (int group in arrivingGroups) UpdatePaletteItem(group);
            progressView.SetProgress(State.Progress,true,.12f);
        }
        void OnColorCompleted(GlitterColorCompleted message)
        {
            int group=message.Group;
            colorRewardSources.Remove(group);
            if(silentPresentation)return;
            paletteItems[group].BeginRemoval();
            UpdatePaletteState();
            if(session.AutoSwitch&&Selected==group)StartCoroutine(AutoSelect(group,selectionGeneration,generation));
            else if(Selected==group)session.SelectGroup(-1,false);
            int tier = Mathf.Max(1, message.JudgmentTier);
            if (session.Skin == "shimmer") shimmerJudgmentTiers[group] = tier;
            else PlayColorJudgment(tier);
            feedbacks++;
            StartCoroutine(GroupFeedbackSequence(group,generation,feedbackGeneration));
            StartCoroutine(RemovePaletteLater(generation));
            ColorCompleted?.Invoke();
        }
        void PlayColorJudgment(int tier)
        {
            judgmentFeedback.Play(tier);
            PlaySound("assets/audio/sfx/judgment/fb_v0" + Mathf.Min(tier, 6), .75f);
        }
        void OnShimmerGroupStarted(int group)
        {
            if (shimmerJudgmentTiers.TryGetValue(group, out int tier))
            {
                shimmerJudgmentTiers.Remove(group);
                PlayColorJudgment(tier);
            }
            PlaySound("assets/audio/sfx/color_complete",1.05f);
        }
        void OnBoardFilled()
        {if(silentPresentation||Completing||!isActiveAndEnabled)return;Completing=true;StartCoroutine(CompleteLevel(generation));}
        void ClearVisualFlights()
        {Flights.Clear();Threads.Clear();bombWaves.Clear();colorRewardSources.Clear();shimmerJudgmentTiers.Clear();if(shimmerFill!=null)shimmerFill.Clear();if(effects!=null)effects.ClearToolImpacts();audioFeedback?.StopLoop();audioFeedback?.StopTool();audioFeedback?.StopCompletion();yarnLoop=false;nextFlightSequence=0;nextGemLane=0;}
        string visualVariant="";
        void UpdateVisualFrames()
        {
            visualVariant=session.GemVariant;var frame=GlitterBoardVisualFrame.Capture(board,CanvasScale,visualVariant);
            foreach(var strand in Threads)if(paletteItems[strand.group].ThreadOrigin(out var origin))strand.lastOrigin=origin;
            if(flightGraphics!=null)foreach(var graphic in flightGraphics)if(graphic!=null)graphic.Present(frame,Flights,Threads);
            shimmerFill.Present(frame);effects.Present(frame,presentingId,ToolAge,toolCell>=0?DesignPoint(frame.ScreenCenter(toolCell)):Vector2.zero);
        }
        public void SelectGroup(int group,bool manual)=>SelectGroupCore(group,manual,false,false);
        void SelectGroupCore(int group,bool manual,bool fromDoubleTap,bool preserveHint)
        {
            if(manual&&levelStartGuidesHeld)return;
            if(manual&&!fromDoubleTap){ReserveDoubleHandoff(true);if(ForcedDoubleGuide)return;}
            if(group<0||group>=State.Board.Pixels.Length||(State.Hidden[group]&&!paletteItems[group].Removing)||Modal||Completing)return;
            if(tutorialPhase>0&&(tutorialPhase!=1||group!=guideGroup))return;
            selectionGeneration++;ClearDoubleTap();if(!preserveHint)board.ClearHint();
            if(manual)
            {
                if(board.IsHintMove){hintGeneration++;CancelHint();board.CancelMove();}
                CancelTool();DismissFirstNext();pendingAutoGroup=-1;Click();
            }
            session.SelectGroup(group,manual);Selected=board.Selected=session.Selected;board.MarkDirty();EnsurePaletteVisible(group);
            NavigationSelection(manual,fromDoubleTap);
            if(tutorialPhase==1&&manual)BeginTutorialFocus(group);
        }
        public void Tap(Vector2 screen,bool allowDoubleTap=true)
        {
            LastInteraction=Time.unscaledTime;if(InputBlocked)return;
            ReserveDoubleHandoff(true);if(ForcedDoubleGuide){HandleForcedDoubleTap(screen,allowDoubleTap);return;}
            var p=board.ScreenCell(screen);int rawIndex=State.Board.Index(p.x,p.y);
            if(tutorialPhase>0){ClearDoubleTap();if(tutorialPhase!=3)return;}
            if(Armed.Length>0)
            {
                int resolved=ResolveToolTutorialTarget(Armed,screen,rawIndex);if(resolved!=rawIndex&&resolved>=0)screen=board.ScreenCenter(resolved);
                if(State.CanFill(resolved))StartTool(Armed,resolved,screen);return;
            }
            if(p.x< -1||p.y< -1||p.x>State.Board.Width||p.y>State.Board.Height){ClearDoubleTap();return;}
            p.x=Mathf.Clamp(p.x,0,State.Board.Width-1);p.y=Mathf.Clamp(p.y,0,State.Board.Height-1);
            int i=State.Board.Index(p.x,p.y);
            if(Selected>=0)
            {
                int target=i;
                if(!State.CanFill(target)||State.Board.Groups[target]!=Selected)target=GlitterRules.Nearest(State,p,Selected,board.Zoom);
                if(State.CanFill(target)&&State.Board.Groups[target]==Selected)
                {
                    Fill(target,screen);ClearDoubleTap();return;
                }
            }
            if(tutorialPhase==3)return;
            i=rawIndex;if(!State.CanFill(i)||!allowDoubleTap){ClearDoubleTap();return;}
            float now=GlitterTouchInput.UnscaledTime;
            float pressTime=boardInput.PointerActive?boardInput.PointerDownTime:now;
            if(doubleTime>=0&&pressTime>=doubleTime&&pressTime-doubleTime<DoubleTapInterval&&(screen-doublePosition).magnitude<=48*CanvasScale&&State.Board.Groups[i]!=Selected)
            {int group=State.Board.Groups[i];SelectGroupCore(group,true,true,true);if(Selected==group)NavigationDoubleSelected();ClearDoubleTap();return;}
            doubleTime=now;doublePosition=screen;
        }
        void ScheduleFlights(List<int> targets,int group)
        {
            int n=Math.Min(targets.Count,2000);float interval=GlitterRules.GemInterval(n);int batch=Mathf.Clamp(Mathf.CeilToInt(n*interval/2.7f),1,n);
            float start=Time.unscaledTime;Vector2 source=PaletteSource(group);Color color=State.Board.GroupColors[group];
            float size=paletteItems[group].iconRoot.rect.width*Mathf.Abs(paletteItems[group].iconRoot.localScale.x);
            if(session.Skin=="shimmer")
            {
                shimmerFill.Schedule(targets,n,group,start,interval,batch,source,size,color);ScheduleTail(targets,n,start+((n-1)/batch)*interval+.3f,group);return;
            }
            if (LevelIndex < 10 && targets.Count > OpeningGemBatchLimit)
            {
                // One flying gem leads each batch of cells in the fill traversal order.
                int batchSize = Mathf.CeilToInt(targets.Count / (float)OpeningGemBatchLimit);
                for (int offset = 0; offset < targets.Count; offset += batchSize)
                {
                    var cells = targets.GetRange(offset, Math.Min(batchSize, targets.Count - offset));
                    Flights.Add(new GlitterFlight
                    {
                        cell = cells[0], group = group, arrivalBatch = cells, sequence = nextFlightSequence++,
                        launch = start + OpeningGemLaunchWindow * offset / targets.Count,
                        source = source, size = size, color = color
                    });
                }
                return;
            }
            for(int j=0;j<n;j++)Flights.Add(new GlitterFlight{cell=targets[j],group=group,sequence=nextFlightSequence++,launch=start+(j/batch)*interval,source=source,size=size,color=color});
            ScheduleTail(targets,n,start+((n-1)/batch)*interval+.3f,group);
        }
        void ScheduleThreads(List<int> targets,int group)
        {
            int n=Math.Min(targets.Count,2000);bool yarn=session.Skin=="yarn";float interval=yarn?GlitterRules.PathInterval(n,true):GlitterRules.GemInterval(n);
            int capacity=Mathf.FloorToInt(2.7f/Mathf.Max(interval,.001f)+.000001f)+1;
            int threadCount=Mathf.CeilToInt((float)n/capacity),chunk=Mathf.CeilToInt((float)n/threadCount);float now=Time.unscaledTime;
            var request=new GlitterThreadRequest{group=group,remaining=n,overflow=targets.Skip(n).ToList()};
            float sourceSize=paletteItems[group].iconRoot.rect.width*Mathf.Abs(paletteItems[group].iconRoot.localScale.x);
            for(int start=0;start<n;start+=chunk)
                Threads.Add(new GlitterThread{group=group,cells=targets.GetRange(start,Math.Min(chunk,n-start)),started=now,interval=interval,
                    startSize=sourceSize,arcSign=(nextGemLane++%2==0)?-1:1,head=PaletteSource(group),source=PaletteSource(group),lastOrigin=PaletteSource(group),request=request});
            UpdateYarnAudio();
        }
        bool yarnLoop;
        void UpdateYarnAudio()
        {
            bool play=session.Skin=="yarn"&&Threads.Count>0&&session.Sound;
            if(play==yarnLoop)return;yarnLoop=play;
            if(play)audioFeedback?.StartLoop("assets/skins/yarn/audio/yarn_thread_loop",.7f);else audioFeedback?.StopLoop();
        }
        void ScheduleTail(List<int> targets,int visible,float at,int group)
        {
            int remaining=targets.Count-visible;if(remaining<=0)return;
            int batches=Math.Min(24,Math.Max(remaining>1?2:1,Mathf.CeilToInt(remaining/256f))),size=Mathf.CeilToInt((float)remaining/batches);
            bool limited=session.Skin!="gem"||session.GemVariant=="multiline";
            for(int i=visible;i<targets.Count;i++)Flights.Add(new GlitterFlight{cell=targets[i],group=group,sequence=nextFlightSequence++,launch=at+.016f+((i-visible)/size)*.016f-.3f,visible=false,tailLimited=limited,shine=i==visible,effect=session.Skin!="shimmer"});
        }
        void TickFlights(float now)
        {
            if (bombWaves.Count > 0) TickBombWaves(now);
            if (Flights.Count == 0 && Threads.Count == 0 && session.Skin != "shimmer") return;
            var arrived=new List<int>();Vector2 source=Vector2.zero;
            if(session.Skin=="shimmer")shimmerFill.Tick(now,arrived,ref source);
            Flights.Sort(GlitterRules.CompareFlights);
            var remainingFlights=new List<GlitterFlight>();var dueTail=new List<GlitterFlight>();
            foreach(var f in Flights)
            {
                if(now<f.launch+.3f){remainingFlights.Add(f);continue;}
                if(f.tailLimited){dueTail.Add(f);continue;}
                if(f.shine)PlayShine();
                if (f.arrivalBatch != null)
                {
                    foreach (int cell in f.arrivalBatch)
                    {
                        if (!Pending(cell)) continue;
                        arrived.Add(cell);
                        arrivalEffects[cell] = cell == f.cell;
                    }
                    continue;
                }
                if(Pending(f.cell)){arrived.Add(f.cell);arrivalEffects[f.cell]=f.effect;source=f.source;}
            }
            Flights.Clear();Flights.AddRange(remainingFlights);
            var finishedThreads=new List<GlitterThread>();
            for(int i=0;i<Threads.Count;i++)
            {
                var a=Threads[i];float elapsed=now-a.started;
                if(elapsed<.3f)a.head=Vector2.Lerp(a.source,board.ScreenCenter(a.cells[0]),GlitterRules.FlyEase(elapsed/.3f));
                else
                {
                    float local=elapsed-.3f;int count=Math.Min(a.cells.Count,Mathf.FloorToInt(local/a.interval)+1);
                    int added=count-a.arrived;
                    while(a.arrived<count){int cell=a.cells[a.arrived++];if(Pending(cell)){arrived.Add(cell);arrivalEffects[cell]=true;source=a.source;}}
                    if(a.request!=null)
                    {
                        a.request.remaining-=added;
                        if(a.request.remaining==0&&!a.request.tailScheduled){a.request.tailScheduled=true;ScheduleTail(a.request.overflow,0,now,a.request.group);}
                    }
                    if(count<a.cells.Count)a.head=Vector2.Lerp(board.ScreenCenter(a.cells[Math.Max(0,count-1)]),board.ScreenCenter(a.cells[count]),GlitterRules.FlyEase((local%a.interval)/a.interval));
                    else {a.head=board.ScreenCenter(a.cells[a.cells.Count-1]);if(a.retractAt<0)a.retractAt=now;if(now-a.retractAt>=.15f)finishedThreads.Add(a);}
                }
            }
            foreach(var thread in finishedThreads)
            {
                Threads.Remove(thread);
                if(session.Skin=="yarn"&&(thread.request.overflow.Count==0||State.IsComplete(thread.group)))PlaySound("assets/skins/yarn/audio/yarn_thread_end",.7f);
            }
            for(int i=0;i<dueTail.Count;i++)
            {
                var f=dueTail[i];if(i>=256){Flights.Add(f);continue;}
                if(f.shine)PlayShine();
                if(Pending(f.cell)){arrived.Add(f.cell);arrivalEffects[f.cell]=f.effect;source=f.source;}
            }
            UpdateYarnAudio();
            if(arrived.Count>0)Acknowledge(arrived);
        }
        void Arrive(List<int> cells,bool effect,Vector2 source)
        {
            var arrived=new List<int>();foreach(int i in cells)if(Pending(i)){arrived.Add(i);arrivalEffects[i]=effect;}
            Acknowledge(arrived);
        }
        void TickBombWaves(float now)
        {
            var arrived=new List<int>();Vector2 source=Vector2.zero;var remaining=new List<GlitterBombWave>();
            foreach(var wave in bombWaves)
            {
                float radius=GlitterBombWave.RadiusAt(now-wave.started);
                while(wave.head<wave.cells.Count)
                {
                    int cell=wave.cells[wave.head];if((State.Board.Cell(cell)-wave.origin).sqrMagnitude>radius*radius+.0001f)break;wave.head++;
                    if(Pending(cell)){arrived.Add(cell);arrivalEffects[cell]=false;source=wave.source;}
                }
                if(wave.head<wave.cells.Count)remaining.Add(wave);
            }
            bombWaves.Clear();bombWaves.AddRange(remaining);Acknowledge(arrived);
        }
        float StartGroupFeedback(int group)
        {
            float duration=board.GroupComplete(group);
            if(session.Skin!="shimmer")PlaySound(session.Skin=="yarn"?"assets/skins/yarn/audio/yarn_group_complete":"assets/audio/sfx/color_complete",1.05f);
            return duration;
        }
        IEnumerator GroupFeedbackSequence(int group,int token,int feedbackToken)
        {
            if(token!=generation||feedbackToken!=feedbackGeneration)yield break;
            string skin=session.Skin;float duration=StartGroupFeedback(group),at=Time.unscaledTime;int groupVersion=board.GroupFeedbackVersion;
            while(skin=="shimmer"?board.GroupFeedbackPending(group):Time.unscaledTime-at<duration&&(skin!="yarn"||board.GroupFeedbackVersion==groupVersion))
            {if(token!=generation||feedbackToken!=feedbackGeneration)yield break;yield return null;}
            if(token==generation&&feedbackToken==feedbackGeneration)feedbacks=Math.Max(0,feedbacks-1);
        }
        IEnumerator RemovePaletteLater(int token){yield return new WaitForSecondsRealtime(.3f);if(token==generation)PlacePalette();}
        IEnumerator AutoSelect(int from,int selectionToken,int token)
        {
            pendingAutoGroup=from;float at=Time.unscaledTime+.3f;while(Time.unscaledTime<at)yield return null;if(pendingAutoGroup==from)pendingAutoGroup=-1;
            if(token!=generation||selectionToken!=selectionGeneration||Selected!=from||!session.AutoSwitch||Completing)yield break;
            int next=State.NextGroup(from);if(next>=0){session.SelectGroup(next,false);Selected=board.Selected=session.Selected;board.ClearHint();board.MarkDirty();EnsurePaletteVisible(next);NavigationSelection(false,false);OnTutorialAutoColor();}
        }
    }
}
