using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToastPanel : GlitterUIPanel
    {
        [SerializeField] Text label;
        public override void Refresh(object data = null)
        {
            label.text = data as string ?? "";
            StopAllCoroutines(); StartCoroutine(Dismiss());
        }
        IEnumerator Dismiss() { yield return new WaitForSecondsRealtime(2); Hide(); }
        protected override void OnDisable() { StopAllCoroutines(); base.OnDisable(); }
    }
}
