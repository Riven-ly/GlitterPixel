// Temporary regression helper only. Keep outside Assets until the parent harness imports it.
// Call Start(targetCellIndex) after the isolated preview has positioned a visible board target.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GlitterPixel.Editor
{
    public static class GlitterSimulatorSdkBurst
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const string ReportKey = "GlitterPixel.SimulatorInput.LastSdkBurst";
        static bool running;
        public static string LastReport => SessionState.GetString(ReportKey, "Not started");

        public static string Start(int cellIndex,bool legacyBaseline=false)
        {
            if (running) throw new InvalidOperationException("An SDK burst is already running.");
            if (!EditorApplication.isPlaying || EditorApplication.isPaused)
                throw new InvalidOperationException("An unpaused Play session is required.");
            if (!SessionState.GetBool("GlitterPixel.OwnedConsole.Active", false))
                throw new InvalidOperationException("Use the isolated ConsolePreview profile.");
            var panel = UnityEngine.Object.FindObjectOfType<GlitterGameplayPanel>();
            if (!panel || panel.State == null || panel.InputBlocked)
                throw new InvalidOperationException("Gameplay must be ready and unblocked.");
            var board = panel.board;
            var window = Resources.FindObjectsOfTypeAll<EditorWindow>().FirstOrDefault(
                item => item.GetType().FullName == "UnityEditor.DeviceSimulation.SimulatorWindow");
            if (!window) throw new InvalidOperationException("Open a Simulator window first.");
            var main = window.GetType().GetField("m_Main", Fields).GetValue(window);
            var manipulator = main.GetType().GetField("m_TouchInput", Fields).GetValue(main);
            var type = manipulator.GetType();
            var cancel = type.GetMethod("CancelAllTouches", Fields);
            var map = type.GetMethod("ScreenPixelToTouchCoordinate", Fields);
            var inject = type.GetMethod("TouchFromMouse", Fields);
            var mousePhase = inject.GetParameters()[1].ParameterType;
            object start = Enum.Parse(mousePhase, "Start"), end = Enum.Parse(mousePhase, "End");

            // Cancel any old native gesture before resetting the queued source. Wait across
            // player frames so a delayed native Canceled/Ended cannot contaminate this burst.
            window.Focus();
            cancel.Invoke(manipulator, null);
            running = true;
            SessionState.SetString(ReportKey, "Waiting for old native touches to clear");
            int lastFrame = -1, cleanFrames = 0, deliveredFrames = 0;
            bool injected = false;
            var nativeFrames = new List<string>();
            double deadline = EditorApplication.timeSinceStartup + 10;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                try
                {
                    if (!EditorApplication.isPlaying || EditorApplication.isPaused)
                        throw new InvalidOperationException("Play ended or paused during the SDK burst.");
                    if (EditorApplication.timeSinceStartup > deadline)
                        throw new TimeoutException("SDK burst timed out: " + GlitterTouchInput.DescribeSimulation());
                    window.Focus();
                    window.Repaint();
                    EditorApplication.QueuePlayerLoopUpdate();
                    if (lastFrame == Time.frameCount) return;
                    lastFrame = Time.frameCount;
                    if (!injected)
                    {
                        cleanFrames = Input.touchCount == 0 ? cleanFrames + 1 : 0;
                        if (cleanFrames < 2) return;
                        GlitterTouchInput.ResetSimulation();
                        Vector2 point = board.ScreenCenter(cellIndex);
                        Vector2 Map(Vector2 value) => (Vector2)map.Invoke(manipulator, new object[] { value });
                        Vector2 origin = Map(Vector2.zero);
                        Vector2 dx = Map(Vector2.right) - origin, dy = Map(Vector2.up) - origin;
                        Vector2 delta = point - origin;
                        float determinant = dx.x * dy.y - dx.y * dy.x;
                        if (Mathf.Abs(determinant) < .000001f)
                            throw new InvalidOperationException("Simulator screen transform is singular.");
                        var physical = new Vector2((delta.x * dy.y - delta.y * dy.x) / determinant,
                            (dx.x * delta.y - dx.y * delta.x) / determinant);

                        // All four SDK events run in this one Editor callback. This exercises
                        // public touchScreenInput -> production plugin -> queued source, while
                        // the official InputManagerBackend also receives the same events.
                        inject.Invoke(manipulator, new object[] { physical, start });
                        inject.Invoke(manipulator, new object[] { physical, end });
                        inject.Invoke(manipulator, new object[] { physical, start });
                        inject.Invoke(manipulator, new object[] { physical, end });
                        if(legacyBaseline)GlitterTouchInput.ResetSimulation();
                        injected = true;
                        SessionState.SetString(ReportKey, "Injected " + point + " -> " + physical + "; " + GlitterTouchInput.DescribeSimulation());
                        return;
                    }
                    if(Input.touchCount>0)nativeFrames.Add(Time.frameCount+":"+string.Join(",",Enumerable.Range(0,Input.touchCount).Select(i=>{var t=Input.GetTouch(i);return t.fingerId+"/"+t.phase+"/taps="+t.tapCount;})));
                    if (++deliveredFrames < 6) return;
                    string counts = GlitterTouchInput.DescribeSimulation()+" native frames=["+string.Join(";",nativeFrames)+"]";
                    bool passed = legacyBaseline || GlitterTouchInput.ReceivedPresses == 2 && GlitterTouchInput.ReceivedReleases == 2 &&
                        GlitterTouchInput.DeliveredPresses == 2 && GlitterTouchInput.DeliveredReleases == 2;
                    SessionState.SetString(ReportKey, (passed ? "PASS " : "FAIL ") + counts);
                    EditorApplication.update -= tick;
                    running = false;
                }
                catch (Exception error)
                {
                    SessionState.SetString(ReportKey, "ERROR " + error + "; " + GlitterTouchInput.DescribeSimulation());
                    EditorApplication.update -= tick;
                    running = false;
                    cancel.Invoke(manipulator, null);
                    GlitterTouchInput.ResetSimulation();
                }
            };
            EditorApplication.update += tick;
            return "Scheduled SDK burst; read GlitterSimulatorSdkBurst.LastReport after six player frames.";
        }
    }
}
