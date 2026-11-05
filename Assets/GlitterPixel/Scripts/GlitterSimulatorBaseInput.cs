#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    // Runtime-only component in the Editor. No scene/prefab serialization or player-build changes.
    [DefaultExecutionOrder(-10000)]
    public sealed class GlitterSimulatorBaseInput : BaseInput
    {
        StandaloneInputModule module;
        BaseInput previous;

        public static void Install(EventSystem eventSystem)
        {
            if (!Application.isPlaying || !eventSystem) return;
            var inputModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (!inputModule) return;
            var adapter = eventSystem.GetComponent<GlitterSimulatorBaseInput>();
            if (!adapter) adapter = eventSystem.gameObject.AddComponent<GlitterSimulatorBaseInput>();
            if (inputModule.inputOverride == adapter) return;
            adapter.module = inputModule;
            adapter.previous = inputModule.inputOverride;
            inputModule.inputOverride = adapter;
        }

        void Update() => GlitterTouchInput.AdvanceFrame();
        public override bool touchSupported => GlitterTouchInput.IsSimulated || (previous ? previous.touchSupported : base.touchSupported);
        public override int touchCount => GlitterTouchInput.IsSimulated ? GlitterTouchInput.TouchCount : previous ? previous.touchCount : base.touchCount;
        public override Touch GetTouch(int index) => GlitterTouchInput.IsSimulated ? GlitterTouchInput.GetTouch(index) : previous ? previous.GetTouch(index) : base.GetTouch(index);
        public override bool mousePresent => GlitterTouchInput.MouseAllowed && (previous ? previous.mousePresent : base.mousePresent);
        public override bool GetMouseButtonDown(int button) => GlitterTouchInput.MouseAllowed && (previous ? previous.GetMouseButtonDown(button) : base.GetMouseButtonDown(button));
        public override bool GetMouseButtonUp(int button) => GlitterTouchInput.MouseAllowed && (previous ? previous.GetMouseButtonUp(button) : base.GetMouseButtonUp(button));
        public override bool GetMouseButton(int button) => GlitterTouchInput.MouseAllowed && (previous ? previous.GetMouseButton(button) : base.GetMouseButton(button));
        public override Vector2 mousePosition => previous ? previous.mousePosition : base.mousePosition;
        public override Vector2 mouseScrollDelta => previous ? previous.mouseScrollDelta : base.mouseScrollDelta;
        public override float GetAxisRaw(string axisName) => previous ? previous.GetAxisRaw(axisName) : base.GetAxisRaw(axisName);
        public override bool GetButtonDown(string buttonName) => previous ? previous.GetButtonDown(buttonName) : base.GetButtonDown(buttonName);

        protected override void OnDestroy()
        {
            if (module && module.inputOverride == this) module.inputOverride = previous;
            base.OnDestroy();
        }
    }
}
#endif
