using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // All controls below are children of ToolPurchase; no unlock or receipt view is held here.
    public sealed class GlitterEconomyView : MonoBehaviour
    {
        public RectTransform purchaseCard;
        public Image purchaseShade,purchaseIcon;
        public Text purchaseTitle,purchaseDescription,purchaseQuantity,purchaseFree;
        public Sprite magicPurchaseIcon;
        public void Show(GlitterPurchasePanelData data)
        {
            purchaseTitle.text=data.Title;purchaseDescription.text=data.Description;
            purchaseQuantity.text=$"x {data.Quantity}";purchaseFree.text=LanguageManager.Instance.GetText("Claim");
            purchaseIcon.sprite=data.ToolId=="magic"&&magicPurchaseIcon?magicPurchaseIcon:data.Icon;
            SetPurchaseReceiving(false);
        }
        public void SetPurchaseReceiving(bool value){purchaseCard.gameObject.SetActive(!value);purchaseShade.gameObject.SetActive(!value);}
    }

    public static class GlitterLocalCardLayout
    {
        public static float DescriptionHeight(Text text,float minimum)
        {
            text.fontSize=60;text.horizontalOverflow=HorizontalWrapMode.Wrap;
            var settings=text.GetGenerationSettings(new Vector2(831,15000));settings.scaleFactor=1;settings.lineSpacing=1;
            var measure=new TextGenerator();measure.Populate(text.text,settings);
            int lines=measure.lineCount;float line=text.fontSize*1.5f;text.lineSpacing=1-18/line;
            return minimum+Mathf.Max(0,lines*line-18*Mathf.Max(lines-1,0)+24-minimum);
        }
        public static void CenterCard(RectTransform root,RectTransform card)
        {
            float pixels=GlitterUICoordinates.PixelsPerUnit(root);var safe=Screen.safeArea;
            float width=safe.width/pixels,height=safe.height/pixels;var size=card.rect.size;
            float unit=Mathf.Min(1,Mathf.Min(width/960,height/Mathf.Max(915,size.y+108)));
            card.localScale=Vector3.one*unit;var center=GlitterPanelGeometry.Point(root,safe.center);
            GlitterUILayout.SetPivotPosition(card,center+new Vector2((card.pivot.x-.5f)*size.x,(.5f-card.pivot.y)*size.y-27)*unit);
        }
    }
}
