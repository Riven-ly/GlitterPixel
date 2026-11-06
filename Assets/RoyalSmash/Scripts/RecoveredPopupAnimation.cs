using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RoyalSmash.Reconstruction
{
    /// <summary>
    /// Bounded playback of the original non-looping popup JobTween tracks.
    /// Keep this host active: original AnimationGroup.OnDisable starts an OUT
    /// tween on the global TweenManager. Tracks reference existing static UI.
    /// Source addresses and limits: Reconstruction/Fidelity/popup-animation.
    /// </summary>
    public sealed class RecoveredPopupAnimation : MonoBehaviour
    {
        public enum Property { LocalScale, AnchoredPosition, GraphicAlpha, CanvasGroupAlpha }

        [Serializable]
        public sealed class Track
        {
            public Component Source;
            public Component Target;
            public Property AnimatedProperty;
            public bool InitialState;
            public bool StartFromFixedState;
            public Vector3 InValue;
            public Vector3 OutValue;
            public float InDuration;
            public float OutDuration;
            public float InDelay;
            public float OutDelay;
            public float[] InSamples;
            public float[] OutSamples;
            public UnityEvent OnInStarted = new UnityEvent();
            public UnityEvent OnInCompleted = new UnityEvent();
            public UnityEvent OnOutStarted = new UnityEvent();
            public UnityEvent OnOutCompleted = new UnityEvent();
        }

        [Serializable]
        public sealed class Group
        {
            public Component Source;
            public GameObject TargetCanvas;
            public bool InitialState;
            public bool StartFromFixedState;
            public bool UseEnabledCallbacks;
            public Track[] Tracks;
            public UnityEvent OnInCompleted = new UnityEvent();
            public UnityEvent OnOutCompleted = new UnityEvent();
            [NonSerialized] internal bool Initialized;
            [NonSerialized] internal bool WasActive;
            [NonSerialized] internal int InCompletionIndex = -1;
            [NonSerialized] internal int OutCompletionIndex = -1;
        }

        // Original GetInDuration and GetOutDuration read
        // Config.Get<float>("anim_duration_multiplier", 1f, ...).
        public float DurationMultiplier = 1f;
        public Group[] Groups = Array.Empty<Group>();

        sealed class Playback
        {
            public Track Track;
            public bool Entering;
            public Vector3 From;
            public Vector3 To;
            public float Duration;
            public float Delay;
            public float Elapsed;
            public Action Completed;
        }

        readonly Dictionary<Track, Playback> active = new Dictionary<Track, Playback>();
        readonly List<Playback> frame = new List<Playback>();
        readonly List<Group> registered = new List<Group>();
        bool quitting;

        void Awake()
        {
            foreach (Group group in Groups) RegisterGroup(group);
        }

        void Update()
        {
            for (int i = 0; i < registered.Count; i++)
            {
                Group group = registered[i];
                bool visible = group.Source && group.Source.gameObject.activeInHierarchy;
                if (visible == group.WasActive) continue;
                group.WasActive = visible;
                if (group.UseEnabledCallbacks && !quitting) PlayGroup(group, visible);
            }
            Advance(Time.deltaTime, Time.timeScale);
        }

        void OnApplicationQuit() { quitting = true; }
        void OnDisable() { active.Clear(); }
        void OnDestroy() { active.Clear(); registered.Clear(); }

        public void RegisterGroup(Group group, bool replayEnable = true)
        {
            if (group == null || registered.Contains(group)) return;
            registered.Add(group);
            if (!group.Initialized)
            {
                group.Initialized = true;
                group.InCompletionIndex = FindCompletionTrack(group, true);
                group.OutCompletionIndex = FindCompletionTrack(group, false);
                foreach (Track track in group.Tracks)
                {
                    track.InitialState = group.InitialState;
                    track.StartFromFixedState = group.StartFromFixedState;
                    SetTrackState(track, group.InitialState);
                }
                if (group.TargetCanvas) group.TargetCanvas.SetActive(group.InitialState);
            }
            group.WasActive = group.Source && group.Source.gameObject.activeInHierarchy;
            if (replayEnable && group.WasActive && group.UseEnabledCallbacks) PlayGroup(group, true);
        }

        // Use this from recovered UI routing for same-call OnEnable/OnDisable
        // timing. The observer above handles external Inspector toggles.
        public void SetGroupVisible(Group group, bool visible)
        {
            RegisterGroup(group, false);
            bool before = group.Source && group.Source.gameObject.activeInHierarchy;
            if (group.Source) group.Source.gameObject.SetActive(visible);
            bool after = group.Source && group.Source.gameObject.activeInHierarchy;
            group.WasActive = after;
            if (before != after && group.UseEnabledCallbacks && !quitting) PlayGroup(group, after);
        }

        public void PlayGroup(Group group, bool entering)
        {
            if (group == null || group.Tracks == null) return;
            RegisterGroup(group, false);
            // Original SetupAnimationCallbacks selects the first maximum total
            // duration track during Awake; it does not count every completion.
            int lastIndex = entering ? group.InCompletionIndex : group.OutCompletionIndex;
            for (int i = 0; i < group.Tracks.Length; i++)
            {
                Action done = i == lastIndex ? (Action)(() => CompleteGroup(group, entering)) : null;
                PlayTrack(group.Tracks[i], entering, done);
            }
            if (entering && group.TargetCanvas) group.TargetCanvas.SetActive(true);
            Broadcast(group, entering ? "OnAnimationGroupInStart" : "OnAnimationGroupOutStart");
            if (group.Tracks.Length == 0) CompleteGroup(group, entering);
        }

        int FindCompletionTrack(Group group, bool entering)
        {
            int selected = -1;
            float longest = float.NegativeInfinity;
            for (int i = 0; i < group.Tracks.Length; i++)
            {
                Track track = group.Tracks[i];
                float duration = (entering ? track.InDuration : track.OutDuration) * DurationMultiplier;
                float total = duration + (entering ? track.InDelay : track.OutDelay);
                if (total > longest) { longest = total; selected = i; }
            }
            return selected;
        }

        void CompleteGroup(Group group, bool entering)
        {
            if (!entering && group.TargetCanvas) group.TargetCanvas.SetActive(false);
            (entering ? group.OnInCompleted : group.OnOutCompleted)?.Invoke();
            Broadcast(group, entering ? "OnAnimationGroupInCompleted" : "OnAnimationGroupOutCompleted");
        }

        static void Broadcast(Group group, string message)
        {
            if (group.Source) group.Source.gameObject.BroadcastMessage(message, SendMessageOptions.DontRequireReceiver);
        }

        public void PlayTrack(Track track, bool entering, Action completed = null)
        {
            if (track == null || !track.Target) return;
            CancelTrack(track);
            Vector3 from = track.StartFromFixedState ? (entering ? track.OutValue : track.InValue) : ReadValue(track);
            Vector3 to = entering ? track.InValue : track.OutValue;
            if (track.StartFromFixedState) WriteValue(track, from);
            float duration = (entering ? track.InDuration : track.OutDuration) * DurationMultiplier;
            UnityEvent finish = entering ? track.OnInCompleted : track.OnOutCompleted;
            if (duration <= .001f)
            {
                // AnimationBase.Animate bypasses delay for this branch and
                // invokes completion before AnimateIn/Out invokes started.
                WriteValue(track, to);
                finish?.Invoke();
                completed?.Invoke();
            }
            else
            {
                float delay = entering ? track.InDelay : track.OutDelay;
                var playback = new Playback { Track = track, Entering = entering, From = from, To = to,
                    Duration = duration, Delay = delay > .001f ? delay : 0f, Completed = completed };
                active[track] = playback;
                WriteValue(track, from + (to - from) * EvaluateSamples(entering ? track.InSamples : track.OutSamples, 0f));
            }
            (entering ? track.OnInStarted : track.OnOutStarted)?.Invoke();
        }

        public void SetTrackState(Track track, bool entering, bool notify = false)
        {
            if (track == null || !track.Target) return;
            // AnimationBase.SetState 0x6D7DDCC only writes the value. The
            // group-level SetState kills its tracks separately beforehand.
            WriteValue(track, entering ? track.InValue : track.OutValue);
            if (notify) (entering ? track.OnInCompleted : track.OnOutCompleted)?.Invoke();
        }

        public void CancelTrack(Track track)
        {
            Playback previous;
            if (track == null || !active.TryGetValue(track, out previous)) return;
            active.Remove(track);
            // The original AnimationBase installs its completion event through
            // SetOnKilled. Kill synchronously invokes it, even on interruption:
            // TweenManager.Kill 0x3FAFED4 -> <Animate>b__40_1 0x4FC2F7C.
            (previous.Entering ? track.OnInCompleted : track.OnOutCompleted)?.Invoke();
            previous.Completed?.Invoke();
        }
        public bool IsPlaying(Track track) { return track != null && active.ContainsKey(track); }

        public void Advance(float deltaTime, float timeScale)
        {
            // TimeUtility.SetCachedValues 0x40607C4 -> TweenManager scheduling.
            // Original uses a scaled 30..120 Hz clamp, not unscaledDeltaTime.
            double scale = (double)timeScale + .001;
            float dt = (float)(Mathf.Clamp((float)(deltaTime / scale), 1f / 120f, 1f / 30f) * scale);
            frame.Clear();
            foreach (Playback playback in active.Values) frame.Add(playback);
            foreach (Playback playback in frame)
            {
                Playback current;
                if (!active.TryGetValue(playback.Track, out current) || current != playback) continue;
                if (!playback.Track.Target) { active.Remove(playback.Track); continue; }
                playback.Elapsed += dt;
                if (playback.Elapsed < playback.Delay) continue;
                float t = Mathf.Clamp01((playback.Elapsed - playback.Delay) / playback.Duration);
                float eased = EvaluateSamples(playback.Entering ? playback.Track.InSamples : playback.Track.OutSamples, t);
                WriteValue(playback.Track, playback.From + (playback.To - playback.From) * eased);
                if (t < 1f) continue;
                active.Remove(playback.Track);
                (playback.Entering ? playback.Track.OnInCompleted : playback.Track.OnOutCompleted)?.Invoke();
                playback.Completed?.Invoke();
            }
        }

        public static float EvaluateSamples(float[] samples, float t)
        {
            if (samples == null || samples.Length < 2) throw new InvalidOperationException("Original ease samples are missing.");
            float position = Mathf.Clamp01(t) / (1f / (samples.Length - 1));
            int index = (int)position;
            float fraction = position - index;
            if (index + 1 >= samples.Length) { index = samples.Length - 2; fraction = 1f; }
            return samples[index] * (1f - fraction) + samples[index + 1] * fraction;
        }

        public static Group CaptureGroup(Component source)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            var tracks = new List<Track>();
            foreach (UnityEngine.Object animation in (IEnumerable)Field(source, "Animations"))
                tracks.Add(Capture(animation as Component));
            return new Group { Source = source, Tracks = tracks.ToArray(),
                TargetCanvas = Field(source, "TargetCanvasObject") as GameObject,
                InitialState = Flag(source, "InitialState"), StartFromFixedState = Flag(source, "StartFromFixedState"),
                UseEnabledCallbacks = Flag(source, "UseEnabledCallbacks"),
                OnInCompleted = Field(source, "OnInCompleted") as UnityEvent,
                OnOutCompleted = Field(source, "OnOutCompleted") as UnityEvent };
        }

        // Can be called in an Editor installer and serialized into the scene.
        // Runtime use reads configuration once; it creates no UI objects.
        public static Track Capture(Component source)
        {
            if (!source) throw new ArgumentNullException(nameof(source));
            if (Flag(source, "Loop") || Flag(source, "UseGerpInterpolation"))
                throw new NotSupportedException("Loop/Gerp tracks require their original native branch.");
            string name = source.GetType().Name;
            Property property;
            if (name == "LocalScaleAnimation") property = Property.LocalScale;
            else if (name == "AnchoredPositionAnimation") property = Property.AnchoredPosition;
            else if (name == "GraphicAlphaAnimation") property = Property.GraphicAlpha;
            else if (name == "CanvasGroupAlphaAnimation") property = Property.CanvasGroupAlpha;
            else throw new NotSupportedException("Unrecovered animation track: " + name);
            return new Track { Source = source, Target = Field(source, "Target") as Component,
                AnimatedProperty = property, InitialState = Flag(source, "InitialState"),
                StartFromFixedState = Flag(source, "StartFromFixedState"),
                InValue = Vector(Field(source, "InValue")), OutValue = Vector(Field(source, "OutValue")),
                InDuration = Number(source, "InDuration"), OutDuration = Number(source, "OutDuration"),
                InDelay = Number(source, "InDelay"), OutDelay = Number(source, "OutDelay"),
                InSamples = CaptureEase(source, true), OutSamples = CaptureEase(source, false),
                OnInStarted = Field(source, "OnInStarted") as UnityEvent,
                OnInCompleted = Field(source, "OnInCompleted") as UnityEvent,
                OnOutStarted = Field(source, "OnOutStarted") as UnityEvent,
                OnOutCompleted = Field(source, "OnOutCompleted") as UnityEvent };
        }

        static float[] CaptureEase(Component source, bool entering)
        {
            string side = entering ? "In" : "Out";
            AnimationCurve curve = null;
            int ease = Convert.ToInt32(Field(source, side + "Ease"));
            int count = 256; // JTNativeEaseFunctions.CompileFunctionPointers.
            if (Flag(source, "AllowCustom" + side + "Ease"))
            {
                object selector = Field(source, side + "EaseSelector");
                if (Convert.ToInt32(Field(selector, "Type")) == 5)
                {
                    object asset = Field(selector, "EaseAsset");
                    curve = Field(asset, "Curve") as AnimationCurve;
                    count = Convert.ToInt32(Field(asset, "SampleCount"));
                    if (curve == null || count < 2) throw new InvalidOperationException("Original custom curve is missing.");
                }
                else ease = Convert.ToInt32(Field(selector, "Ease"));
            }
            var samples = new float[count];
            float step = 1f / (count - 1);
            for (int i = 0; i < count; i++)
            {
                float t = i == count - 1 ? 1f : step * i;
                samples[i] = curve != null ? curve.Evaluate(t) : BuiltIn(ease, t);
            }
            return samples;
        }

        static float BuiltIn(int ease, float t)
        {
            switch (ease)
            {
                case 0: return t;
                case 1: return t * t;
                case 2: return t * (2f - t);
                case 3: return t < .5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
                case 4: return (float)Math.Pow(t, 5d);
                case 5: return 1f - (float)Math.Pow(1f - t, 5d);
                case 6: return t < .5f ? 16f * (float)Math.Pow(t, 5d) : 1f - .5f * (float)Math.Pow(2f - 2f * t, 5d);
                case 7:
                    // JTEase.InBack, 0x3FA9798. The title's authored OUT
                    // selector has a curve reference but AllowCustomOutEase
                    // is false; the original takes this built-in branch.
                    return (float)Math.Pow(t, 3d) * 2.701580047607422f
                        + (t * -1.7015800476074219f) * t;
                case 28: return t * t * t;
                case 29: { float p = t - 1f; return p * p * p + 1f; }
                default: throw new NotSupportedException("Ease " + ease + " is outside the inspected popup tracks.");
            }
        }

        static object Field(object value, string name)
        {
            if (value == null) return null;
            for (Type type = value.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (field != null) return field.GetValue(value);
            }
            return null;
        }
        static bool Flag(object source, string name) { return Convert.ToBoolean(Field(source, name)); }
        static float Number(object source, string name) { return Convert.ToSingle(Field(source, name)); }
        static Vector3 Vector(object value)
        {
            if (value is Vector3) return (Vector3)value;
            if (value is Vector2) return (Vector2)value;
            return new Vector3(Convert.ToSingle(value), 0f, 0f);
        }
        static Vector3 ReadValue(Track track)
        {
            if (track.AnimatedProperty == Property.LocalScale) return ((Transform)track.Target).localScale;
            if (track.AnimatedProperty == Property.AnchoredPosition) return ((RectTransform)track.Target).anchoredPosition;
            if (track.AnimatedProperty == Property.CanvasGroupAlpha) return new Vector3(((CanvasGroup)track.Target).alpha, 0, 0);
            return new Vector3(((Graphic)track.Target).color.a, 0f, 0f);
        }
        static void WriteValue(Track track, Vector3 value)
        {
            if (track.AnimatedProperty == Property.LocalScale) ((Transform)track.Target).localScale = value;
            else if (track.AnimatedProperty == Property.AnchoredPosition) ((RectTransform)track.Target).anchoredPosition = value;
            else if (track.AnimatedProperty == Property.CanvasGroupAlpha) ((CanvasGroup)track.Target).alpha = value.x;
            else { Graphic graphic = (Graphic)track.Target; Color color = graphic.color; color.a = value.x; graphic.color = color; }
        }
    }
}
