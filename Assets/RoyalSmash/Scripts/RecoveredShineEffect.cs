using TMPro;
using UnityEngine;
using ShineData = RoyalSmash.RecoveredData.Core.ShineEffectController;

namespace RoyalSmash.Reconstruction
{
    /// <summary>ShineEffectController native 0x3B3C110-0x3B3C7F4, original serialized material.</summary>
    [DisallowMultipleComponent]
    public sealed class RecoveredShineEffect : MonoBehaviour
    {
        public ShineData Original;
        TMP_Text targetText;
        Material Material => Original ? Original.textMaterial as Material : null;
        static readonly int Trigger = Shader.PropertyToID("_ShineTrigger");
        static readonly int Activation = Shader.PropertyToID("_ActivationTime");
        static readonly int Interval = Shader.PropertyToID("_ShineInterval");
        static readonly int Duration = Shader.PropertyToID("_ShineDuration");
        static readonly int Width = Shader.PropertyToID("_ShineWidth");
        static readonly int Margin = Shader.PropertyToID("_ShineMargin");
        static readonly int Strength = Shader.PropertyToID("_ShineStrength");
        static readonly int Direction = Shader.PropertyToID("_ShineDirection");
        static readonly int Start = Shader.PropertyToID("_ShineStart");
        static readonly int End = Shader.PropertyToID("_ShineEnd");

        void OnEnable()
        {
            if (!Original) Original = GetComponent<ShineData>();
            if (!Original) return;
            targetText = Original.targetText as TMP_Text;
            if (!targetText) targetText = GetComponent<TMP_Text>();
            ApplyShineParameters();
            var material = Material;
            if (!material) return;
            material.SetFloat(Trigger, 1f);
            // Original float constant at ELF VA 0x15F5A88.
            material.SetFloat(Activation, Time.time - 1.2f);
        }

        void OnDisable()
        {
            var material = Material;
            if (material) material.SetFloat(Trigger, 0f);
        }

        void Update()
        {
            if (!Original) return;
            if (Original.liveUpdate) ApplyShineParameters();
            else if (Original.autoFitToText) UpdateSweepRange();
        }

        public void ApplyShineParameters()
        {
            var material = Material;
            if (!material) return;
            material.SetFloat(Interval, Original.interval);
            material.SetFloat(Duration, Original.duration);
            material.SetFloat(Width, Original.width);
            material.SetFloat(Margin, Original.margin);
            material.SetFloat(Strength, Original.strength);
            material.SetVector(Direction, new Vector4(Original.direction.x, Original.direction.y, 0f, 0f));
            UpdateSweepRange();
        }

        void UpdateSweepRange()
        {
            var material = Material;
            if (!material) return;
            Vector2 direction = Original.direction.sqrMagnitude > 0.000001f ? Original.direction.normalized : Vector2.right;
            float start = Original.manualStart;
            float end = Original.manualEnd;
            if (Original.autoFitToText && targetText)
            {
                var bounds = targetText.textBounds;
                var matrix = targetText.transform.localToWorldMatrix;
                float min = float.MaxValue;
                float max = float.MinValue;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    Vector3 local = new Vector3(bounds.center.x + x * bounds.extents.x,
                        bounds.center.y + y * bounds.extents.y, bounds.center.z);
                    var world = matrix.MultiplyPoint3x4(local);
                    float projection = direction.x * world.x + direction.y * world.y;
                    min = Mathf.Min(min, projection);
                    max = Mathf.Max(max, projection);
                }
                if (max - min > 0.0001f) { start = min; end = max; }
            }
            material.SetFloat(Start, start);
            material.SetFloat(End, end);
        }
    }
}
