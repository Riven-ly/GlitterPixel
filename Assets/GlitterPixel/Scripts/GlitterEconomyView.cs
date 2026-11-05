using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    // All controls below are children of ToolPurchase; no unlock or receipt view is held here.
    public sealed class GlitterEconomyView : MonoBehaviour
    {
        public RectTransform purchaseCard,buyButton,freeButton,priceRow,freeRow;
        public Image purchaseShade,freeIcon,buyIcon,purchaseIcon;
        public Text purchaseTitle,purchaseDescription,purchaseQuantity,purchasePrice,purchaseFree;
        public Button freeAction;
        readonly TextGenerator measure=new TextGenerator();
        Vector2 previousSize;
        Rect previousSafe;
        bool hasData,canAfford;
        RectTransform Root=>(RectTransform)transform;
        public void Show(GlitterPurchasePanelData data)
        {
            purchaseTitle.text=data.Title;purchaseDescription.text=data.Description;
            purchaseQuantity.text="×"+data.Quantity;purchasePrice.text=data.Price.ToString();purchaseFree.text="CLAIM";
            purchaseIcon.sprite=data.Icon;if(freeAction)freeAction.interactable=data.FreeAvailable;
            hasData=true;SetPurchaseReceiving(false);LayoutPurchase(data.Coins>=data.Price);
        }
        void Update()
        {
            if(!hasData)return;
            if(Root.rect.size==previousSize&&Screen.safeArea==previousSafe)return;
            LayoutPurchase(canAfford);
        }
        static void Rect(RectTransform r,float x,float y,float width,float height)=>GlitterUILayout.SetRect(r,new UnityEngine.Rect(x,y,width,height));
        float Width(Text text,string value,int size)
        {var settings=text.GetGenerationSettings(new Vector2(15000,15000));settings.fontSize=size;settings.scaleFactor=1;return measure.GetPreferredWidth(value,settings);}
        void Caption(Text text,Image icon,RectTransform row,string value,float iconWidth,float separation,float top)
        {
            float measured=Width(text,value,75),available=372-iconWidth-separation-12;
            text.fontSize=Mathf.Min(75,Mathf.Max(30,Mathf.FloorToInt(75*available/Mathf.Max(measured,1))));
            float captionWidth=Width(text,value,text.fontSize),total=iconWidth+separation+captionWidth;
            Rect(icon.rectTransform,(372-total)*.5f,(156-icon.rectTransform.sizeDelta.y)*.5f,iconWidth,icon.rectTransform.sizeDelta.y);
            Rect(text.rectTransform,(372-total)*.5f+iconWidth+separation,top,captionWidth,156);
        }
        public void LayoutPurchase(bool affordable)
        {
            canAfford=affordable;previousSize=Root.rect.size;previousSafe=Screen.safeArea;
            purchaseTitle.fontSize=90;Rect(purchaseTitle.rectTransform,99,0,738,Mathf.Max(123,purchaseTitle.fontSize*1.5f));
            float description=GlitterLocalCardLayout.DescriptionHeight(purchaseDescription,99),extra=description-99;
            Rect(purchaseDescription.rectTransform,52.5f,459,831,description);GlitterUILayout.SetSize(purchaseCard,new Vector2(936,780+extra));
            Rect(buyButton,27,576+extra,420,177);Rect(freeButton,489,576+extra,420,177);
            float quantityWidth=Width(purchaseQuantity,purchaseQuantity.text,63);
            purchaseQuantity.fontSize=Mathf.Min(63,Mathf.Max(18,Mathf.FloorToInt(63*111/Mathf.Max(quantityWidth,1))));
            float h=Mathf.Max(81,purchaseQuantity.fontSize*1.5f);Rect(purchaseQuantity.rectTransform,513,456-h-12,123,h);
            Caption(purchasePrice,buyIcon,priceRow,purchasePrice.text,81,15,-1.5f);
            Caption(purchaseFree,freeIcon,freeRow,purchaseFree.text,freeIcon.gameObject.activeSelf?85.5f:0,freeIcon.gameObject.activeSelf?40.5f:0,-6.75f);
            Color tint=canAfford?Color.white:new Color(.72f,.72f,.72f,1);
            buyButton.GetComponent<Image>().color=tint;buyIcon.color=tint;purchasePrice.color=tint;
            var outline=purchasePrice.GetComponent<GlitterTextOutline>();if(outline)outline.stroke=new Color32(76,136,19,255)*tint;
            purchasePrice.SetVerticesDirty();GlitterLocalCardLayout.CenterCard(Root,purchaseCard);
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
