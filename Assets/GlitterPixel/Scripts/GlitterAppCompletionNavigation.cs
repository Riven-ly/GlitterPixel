using System;
using System.Collections;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        readonly GlitterLevelPreparation levelPreparation=new GlitterLevelPreparation();
        string nextPreparationId="";
        GlitterPreparedBoard nextPreparedBoard;
        bool completionContinueStarted;
        public bool ContinuingCompletion=>completionContinueStarted;
        public GlitterPreparedBoard CompletionNextPreparation=>nextPreparedBoard;
        public GlitterLevelPreparation LevelPreparation=>levelPreparation;
#if UNITY_EDITOR
        public event Action CompletionContinueObserved;
#endif
        void ResetCompletionNavigation(){completionContinueStarted=false;nextPreparationId="";nextPreparedBoard=null;}
        void StartNextLevelPreparation()
        {
            if(nextPreparationId.Length>0||LevelIndex+1>=Levels.Length)return;var next=Levels[LevelIndex+1];nextPreparationId=next.level_id;nextPreparedBoard=levelPreparation.Request(next);
        }
        void DiscardNextLevelPreparation()
        {if(nextPreparationId.Length>0)levelPreparation.Discard(nextPreparationId);nextPreparationId="";nextPreparedBoard=null;}
        void ContinueAfterCompletion()
        {
            if(completionContinueStarted)return;completionContinueStarted=true;completionView.RefreshButtons();completionSource.Stop();SaveProgress();
#if UNITY_EDITOR
            CompletionContinueObserved?.Invoke();
#endif
            StartCoroutine(ContinueAfterPreparation(generation));
        }
        IEnumerator ContinueAfterPreparation(int token)
        {
            if(LevelIndex+1<Config.CompletionHomeLevel&&LevelIndex+1<Levels.Length)
            {
                int nextIndex=LevelIndex+1;StartNextLevelPreparation();nextPreparedBoard=levelPreparation.Request(Levels[nextIndex]);var job=nextPreparedBoard;
                while(!job.Completed)yield return null;if(token!=generation)yield break;if(job.Success){LoadLevel(nextIndex);yield break;}
            }
            if(token==generation)ShowHomeCore(false);
        }
    }
}
