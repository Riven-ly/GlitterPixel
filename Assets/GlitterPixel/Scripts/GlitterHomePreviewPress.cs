using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterHomePreviewPress : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        public Graphic[] graphics;
        void Tint(bool pressed){Color value=pressed&&!GlitterArtworkCoordinates.InputBlocked?new Color(.96f,.96f,.96f,1):Color.white;if(graphics!=null)foreach(var graphic in graphics)if(graphic!=null)graphic.color=value;}
        public void OnPointerDown(PointerEventData data){if(data.button==PointerEventData.InputButton.Left&&GetComponent<Button>().interactable)Tint(true);}
        public void OnPointerUp(PointerEventData data)=>Tint(false);
        public void OnPointerExit(PointerEventData data)=>Tint(false);
        void OnDisable()=>Tint(false);
    }
}
