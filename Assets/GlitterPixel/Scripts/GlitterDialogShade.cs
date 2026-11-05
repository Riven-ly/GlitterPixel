using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace GlitterPixel
{
    public sealed class GlitterDialogShade : MonoBehaviour,IPointerDownHandler
    {
        public UnityEvent pressed=new UnityEvent();
        public void OnPointerDown(PointerEventData data)
        {if(data.button==PointerEventData.InputButton.Left)pressed.Invoke();}
    }
}
