using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SuccessData = RoyalSmash.RecoveredData.Core.Core.Gameplay.UI.SuccessPopup;
using FeedbackData = RoyalSmash.RecoveredData.Core.Core.Gameplay.UI.WellDoneFeedback;
using SfxData = RoyalSmash.RecoveredData.Foundation_Audio.Foundation.Audio.SfxAsset;

namespace RoyalSmash.Reconstruction
{
    /// <summary>
    /// The evidenced presentation subset of SuccessPopup / WellDoneFeedback.
    /// The existing static hierarchy and Well_Done_ clip own the visual timeline.
    /// Spine, haptic playback, rewards and the post-success reveal are separate,
    /// still incomplete systems; this component does not simulate their results.
    /// See Reconstruction/Fidelity/success for the original resources and ARM64.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RecoveredSuccessPresentation : MonoBehaviour
    {
        static readonly HashSet<RecoveredSuccessPresentation> soundPlayers = new HashSet<RecoveredSuccessPresentation>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSoundPlayers() => soundPlayers.Clear();

        public static void SetAllSoundMuted(bool muted)
        {
            foreach (var player in soundPlayers) if (player) player.SetSoundMuted(muted);
        }

        public SuccessData OriginalPopup;
        public FeedbackData OriginalFeedback;
        public Animation FireworkAnimation;

        // SfxPlayer's original variables are populated by the settings system.
        // Keep the values explicit so the recovered settings controller can bind them.
        public bool SfxEnabled = true;
        public RoyalSmash.RecoveredData.Foundation_Variables.Foundation.Variables.BoolVariable SfxSetting;
        public float GlobalAudioVolume = 1f;

        public bool InputLocked => Time.unscaledTime < inputUnlockTime;
        public bool ContinueConsumed => continueClicked;
        public int FeedbackEventCount { get; private set; }
        public int PlayedSoundCount { get; private set; }
        public bool SuppressFeedbackSfx { get; set; }

        // Exposes the actual authored timeline for the future native haptic backend.
        // No generic vibration is substituted for that waveform.
        public event Action<UnityEngine.Object> HapticTimelineRequested;

        readonly Dictionary<SfxData, float> lastPlayedTimes = new Dictionary<SfxData, float>();
        readonly List<AudioSource> sources = new List<AudioSource>(32);
        GameObject audioRoot;
        Image dimOverlay;
        float authoredDimAlpha;
        float inputUnlockTime;
        bool continueClicked;
        bool soundMuted;
        GlitterPixel.GlitterGameManager gameManager;
        GlitterPixel.GlitterGameSession Session
        {
            get
            {
                if (!gameManager) gameManager = FindObjectOfType<GlitterPixel.GlitterGameManager>();
                return gameManager ? gameManager.Session : null;
            }
        }
        bool SoundsEnabled => Session?.Sound ?? true;
        bool VibrationsEnabled => Session?.Vibration ?? true;

        void Awake()
        {
            soundPlayers.Add(this);
            if (!OriginalPopup) OriginalPopup = GetComponent<SuccessData>();
            if (!OriginalFeedback) OriginalFeedback = GetComponent<FeedbackData>();
            if (!FireworkAnimation) FireworkAnimation = GetComponent<Animation>();
            if (OriginalPopup)
            {
                dimOverlay = OriginalPopup.m_dimOverlay as Image;
                if (dimOverlay) authoredDimAlpha = dimOverlay.color.a;
            }
            CreateAudioPool();
        }

        void OnEnable()
        {
            // SuccessPopup.OnEnable 0x3DFD218, input-unlock write 0x3DFD2CC.
            continueClicked = false;
            inputUnlockTime = Time.unscaledTime + (OriginalPopup ? OriginalPopup.m_inputLockSeconds : 0.25f);
            FeedbackEventCount = 0;
            PlayedSoundCount = 0;
            if (dimOverlay)
            {
                var color = dimOverlay.color;
                color.a = authoredDimAlpha;
                dimOverlay.color = color;
            }
            // Animation.playAutomatically, not a hand-authored timer, drives the
            // five PlayFeedback events and the six original firework curves.
        }

        void OnDestroy()
        {
            soundPlayers.Remove(this);
            if (audioRoot) Destroy(audioRoot);
        }

        /// <summary>
        /// Call from the continue button instead of invoking a continuation twice.
        /// Exact guards and exception reset: SuccessPopup.OnActionButtonClicked,
        /// 0x3DFE0C4. The supplied continuation owns the unfinished reward/reveal flow.
        /// </summary>
        public bool TryContinue(Action continuation)
        {
            if (!isActiveAndEnabled || InputLocked || continueClicked) return false;
            continueClicked = true;
            try
            {
                continuation?.Invoke();
                return true;
            }
            catch (Exception exception)
            {
                continueClicked = false;
                Debug.LogException(exception, this);
                return false;
            }
        }

        // Receiver name is serialized in the original legacy clip. Actual original
        // receiver: Core.Gameplay.UI.WellDoneFeedback (0x3E03AB0), not FeedbackPlayer.
        public void PlayFeedback()
        {
            if (!isActiveAndEnabled || !OriginalFeedback) return;
            FeedbackEventCount++;
            if (!SuppressFeedbackSfx) PlaySfx(OriginalFeedback.m_sfx as SfxData);
            if (VibrationsEnabled && OriginalFeedback.m_haptic)
                HapticTimelineRequested?.Invoke(OriginalFeedback.m_haptic);
        }

        public void SetSoundMuted(bool muted)
        {
            if (soundMuted == muted) return;
            soundMuted = muted;
            foreach (var source in sources)
                if (source) source.mute = muted;
        }

        public void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (!clip || soundMuted || volume <= 0f || !SfxEnabled || !SoundsEnabled) return;
            if (!audioRoot) CreateAudioPool();
            float appliedVolume = Mathf.Min(GlobalAudioVolume * volume * 0.8f, 1f);
            if (appliedVolume < 0.001f) return;
            for (int i = sources.Count - 1; i >= 0; i--)
            {
                var voice = sources[i];
                if (!voice || voice.isPlaying) continue;
                voice.clip = clip;
                voice.volume = appliedVolume;
                voice.pitch = 1f;
                voice.Play();
                PlayedSoundCount++;
                return;
            }
        }

