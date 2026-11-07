using UnityEngine;

namespace GlitterPixel
{
    [DisallowMultipleComponent]
    public sealed class GlitterAudioManager : MonoBehaviour, IGlitterAudioFeedback
    {
        public AudioSource sound, loop, tool, completion;
        public AudioSource music;
        const string MusicResource = "assets/audio/music/Bgm";
        bool musicEnabled = true, soundEnabled = true, vibrationEnabled = true, preferencesApplied;
        float lastCoinVibration = -1;
        public string CompletionResource { get; private set; }
        public bool CompletionPlaying => completion && completion.isPlaying;
        public float CompletionRevealRemaining => CompletionPlaying && CompletionResource == "assets/audio/sfx/completion_reveal" && completion.clip ? Mathf.Max(0, Mathf.Min(2.33f, completion.clip.length) - completion.time) : 0;
        void Awake() => EnsureMusicSource();
        void OnEnable() { if (preferencesApplied) ApplyMusicPreference(); }
        void OnDisable() => Stop(music);

        public void SetPreferences(bool audible, bool vibration) => SetPreferences(musicEnabled, audible, vibration);
        public void SetPreferences(bool backgroundMusic, bool audible, bool vibration)
        {
            musicEnabled = backgroundMusic; soundEnabled = audible; vibrationEnabled = vibration; preferencesApplied = true;
            SetSoundPreference(sound, audible); SetSoundPreference(loop, audible);
            SetSoundPreference(tool, audible); SetSoundPreference(completion, audible);
            RoyalSmash.Reconstruction.RecoveredSuccessPresentation.SetAllSoundMuted(!audible);
            ApplyMusicPreference();
        }
        void EnsureMusicSource()
        {
            if (!music)
            {
                var musicObject = new GameObject("BackgroundMusic");
                musicObject.transform.SetParent(transform, false);
                music = musicObject.AddComponent<AudioSource>();
            }
            music.playOnAwake = false; music.loop = true; music.spatialBlend = 0f;
            music.volume = 1f;
            if (!music.clip) music.clip = GlitterAssets.Audio(MusicResource);
        }
        void ApplyMusicPreference()
        {
            EnsureMusicSource();
            music.mute = !musicEnabled;
            if (!musicEnabled || !isActiveAndEnabled) { Stop(music); return; }
            if (music.clip && !music.isPlaying) music.Play();
        }
        static void SetSoundPreference(AudioSource source, bool enabled)
        {
            if (!source) return;
            source.mute = !enabled;
            if (!enabled) source.Stop();
        }
        public void Play(string resource, float gain = 1)
        {
            if (!soundEnabled || !sound) return;
            if (resource == "assets/audio/sfx/ui_tap") resource = "assets/audio/sfx/Button";
            var clip = GlitterAssets.Audio(resource);
            if (clip) sound.PlayOneShot(clip, gain);
        }
        static void Stop(AudioSource source) { if (source) source.Stop(); }
        void StartSource(AudioSource source, string resource, float gain, bool looping)
        {
            if (!soundEnabled || !source) return;
            var clip = GlitterAssets.Audio(resource); if (!clip) return;
            if (looping && source.isPlaying && source.clip == clip) return;
            source.Stop(); source.clip = clip; source.volume = gain; source.loop = looping; source.Play();
        }
        public void StartLoop(string resource, float gain = 1) => StartSource(loop, resource, gain, true);
        public void StopLoop() => Stop(loop);
        public void PlayTool(string resource, float gain = 1) => StartSource(tool, resource, gain, false);
        public void StopTool() => Stop(tool);
        public void SetToolGain(float gain) { if (tool) tool.volume = gain; }
        public void PlayCompletion(string resource, float gain = 1) { CompletionResource = resource; StartSource(completion, resource, gain, false); }
        public void StopCompletion() => Stop(completion);
        public void VibrateCoin()
        {
            if (!vibrationEnabled || Time.realtimeSinceStartup - lastCoinVibration < .06f) return;
            lastCoinVibration = Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") >= 26)
                { using (var effects = new AndroidJavaClass("android.os.VibrationEffect")) using (var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", 12L, Mathf.RoundToInt(.16f * 255))) vibrator.Call("vibrate", effect); }
                else vibrator.Call("vibrate", 12L);
            }
#endif
        }
    }
}
