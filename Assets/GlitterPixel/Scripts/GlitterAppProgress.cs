using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GlitterStageProgress progressView;
        public GlitterProgressRibbons progressRibbons;
        readonly Dictionary<int,Vector2> pendingFillSources=new Dictionary<int,Vector2>();
        readonly Dictionary<int,Vector2> milestoneSources=new Dictionary<int,Vector2>();
        bool clearingProgressFlights;
        void ProgressArrived(List<int> arrived)
        {
            int before=State.Visible-arrived.Count;
#if UNITY_EDITOR
            var observation=new GlitterProgressArrival{visibleBefore=before,total=State.Board.Total,cells=arrived.ToArray(),sources=arrived.ConvertAll(cell=>pendingFillSources[cell]).ToArray(),milestoneCells=new[]{-1,-1,-1},milestoneSources=new Vector2[3]};
#endif
            for(int index=0;index<3;index++)
            {
                int required=Mathf.CeilToInt(State.Board.Total*((index+1)*30)/100f);
                if(before>=required||State.Visible<required||(progressView.ReachedMask&(1<<index))!=0||milestoneSources.ContainsKey(index))continue;
                Vector2 source=pendingFillSources[arrived[required-before-1]];if(!float.IsInfinity(source.x)&&!float.IsInfinity(source.y))milestoneSources[index]=source;
#if UNITY_EDITOR
                observation.milestoneCells[index]=arrived[required-before-1];observation.milestoneSources[index]=source;
#endif
            }
            foreach(int cell in arrived)pendingFillSources.Remove(cell);
#if UNITY_EDITOR
            ProgressArrivalObserved?.Invoke(observation);
#endif
        }
        void OnProgressMilestone(int index)
        {
            if(!milestoneSources.TryGetValue(index,out Vector2 source))return;milestoneSources.Remove(index);if(!gamePage.activeInHierarchy)return;
            progressView.Defer(index);if(applicationPaused||!progressRibbons.Launch(source,progressView.MilestoneScreen(index),index))progressView.Reveal(index,false);
        }
        internal void ClearProgressFlights()
        {
            if(clearingProgressFlights)return;clearingProgressFlights=true;
            try{milestoneSources.Clear();if(progressRibbons!=null)progressRibbons.Clear();if(progressView!=null)progressView.SettleFlights();}
            finally{clearingProgressFlights=false;}
        }
    }
}
