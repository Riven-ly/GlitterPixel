using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
#endif

namespace GlitterPixel
{
    // UI and gesture polling must observe the same touch phase for the whole player frame.
    public static class GlitterTouchInput
    {
        public static bool TouchSupported => IsSimulated || Input.touchSupported;
        public static int TouchCount => IsSimulated ? (hasTouch ? 1 : 0) : Input.touchCount;
        public static bool MouseAllowed => !IsSimulated;
        public static float UnscaledTime => IsSimulated ? inputTime : Time.unscaledTime;
        public static Touch GetTouch(int index)
        {
            if (!IsSimulated) return Input.GetTouch(index);
            if (index != 0 || !hasTouch) throw new System.IndexOutOfRangeException();
            return currentTouch;
        }

        static bool hasTouch;
        static Touch currentTouch;
        static float inputTime;
#if UNITY_EDITOR
        struct Sample
        {
            public Touch touch;
            public float time;
        }
        static readonly List<Sample> pending = new List<Sample>();
        static int head, lastFrame = -1, closingFrames;
        static bool simulated, closing, held;
        static double clockOffset;
        public static bool IsSimulated => simulated;
        public static int ReceivedPresses { get; private set; }
        public static int ReceivedReleases { get; private set; }
        public static int DeliveredPresses { get; private set; }
        public static int DeliveredReleases { get; private set; }
        public static int NativePresses { get; private set; }
        public static int NativeReleases { get; private set; }
        public static string DescribeSimulation() => $"Simulator received={ReceivedPresses}/{ReceivedReleases}; queued source delivered={DeliveredPresses}/{DeliveredReleases}; legacy Input observed={NativePresses}/{NativeReleases}; pending={pending.Count-head}; active={simulated}";

        public static void BeginSimulation()
        {
            if (simulated) { closing = false; closingFrames = 0; return; }
            ResetSimulation();
            ReceivedPresses = ReceivedReleases = DeliveredPresses = DeliveredReleases = NativePresses = NativeReleases = 0;
            simulated = true;
            clockOffset = Time.unscaledTime - UnityEditor.EditorApplication.timeSinceStartup;
            inputTime = Time.unscaledTime;
        }

        public static void EnqueueSimulatorTouch(int id, Vector2 position, TouchPhase phase)
        {
            if (!simulated) BeginSimulation();
            if (phase == TouchPhase.Began) ReceivedPresses++;
            if (phase == TouchPhase.Ended) ReceivedReleases++;
            var sample = new Sample
            {
                touch = new Touch { fingerId = id, position = position, rawPosition = position,
                    phase = phase, type = TouchType.Direct, tapCount = 1, pressure = 1, maximumPossiblePressure = 1 },
                time = (float)(UnityEditor.EditorApplication.timeSinceStartup + clockOffset)
            };
            // Mouse motion can be more frequent than player updates. Only motion is coalesced;
            // every press and release remains in order, including two clicks in one Editor tick.
            int last = pending.Count - 1;
            if (last >= head && (phase == TouchPhase.Moved || phase == TouchPhase.Stationary) &&
                (pending[last].touch.phase == TouchPhase.Moved || pending[last].touch.phase == TouchPhase.Stationary) &&
                pending[last].touch.fingerId == id) pending[last] = sample;
            else pending.Add(sample);
        }

        public static void EndSimulation()
        {
            if (!simulated || closing) return;
            pending.Clear(); head = 0;
            closing = true; closingFrames = 0;
            if (held)
                EnqueueSimulatorTouch(currentTouch.fingerId, currentTouch.position, TouchPhase.Canceled);
        }

        // Called only by the early runtime Update, never by Editor polling or property getters.
        public static void AdvanceFrame()
        {
            if (!simulated || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            for (int i=0;i<Input.touchCount;i++)
            {
                var native=Input.GetTouch(i);
                if(native.phase==TouchPhase.Began)NativePresses++;
                if(native.phase==TouchPhase.Ended)NativeReleases++;
            }
            hasTouch = false;
            if (head < pending.Count)
            {
                var sample = pending[head++];
                var previousPosition = currentTouch.position;
                float previousTime = inputTime;
                currentTouch = sample.touch;
                if(currentTouch.phase==TouchPhase.Began)DeliveredPresses++;
                if(currentTouch.phase==TouchPhase.Ended)DeliveredReleases++;
                currentTouch.deltaPosition = currentTouch.phase == TouchPhase.Began ? Vector2.zero : currentTouch.position - previousPosition;
                currentTouch.deltaTime = Mathf.Max(0, sample.time - previousTime);
                inputTime = sample.time;
                hasTouch = true;
                held = currentTouch.phase != TouchPhase.Ended && currentTouch.phase != TouchPhase.Canceled;
                if (head == pending.Count) { pending.Clear(); head = 0; }
                return;
            }
            inputTime = Mathf.Max(inputTime, (float)(UnityEditor.EditorApplication.timeSinceStartup + clockOffset));
            if (held)
            {
                currentTouch.phase = TouchPhase.Stationary;
                currentTouch.deltaPosition = Vector2.zero;
                currentTouch.deltaTime = 0;
                hasTouch = true;
            }
            else if (closing && ++closingFrames >= 2) ResetSimulation();
        }

        public static void ResetSimulation()
        {
            pending.Clear(); head = 0; lastFrame = -1; closingFrames = 0;
            simulated = closing = held = hasTouch = false;
            currentTouch = default; inputTime = 0; clockOffset = 0;
        }
#else
        public static bool IsSimulated => false;
#endif
    }
}
