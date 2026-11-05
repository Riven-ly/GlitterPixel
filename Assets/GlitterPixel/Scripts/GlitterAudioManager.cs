using UnityEngine;

namespace GlitterPixel
{
    [DisallowMultipleComponent]
    public sealed class GlitterAudioManager : MonoBehaviour, IGlitterAudioFeedback
    {
        public AudioSource sound, loop, tool, completion;
        bool soundEnabled = true, vibrationEnabled = true;
        float lastCoinVibration = -1;
        public string CompletionResource { get; private set; }
        public bool CompletionPlaying => completion && completion.isPlaying;
        public float CompletionRevealRemaining => CompletionPlaying && CompletionResource == "assets/audio/sfx/completion_reveal" && completion.clip ? Mathf.Max(0, Mathf.Min(2.33f, completion.clip.length) - completion.time) : 0;
        public void SetPreferences(bool audible, bool vibration)
        {
            soundEnabled = audible; vibrationEnabled = vibration;
            if (!audible) { StopLoop(); StopTool(); StopCompletion(); }
        }
        public void Play(string resource, float gain = 1)
        { if (soundEnabled && sound) { var clip = GlitterAssets.Audio(resource); if (clip) sound.PlayOneShot(clip, gain); } }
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
