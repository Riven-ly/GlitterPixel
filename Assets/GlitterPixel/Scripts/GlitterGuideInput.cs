using UnityEngine;

namespace GlitterPixel
{
    [DefaultExecutionOrder(-2000)]
    public sealed class GlitterGuideInput : MonoBehaviour
    {
        public GlitterApp app;
        void Awake(){useGUILayout=false;}
        void Update(){if(app.State!=null){app.TrackIdleHintInput();app.CaptureGuideInput();}}
        void OnGUI()
        {if(app.State!=null&&(Event.current.type==EventType.KeyDown||Event.current.type==EventType.KeyUp))app.IdleKeyboardInput();}
    }
}
