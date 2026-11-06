using System.Collections;
using UnityEngine;
using TitleData = RoyalSmash.RecoveredData.Core.Core.Gameplay.UI.WellDoneTextAnimator;

namespace RoyalSmash.Reconstruction
{
    /// <summary>
    /// Original WellDoneTextAnimator sequence (0x3E03BC0), using authored text,
    /// per-character presets and LocalScaleAnimation's original sampled easing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RecoveredWellDoneTitle : MonoBehaviour
    {
        public TitleData Original;
        public RecoveredPopupAnimation AnimationHost;
        public RecoveredTextAnimation StaticText;
        public RecoveredTextAnimation BigBreath;
        public RecoveredTextAnimation SmallBreathLoop;
        RecoveredPopupAnimation.Track scaleTrack;

        void Awake()
        {
            if (!Original) Original = GetComponent<TitleData>();
            if (Original && Original.m_wellDoneTextScaleAnimation is Component scale)
                scaleTrack = RecoveredPopupAnimation.Capture(scale);
        }

        void OnEnable() { Play(); }

        void OnDisable()
        {
            // Original 0x3E03CEC cancels all three pending delays. Each TextAnimation
            // component independently stops and resets on its own OnDisable.
            StopAllCoroutines();
        }

        void OnDestroy()
        {
            // The original LocalScaleAnimation base kills its global tween only
            // when destroyed, not when the containing popup is merely disabled.
            if (AnimationHost && scaleTrack != null) AnimationHost.CancelTrack(scaleTrack);
        }

        public void Play()
        {
            if (!Original) return;
            StopAllCoroutines();
            if (AnimationHost && scaleTrack != null) AnimationHost.SetTrackState(scaleTrack, false, false);
            if (StaticText) StaticText.Play(true);
            StartCoroutine(PlayScaleDelayed());
            StartCoroutine(PlayTextDelayed(Original.m_delayBeforeBigBreathAnimation, StaticText, BigBreath));
            StartCoroutine(PlayTextDelayed(Original.m_delayBeforeSmallBreathLoopAnimation, BigBreath, SmallBreathLoop));
        }

        IEnumerator PlayScaleDelayed()
        {
            if (scaleTrack == null || !AnimationHost) yield break;
            if (Original.m_delayBeforeTextScaleAnimation > 0f)
                yield return new WaitForSeconds(Original.m_delayBeforeTextScaleAnimation);
            AnimationHost.PlayTrack(scaleTrack, true);
        }

        static IEnumerator PlayTextDelayed(float delay, RecoveredTextAnimation stop, RecoveredTextAnimation play)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (stop) stop.Stop(true);
            if (play) play.Play(true);
        }
    }
}
