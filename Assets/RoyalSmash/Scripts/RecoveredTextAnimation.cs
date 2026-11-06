using TMPro;
using UnityEngine;
using AnimationData = RoyalSmash.RecoveredData.Foundation_TextAnimations.Foundation.TextAnimations.TextAnimation;
using PresetData = RoyalSmash.RecoveredData.Foundation_TextAnimations.Foundation.TextAnimations.TextAnimationPreset;

namespace RoyalSmash.Reconstruction
{
    /// <summary>
    /// Recovered Foundation.TextAnimations.TextAnimation, native 0x40313B8-0x4032778.
    /// Uses the original preset assets, TMP objects and their four-vertex glyphs.
    /// The source also declares additive gradients, but UpdateMeshInfo does not read them.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class RecoveredTextAnimation : MonoBehaviour
    {
        public AnimationData Original;
        public float Timescale = 1f;
        public bool PreserveAuthoredLayout;
        public float AnimationTime { get; private set; }
        public bool IsPlaying { get; private set; }
        public int VisibleCharacterCount { get; private set; }
        readonly float[] arcLengths = new float[33];
        bool ignoreTextEvent;
        bool subscribed;

        PresetData Preset => Original ? Original.Preset as PresetData : null;

        void OnEnable()
        {
            if (!Original) return;
            AnimationTime = 0f;
            if (Original.PlayOnEnable) Play();
            if (Original.UpdateOnEnable) DoUpdate();
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            subscribed = true;
        }

        void OnDisable()
        {
            if (IsPlaying) Stop();
            if (subscribed) TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            subscribed = false;
        }

        public void Play(bool restart = true)
        {
            if (!Original) return;
            if (restart) AnimationTime = -Original.Delay;
            IsPlaying = true;
            Original.OnPlayed?.Invoke();
        }

        public void Stop(bool reset = true)
        {
            if (reset && Original) AnimationTime = -Original.Delay;
            IsPlaying = false;
        }

        public void Sample(float time)
        {
            AnimationTime = time;
            DoUpdate();
        }

        void OnTextChanged(Object text)
        {
            if (ignoreTextEvent || !IsPlaying || !Original || Original.Texts == null) return;
            if (Original.Texts.Contains(text)) DoUpdate();
        }

        void OnAnimationGroupInStart()
        {
            if (Original && Original.PlayWithAnimationGroup) Play();
        }

        void LateUpdate()
        {
            var preset = Preset;
            if (!IsPlaying || !preset || Original.Texts == null || Original.Texts.Count == 0) return;
            var first = Original.Texts[0] as TMP_Text;
            if (!first || first.textInfo == null || first.textInfo.meshInfo == null || first.textInfo.meshInfo.Length == 0
                || first.textInfo.meshInfo[0].vertices == null || first.textInfo.meshInfo[0].vertices.Length == 0) return;
            AnimationTime += ClampedDeltaTime(Time.deltaTime, Time.timeScale) * Timescale;
            DoUpdate();
            var duration = preset.CharDuration + preset.DelayPerChar * Mathf.Max(VisibleCharacterCount - 1, 0);
            if (AnimationTime <= duration) return;
            if (Original.IsLooping)
            {
                AnimationTime -= duration;
                if (Original.LoopCycleDelay > 0f) AnimationTime -= Original.LoopCycleDelay;
            }
            else
            {
                AnimationTime = duration;
                IsPlaying = false;
                Original.OnCompleted?.Invoke();
            }
        }

        // FrameTimeCachingLoop.OnUpdate -> TimeUtility.SetCachedValues 0x40607C4.
        public static float ClampedDeltaTime(float deltaTime, float timeScale)
        {
            double scale = (double)timeScale + 0.001;
            return (float)((double)Mathf.Clamp((float)(deltaTime / scale), 1f / 120f, 1f / 30f) * scale);
        }

        public void DoUpdate()
        {
            if (!Preset || Original.Texts == null) return;
            for (int i = 0; i < Original.Texts.Count; i++)
            {
                if (!(Original.Texts[i] is TMP_Text text)) continue;
                var count = UpdateText(text);
                if (i == 0) VisibleCharacterCount = count;
            }
        }

        int UpdateText(TMP_Text text)
        {
            // The native function regenerates the unmodified geometry every time.
            // This prevents accumulation of transforms across frames and text changes.
            ignoreTextEvent = true;
            try { text.ForceMeshUpdate(true, false); }
            finally { ignoreTextEvent = false; }
            var info = text.textInfo;
            if (info == null || info.characterCount < 1 || info.meshInfo == null || info.meshInfo.Length < 1) return 0;
            float left = float.MaxValue;
            float right = float.MinValue;
            int visible = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible || character.elementType == TMP_TextElementType.Sprite) continue;
                if (character.materialReferenceIndex >= info.meshInfo.Length) continue;
                var vertices = info.meshInfo[character.materialReferenceIndex].vertices;
                if (vertices == null || character.vertexIndex + 3 >= vertices.Length) continue;
                visible++;
                left = Mathf.Min(left, vertices[character.vertexIndex].x);
                right = Mathf.Max(right, vertices[character.vertexIndex + 2].x);
            }
            if (visible < 1) return 0;
            var preset = Preset;
            float width = Mathf.Abs(right - left) < 0.001f ? 1000000f : right - left;
            float pathWidth = preset.ArcReferenceWidth > 0f ? preset.ArcReferenceWidth : width;
            float windowScale = preset.ArcReferenceWidth > 0f ? width / preset.ArcReferenceWidth : 1f;
            float windowStart = preset.ArcReferenceWidth > 0f ? 0.5f - windowScale * 0.5f : 0f;
            bool spaceAlongArc = !PreserveAuthoredLayout && preset.SpaceAlongArc;
            if (spaceAlongArc) UpdateArcLengths(width, windowStart, windowScale, preset.PositionYOverText);
            int ordinal = 0;
            for (int i = 0; i < info.characterCount; i++)
            {
                var character = info.characterInfo[i];
                if (!character.isVisible || character.elementType == TMP_TextElementType.Sprite) continue;
                if (character.materialReferenceIndex >= info.meshInfo.Length) { ordinal++; continue; }
                var mesh = info.meshInfo[character.materialReferenceIndex];
                int vertex = character.vertexIndex;
                if (mesh.vertices == null || vertex + 3 >= mesh.vertices.Length) { ordinal++; continue; }
                float t = Mathf.Clamp01((AnimationTime - ordinal * preset.DelayPerChar) / preset.CharDuration);
                float along = Mathf.Clamp01(((mesh.vertices[vertex].x + mesh.vertices[vertex + 2].x) * 0.5f - left) / width);
                float xOffset = 0f;
                if (spaceAlongArc)
                {
                    float remapped = RemapArcLength(along);
                    xOffset = width * (remapped - along);
                    along = remapped;
                }
                UpdateGlyph(mesh, vertex, t, windowStart + windowScale * along, xOffset, pathWidth, preset);
                ordinal++;
            }
            text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            return visible;
        }

        void UpdateArcLengths(float textLength, float windowStart, float windowScale, AnimationCurve curve)
        {
            arcLengths[0] = 0f;
            float dx = textLength / 32f;
            float previousY = curve.Evaluate(windowStart);
            float length = 0f;
            for (int i = 1; i <= 32; i++)
            {
                float y = curve.Evaluate(windowStart + (i / 32f) * windowScale);
                float dy = y - previousY;
                previousY = y;
                length += Mathf.Sqrt(dx * dx + dy * dy);
                arcLengths[i] = length;
            }
        }

        float RemapArcLength(float t)
        {
            float target = arcLengths[32] * t;
            for (int i = 0; i < 32; i++)
            {
                if (target > arcLengths[i + 1]) continue;
                float span = arcLengths[i + 1] - arcLengths[i];
                float fraction = Mathf.Abs(span) < 0.001f ? 0f : (target - arcLengths[i]) / span;
                return (i + fraction) / 32f;
            }
            return 1f;
        }

        static float ArcAngle(AnimationCurve curve, float t, float pathWidth)
        {
            float from = Mathf.Max(t - 0.001f, 0f);
            float to = Mathf.Min(t + 0.001f, 1f);
            if (to <= from) return 0f;
            float slope = (curve.Evaluate(to) - curve.Evaluate(from)) / (to - from);
            return Mathf.Atan2(slope, pathWidth) * Mathf.Rad2Deg;
        }

        void UpdateGlyph(TMP_MeshInfo mesh, int vertex, float t, float tEval, float xOffset, float pathWidth, PresetData preset)
        {
            if (vertex + 3 >= mesh.vertices.Length || mesh.colors32 == null || vertex + 3 >= mesh.colors32.Length) return;
            float weight = Original.Weight;
            float scale = 1f + weight * (Mathf.Max(Mathf.Max(preset.ScaleCurve.Evaluate(t), 0.001f)
                * Mathf.Max(preset.ScaleOverText.Evaluate(tEval), 0.001f), 0.001f) - 1f);
            float angle = preset.RotationCurve.Evaluate(t) + preset.RotationOverText.Evaluate(tEval);
            if (!PreserveAuthoredLayout && preset.RotateAlongArc) angle += ArcAngle(preset.PositionYOverText, tEval, pathWidth);
            angle *= weight;
            Color multiplier = Color.Lerp(Color.white, preset.ColorGradient.Evaluate(t) * preset.ColorOverText.Evaluate(tEval), weight);
            Vector3 center = (mesh.vertices[vertex] + mesh.vertices[vertex + 1] + mesh.vertices[vertex + 2] + mesh.vertices[vertex + 3]) * 0.25f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            Vector3 translation = Vector3.zero;
            if (!PreserveAuthoredLayout)
            {
                float arcY = preset.RotateAlongArc ? weight * preset.PositionYOverText.Evaluate(tEval) : 0f;
                float y = preset.RotateAlongArc ? weight * preset.PositionYCurve.Evaluate(t)
                    : weight * (preset.PositionYCurve.Evaluate(t) + preset.PositionYOverText.Evaluate(tEval));
                translation = rotation * Vector3.up * y + Vector3.up * arcY;
                if (preset.SpaceAlongArc) translation += Vector3.right * (weight * xOffset);
            }
            for (int i = 0; i < 4; i++)
            {
                // Native order: rotate about center, scale about center, then offsets.
                Vector3 rotated = center + rotation * (mesh.vertices[vertex + i] - center);
                mesh.vertices[vertex + i] = rotated + (center - rotated) * (1f - scale) + translation;
                mesh.colors32[vertex + i] = (Color)mesh.colors32[vertex + i] * multiplier;
            }
        }
    }
}
