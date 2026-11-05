using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterToolUnlockedView : MonoBehaviour
    {
        public RectTransform unlockCard;
        public Text unlockTitle,unlockDescription;
        public Image unlockIcon;
        Vector2 previousSize;
        Rect previousSafe;
        bool hasData;
        void Update(){if(hasData&&(((RectTransform)transform).rect.size!=previousSize||Screen.safeArea!=previousSafe))LayoutUnlock();}
        public void Show(GlitterUnlockPanelData data)
        {
            unlockTitle.text=data.Title;unlockDescription.text=data.Description;unlockIcon.sprite=data.Icon;hasData=true;LayoutUnlock();
        }
        public void LayoutUnlock()
        {
            previousSize=((RectTransform)transform).rect.size;previousSafe=Screen.safeArea;
            var settings=unlockTitle.GetGenerationSettings(new Vector2(15000,15000));settings.fontSize=63;settings.scaleFactor=1;
            float width=new TextGenerator().GetPreferredWidth(unlockTitle.text,settings);
            unlockTitle.fontSize=Mathf.Min(63,Mathf.Max(2,Mathf.FloorToInt(63*660/Mathf.Max(width,1))));
            Place(unlockTitle.rectTransform,99,0,738,144);
            float description=GlitterLocalCardLayout.DescriptionHeight(unlockDescription,126);
            Place(unlockDescription.rectTransform,52.5f,570,831,description);unlockCard.sizeDelta=new Vector2(936,780+description-126);
            GlitterLocalCardLayout.CenterCard((RectTransform)transform,unlockCard);
        }
        static void Place(RectTransform rect,float x,float y,float width,float height)
        {rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);}
    }
}
