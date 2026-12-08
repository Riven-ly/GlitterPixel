using System.Collections.Generic;
using UnityEngine;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        public GlitterStageProgress progressView;
        public GlitterProgressRibbons progressRibbons;
        readonly Dictionary<int,Vector2> pendingFillSources=new Dictionary<int,Vector2>();
        readonly Dictionary<int,Vector2> milestoneSources=new Dictionary<int,Vector2>();
        bool clearingProgressFlights;
        void ProgressArrived(List<int> arrived)
        {
            int before=State.Visible-arrived.Count;
            for(int index=0;index<3;index++)
            {
                int required=Mathf.CeilToInt(State.Board.Total*((index+1)*30)/100f);
                if(before>=required||State.Visible<required||(progressView.ReachedMask&(1<<index))!=0||milestoneSources.ContainsKey(index))continue;
                pendingFillSources.TryGetValue(arrived[required-before-1],out Vector2 source);if(!float.IsInfinity(source.x)&&!float.IsInfinity(source.y))milestoneSources[index]=source;
            }
            foreach(int cell in arrived)pendingFillSources.Remove(cell);
        }
        void OnProgressMilestone(int index)
        {
            if(!milestoneSources.TryGetValue(index,out Vector2 source))return;milestoneSources.Remove(index);if(!gameObject.activeInHierarchy)return;
            progressView.Defer(index);if(applicationPaused||!progressRibbons.Launch(source,progressView.MilestoneScreen(index),index))progressView.Reveal(index,!applicationPaused);
        }
        internal void ClearProgressFlights()
        {
            if(clearingProgressFlights)return;clearingProgressFlights=true;
            try{milestoneSources.Clear();if(progressRibbons!=null)progressRibbons.Clear();if(progressView!=null)progressView.SettleFlights();}
            finally{clearingProgressFlights=false;}
        }
    }
}
