using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterSkinPickerView : MonoBehaviour
    {
        public RectTransform skinCard;
        public Button[] skinUses;
        public Text[] skinUseLabels;
        public Text skinStatus;
        public Sprite useTexture,inUseTexture;
        Vector2 previousSize;
        Rect previousSafe;
        void Update(){if(((RectTransform)transform).rect.size!=previousSize||Screen.safeArea!=previousSafe)LayoutSkins();}
        public void LayoutSkins()
        {
            var root=(RectTransform)transform;var safe=Screen.safeArea;float pixels=GlitterUICoordinates.PixelsPerUnit(root);
            previousSize=root.rect.size;previousSafe=safe;
            float width=safe.width/pixels,height=safe.height/pixels,unit=Mathf.Min(1,Mathf.Min(width/1020,height/(966+78)));
            var center=GlitterPanelGeometry.Point(root,safe.center);
            skinCard.pivot=new Vector2(.5f,.5f);GlitterUILayout.SetSize(skinCard,new Vector2(945,966));
            skinCard.localScale=Vector3.one*unit;GlitterUILayout.SetPivotPosition(skinCard,center+new Vector2(0,-3*unit));
        }
        public void SyncSkins(string selected,string reason)
        {
            reason=reason??"";string[] ids={"gem","yarn","shimmer"};
            for(int i=0;i<3;i++)
            {
                bool active=ids[i]==selected;skinUses[i].interactable=!active&&reason.Length==0;
                skinUseLabels[i].text=active?"In Use":"Use";skinUses[i].GetComponent<Image>().sprite=active?inUseTexture:useTexture;
                var stroke=skinUseLabels[i].GetComponent<GlitterTextOutline>();
                if(stroke)stroke.stroke=active?new Color32(108,166,81,255):new Color32(76,136,19,255);
                skinUseLabels[i].SetVerticesDirty();var opacity=skinUses[i].GetComponent<CanvasGroup>();
                if(opacity)opacity.alpha=!active&&reason.Length>0?.65f:1;
            }
            skinStatus.text=reason.Length>0?reason:"More styles coming soon!";LayoutSkins();
        }
    }
}