        public void PlaySfx(SfxData asset, float strength = 1f)
        {
            if (soundMuted || strength <= 0 || !SfxEnabled || !SoundsEnabled || !asset) return;
            if (!audioRoot) CreateAudioPool();
            var sourceAsset = asset;
            // Source aliases share cooldowns and clip parameters in SfxAsset.
            // The limit only rejects malformed cyclic data; the authored effect is not an alias.
            for (int depth = 0; sourceAsset.m_sourceAsset is SfxData next; depth++)
            {
                if (depth >= 31 || next == sourceAsset) return;
                sourceAsset = next;
            }
            var now = Time.time;
            var lastPlayed = lastPlayedTimes.TryGetValue(sourceAsset, out var time) ? time : -1f;
            // Native get_CanPlay uses strict > and scaled TimeUtility.Time.
            if (!(now - lastPlayed > sourceAsset.m_cooldownSeconds)) return;
            AudioSource voice = null;
            for (int i = sources.Count - 1; i >= 0; i--)
                if (sources[i] && !sources[i].isPlaying) { voice = sources[i]; break; }
            if (!voice || sourceAsset.m_audioDataList == null) return;

            float totalWeight = 0f;
            foreach (var candidate in sourceAsset.m_audioDataList) totalWeight += candidate.Weight;
            var selectedWeight = UnityEngine.Random.Range(0f, totalWeight);
            float cumulativeWeight = 0f;
            foreach (var candidate in sourceAsset.m_audioDataList)
            {
                // SfxAsset.GetClip 0x3F68FB8; native cumulative-weight epsilon at 0x15F5BE0.
                cumulativeWeight += candidate.Weight + 0.0001f;
                if (selectedWeight > cumulativeWeight) continue;
                if (candidate.Data == null || !(candidate.Data.m_clip is AudioClip clip)) return;
                var volumeRandom = UnityEngine.Random.Range(1f - sourceAsset.m_volumeVariance, 1f + sourceAsset.m_volumeVariance);
                var pitchRandom = UnityEngine.Random.Range(1f - sourceAsset.m_pitchVariance, 1f + sourceAsset.m_pitchVariance);
                var volume = volumeRandom * (candidate.Data.m_volume * sourceAsset.m_volume) * strength;
                var pitch = pitchRandom * (candidate.Data.m_pitch * sourceAsset.m_pitch);
                lastPlayedTimes[sourceAsset] = now;
                // SfxPlayer.PlayInternal 0x3F69DB8: multiply in this order, cap at 1,
                // reject volume below .001; the fixed original master factor is .8.
                volume = Mathf.Min(GlobalAudioVolume * volume * 0.8f, 1f);
                if (volume < 0.001f) return;
                voice.clip = clip;
                voice.volume = volume;
                voice.pitch = pitch;
                voice.Play();
                PlayedSoundCount++;
                return;
            }
        }

        void CreateAudioPool()
        {
            // Gameplay feedback may call PlaySfx while its source canvas is inactive,
            // before Unity has invoked Awake on this presentation component.
            soundPlayers.Add(this);
            if (audioRoot) return;
            // Native SfxPlayer's constructor defaults to 32 voices. This dedicated
            // pool preserves overlap and survives canvas deactivation; it is not UI.
            audioRoot = new GameObject("RoyalSmash_SuccessFeedbackAudio");
            SceneManager.MoveGameObjectToScene(audioRoot, gameObject.scene);
            for (int i = 0; i < 32; i++)
            {
                var child = new GameObject("SfxSource_" + i);
                child.transform.SetParent(audioRoot.transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.mute = soundMuted;
                source.loop = false;
                source.spatialBlend = 0f;
                source.bypassEffects = true;
                source.bypassListenerEffects = true;
                source.bypassReverbZones = true;
                source.rolloffMode = AudioRolloffMode.Linear;
                sources.Add(source);
            }
        }
    }
}
