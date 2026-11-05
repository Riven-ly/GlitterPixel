using System;
using UnityEngine;

namespace GlitterPixel
{
    public sealed class GlitterToolUnlockedPanel : GlitterUIPanel
    {
        [SerializeField] GlitterToolUnlockedView view;
        public event Action<string> Acknowledged;
        string toolId;
        public override void Refresh(object data=null)
        {
            if(!(data is GlitterUnlockPanelData snapshot))throw new ArgumentException("ToolUnlocked requires an unlock snapshot.");
            toolId=snapshot.ToolId;view.Show(snapshot);
        }
        public void OnAcknowledge(){Acknowledged?.Invoke(toolId);Hide();}
    }
}
