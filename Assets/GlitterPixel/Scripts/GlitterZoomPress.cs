using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterZoomPress : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerEnterHandler,IPointerExitHandler
    {
        public Button button;
        public GlitterZoomIcon icon;
        bool held;
        public void OnPointerDown(PointerEventData e){if(e.button!=PointerEventData.InputButton.Left||!button.IsInteractable())return;held=true;icon.SetPressed(true);}
        public void OnPointerUp(PointerEventData e){held=false;icon.SetPressed(false);}
        public void OnPointerEnter(PointerEventData e){if(held&&button.IsInteractable())icon.SetPressed(true);}
        public void OnPointerExit(PointerEventData e){icon.SetPressed(false);}
        void OnDisable(){held=false;if(icon!=null)icon.SetPressed(false);}
    }
}
