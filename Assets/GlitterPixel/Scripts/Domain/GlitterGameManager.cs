using System;
using UnityEngine;

namespace GlitterPixel
{
    /// <summary>Scene entry for business state. It never owns a UI object.</summary>
    [DisallowMultipleComponent]
    public sealed class GlitterGameManager : MonoBehaviour
    {
        [Range(0, 2)] public int campaignGroup = 1;
        public GlitterGameSession Session { get; private set; }
        bool focused = true, paused;
        public void Initialize()
        {
            if (Session != null) return;
#if UNITY_EDITOR
            campaignGroup = UnityEditor.SessionState.GetInt("GlitterPixel18PreviewGroup", campaignGroup);
#endif
            Session = new GlitterGameSession(campaignGroup);
            Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
        void Update() => Session?.Tick(Time.unscaledDeltaTime);
        void OnApplicationPause(bool value) { paused = value; Session?.SetPaused(paused || !focused); }
        void OnApplicationFocus(bool value) { focused = value; Session?.SetPaused(paused || !focused); }
        void OnApplicationQuit() => Session?.Save();
        void OnDestroy() { Session?.Dispose(); Session = null; }
    }
}
