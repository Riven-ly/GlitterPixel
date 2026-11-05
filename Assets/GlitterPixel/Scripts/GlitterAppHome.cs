using System.Collections;
using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterHomeView homeView;
        bool homeTransitioning;
        public bool HomeTransitioning=>homeTransitioning;
#if UNITY_EDITOR
        public event Action HomePlayRequestedObserved;
#endif
        int ResolveHomeIndex()
        {
            int index=Mathf.Clamp(Player.currentLevel,0,Levels.Length-1);
            while(index<Levels.Length-1)
            {
                var level=Levels[index];var record=Player.Level(level);var raw=levelPreparation.Load(level);var progress=ProgressStore.Load(level,raw,record);var state=new GlitterState(raw,progress.Order);if(!state.Complete)break;Player.RecordCompletion(record,index,Levels.Length,level.IsHard?Config.HardLevelCoinReward:Config.NormalLevelCoinReward,Config.CompletionAdMultiplier);Player.Save();int recovered=Mathf.Clamp(Player.currentLevel,0,Levels.Length-1);if(recovered<=index)break;index=recovered;
            }
            return index;
        }
        public void PlayCurrent()
        {
            if(!homePage.activeInHierarchy||homeTransitioning||Modal||!homeView.Ready)return;homeTransitioning=true;homeView.RefreshButtons();
#if UNITY_EDITOR
            HomePlayRequestedObserved?.Invoke();
#endif
            Click();int index=homeView.LevelIndex;var job=levelPreparation.Request(Levels[index]);StartCoroutine(PlayPreparedHome(index,job,generation));
        }
        IEnumerator PlayPreparedHome(int index,GlitterPreparedBoard job,int token)
        {while(!job.Completed)yield return null;if(token==generation&&homePage.activeInHierarchy)LoadLevel(index);}
    }
}
