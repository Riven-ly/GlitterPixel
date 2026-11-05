using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomePreviewPress : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        public GlitterApp app;public Graphic[] graphics;
        void Tint(bool pressed){Color value=pressed&&!app.Modal?new Color(.96f,.96f,.96f,1):Color.white;foreach(var graphic in graphics)graphic.color=value;}
        public void OnPointerDown(PointerEventData data){if(data.button==PointerEventData.InputButton.Left&&GetComponent<Button>().interactable)Tint(true);}
        public void OnPointerUp(PointerEventData data)=>Tint(false);
        public void OnPointerExit(PointerEventData data)=>Tint(false);
        void OnDisable()=>Tint(false);
    }
}
