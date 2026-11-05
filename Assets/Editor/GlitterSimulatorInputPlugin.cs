using UnityEditor;
using UnityEditor.DeviceSimulation;
using UnityEngine.EventSystems;
using SimulatorTouchEvent = UnityEditor.DeviceSimulation.TouchEvent;
using SimulatorTouchPhase = UnityEditor.DeviceSimulation.TouchPhase;
using LegacyTouchPhase = UnityEngine.TouchPhase;

namespace GlitterPixel.Editor
{
    public sealed class GlitterSimulatorInputPlugin : DeviceSimulatorPlugin
    {
        static GlitterSimulatorInputPlugin activeSource;
        EditorWindow sourceWindow;

        public override string title => "Glitter Input";

        public override void OnCreate()
        {
            deviceSimulator.touchScreenInput += OnTouch;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public override void OnDestroy()
        {
            deviceSimulator.touchScreenInput -= OnTouch;
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            Release(!EditorApplication.isPlaying);
        }

        void OnTouch(SimulatorTouchEvent touch)
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused)
                return;

            if (activeSource == this && sourceWindow != EditorWindow.focusedWindow)
                Release(false);

            if (touch.phase == SimulatorTouchPhase.Began && (activeSource != this || !GlitterTouchInput.IsSimulated))
            {
                if (activeSource != null)
                    activeSource.Release(false);
                activeSource = this;
                sourceWindow = EditorWindow.focusedWindow;
                GlitterTouchInput.BeginSimulation();
                InstallInput();
            }

            if (activeSource != this)
                return;

            LegacyTouchPhase phase;
            switch (touch.phase)
            {
                case SimulatorTouchPhase.Began: phase = LegacyTouchPhase.Began; break;
                case SimulatorTouchPhase.Moved: phase = LegacyTouchPhase.Moved; break;
                case SimulatorTouchPhase.Ended: phase = LegacyTouchPhase.Ended; break;
                case SimulatorTouchPhase.Canceled: phase = LegacyTouchPhase.Canceled; break;
                case SimulatorTouchPhase.Stationary: phase = LegacyTouchPhase.Stationary; break;
                default: return;
            }
            GlitterTouchInput.EnqueueSimulatorTouch(touch.touchId, touch.position, phase);
        }

        void OnEditorUpdate()
        {
            if (!EditorApplication.isPlaying)
            {
                if (activeSource == this)
                    Release(true);
                else if (activeSource == null && GlitterTouchInput.IsSimulated)
                    GlitterTouchInput.ResetSimulation();
                return;
            }

            if (activeSource != this)
                return;
            if (EditorApplication.isPaused || sourceWindow == null || sourceWindow != EditorWindow.focusedWindow)
            {
                Release(false);
                return;
            }
            if (GlitterTouchInput.IsSimulated)
                InstallInput();
        }

        void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                if(state==PlayModeStateChange.ExitingPlayMode&&activeSource==this)
                    SessionState.SetString("GlitterPixel.SimulatorInput.LastCounts",GlitterTouchInput.DescribeSimulation());
                if (activeSource == this)
                    Release(true);
                else if (activeSource == null)
                    GlitterTouchInput.ResetSimulation();
            }
        }

        void Release(bool reset)
        {
            if (activeSource != this)
                return;
            activeSource = null;
            sourceWindow = null;
            if (reset)
                GlitterTouchInput.ResetSimulation();
            else
                GlitterTouchInput.EndSimulation();
        }

        static void InstallInput()
        {
            if (EventSystem.current != null)
                GlitterSimulatorBaseInput.Install(EventSystem.current);
        }
    }
}
