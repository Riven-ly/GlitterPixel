using System;
using UnityEngine;
namespace GlitterPixel
{
    [DefaultExecutionOrder(-2000)]
    public sealed class GlitterGuideInput:MonoBehaviour
    {
        public event Action InputTick,KeyboardInput;
        void Awake(){useGUILayout=false;}
        void Update()=>InputTick?.Invoke();
        void OnGUI(){if(Event.current.type==EventType.KeyDown||Event.current.type==EventType.KeyUp)KeyboardInput?.Invoke();}
    }
}
