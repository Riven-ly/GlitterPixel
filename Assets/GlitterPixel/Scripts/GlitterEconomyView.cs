using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // All controls below are children of ToolPurchase; no unlock or receipt view is held here.
    public sealed class GlitterEconomyView : MonoBehaviour
    {
        public RectTransform purchaseCard,freeButton;
        public Image purchaseShade,purchaseIcon;
        public Text purchaseTitle,purchaseDescription,purchaseQuantity,purchaseFree;
        readonly TextGenerator measure=new TextGenerator();
        bool hasData;
        RectTransform Root=>(RectTransform)transform;
        public void Show(GlitterPurchasePanelData data)
        {
            purchaseTitle.text=data.Title;purchaseDescription.text=data.Description;
            purchaseQuantity.text=data.Quantity.ToString();purchaseFree.text=LanguageManager.Instance.GetText("Claim");
            purchaseIcon.sprite=data.Icon;
            hasData=true;SetPurchaseReceiving(false);LayoutPurchase();
        }
        void OnRectTransformDimensionsChange(){if(hasData)LayoutPurchase();}
        static void Rect(RectTransform r,float x,float y,float width,float height)=>GlitterUILayout.SetRect(r,new UnityEngine.Rect(x,y,width,height));
        float Width(Text text,string value,int size)
        {var settings=text.GetGenerationSettings(new Vector2(15000,15000));settings.fontSize=size;settings.scaleFactor=1;return measure.GetPreferredWidth(value,settings);}
        public void LayoutPurchase()
        {
            purchaseTitle.fontSize=90;Rect(purchaseTitle.rectTransform,99,0,738,Mathf.Max(123,purchaseTitle.fontSize*1.5f));
            float description=GlitterLocalCardLayout.DescriptionHeight(purchaseDescription,99),extra=description-99;
            Rect(purchaseDescription.rectTransform,52.5f,459,831,description);GlitterUILayout.SetSize(purchaseCard,new Vector2(936,780+extra));
            Rect(freeButton,117,576+extra,702,154);
            float quantityWidth=Width(purchaseQuantity,purchaseQuantity.text,63);
            purchaseQuantity.fontSize=Mathf.Min(63,Mathf.Max(18,Mathf.FloorToInt(63*111/Mathf.Max(quantityWidth,1))));
            float h=Mathf.Max(81,purchaseQuantity.fontSize*1.5f);Rect(purchaseQuantity.rectTransform,513,456-h-12,123,h);
            purchaseFree.fontSize=75;GlitterLocalCardLayout.CenterCard(Root,purchaseCard);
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
