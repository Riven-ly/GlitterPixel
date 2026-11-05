using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed class GlitterEconomyView : MonoBehaviour
    {
        public GlitterApp app;
        public RectTransform purchaseCard,unlockCard,buyButton,freeButton;
        public Image purchaseShade,unlockShade,receiptShade,freeIcon,buyIcon;
        public CanvasGroup receiptIconOpacity,receiptAmountOpacity;
        public RectTransform priceRow,freeRow;
        readonly TextGenerator measure=new TextGenerator();
        Vector2 previousSize;
        Rect previousSafe;
        void Update()
        {
            var size=((RectTransform)app.canvas.transform).rect.size;
            if(size==previousSize&&Screen.safeArea==previousSafe)return;previousSize=size;previousSafe=Screen.safeArea;
            if(app.purchasePanel.activeSelf)LayoutPurchase(app.Player.coins>=app.Config.Price(app.PurchaseTool));
            if(app.unlockPanel.activeSelf)LayoutUnlock();
        }
        static void Rect(RectTransform r,float x,float y,float width,float height)
        {r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);}
        // Original FontFile metrics: sizes 20/40/50/60 have heights 30/60/75/90.
        float LineHeight(Text text)=>text.fontSize*1.5f;
        float Width(Text text,string value,int size)
        {var settings=text.GetGenerationSettings(new Vector2(10000,10000));settings.fontSize=size;settings.scaleFactor=1;return measure.GetPreferredWidth(value,settings);}
        float DescriptionHeight(Text text,float minimum)
        {
            text.fontSize=40;text.horizontalOverflow=HorizontalWrapMode.Wrap;
            var settings=text.GetGenerationSettings(new Vector2(554,10000));settings.scaleFactor=1;settings.lineSpacing=1;measure.Populate(text.text,settings);
            int lines=measure.lineCount;float line=LineHeight(text);text.lineSpacing=1-12/line;
            float content=lines*line-12*Mathf.Max(0,lines-1);return minimum+Mathf.Max(0,content+16-minimum);
        }
        void CenterCard(RectTransform card)
        {
            var canvas=(RectTransform)app.canvas.transform;float scale=app.canvas.scaleFactor;var safe=Screen.safeArea;
            float width=safe.width/scale,height=safe.height/scale;
            float u=Mathf.Min(1,Mathf.Min(width/640,height/Mathf.Max(610,card.sizeDelta.y+72)));card.localScale=Vector3.one*u;
            var center=app.DesignPoint(safe.center);card.anchoredPosition=new Vector2(center.x-card.sizeDelta.x*u*.5f,-center.y+card.sizeDelta.y*u*.5f+18*u);
        }
        void Caption(Text text,Image icon,RectTransform row,string value,float iconWidth,float separation,float top)
        {
            float measured=Width(text,value,50),available=248-iconWidth-separation-8;
            text.fontSize=Mathf.Min(50,Mathf.Max(20,Mathf.FloorToInt(50*available/Mathf.Max(measured,1))));
            float captionWidth=Width(text,value,text.fontSize),total=iconWidth+separation+captionWidth;
            Rect(icon.rectTransform,(248-total)*.5f,(104-icon.rectTransform.sizeDelta.y)*.5f,iconWidth,icon.rectTransform.sizeDelta.y);
            Rect(text.rectTransform,(248-total)*.5f+iconWidth+separation,top,captionWidth,104);
        }
        public void LayoutPurchase(bool canAfford)
        {
            app.purchaseTitle.fontSize=60;Rect(app.purchaseTitle.rectTransform,66,0,492,Mathf.Max(82,LineHeight(app.purchaseTitle)));
            float description=DescriptionHeight(app.purchaseDescription,66),extra=description-66;
            Rect(app.purchaseDescription.rectTransform,35,306,554,description);purchaseCard.sizeDelta=new Vector2(624,520+extra);
            Rect(buyButton,18,384+extra,280,118);Rect(freeButton,326,384+extra,280,118);
            float quantityWidth=Width(app.purchaseQuantity,app.purchaseQuantity.text,42);app.purchaseQuantity.fontSize=Mathf.Min(42,Mathf.Max(12,Mathf.FloorToInt(42*74/Mathf.Max(quantityWidth,1))));
            float h=Mathf.Max(54,LineHeight(app.purchaseQuantity));Rect(app.purchaseQuantity.rectTransform,342,304-h-8,82,h);
            Caption(app.purchasePrice,buyIcon,priceRow,app.purchasePrice.text,54,10,-1);Caption(app.purchaseFree,freeIcon,freeRow,app.purchaseFree.text,freeIcon.gameObject.activeSelf?57:0,freeIcon.gameObject.activeSelf?27:0,-4.5f);
            Color tint=canAfford?Color.white:new Color(.72f,.72f,.72f,1);buyButton.GetComponent<Image>().color=tint;buyIcon.color=tint;app.purchasePrice.color=tint;
            app.purchasePrice.GetComponent<GlitterTextOutline>().stroke=new Color32(76,136,19,255)*tint;app.purchasePrice.SetVerticesDirty();CenterCard(purchaseCard);
        }
        public void LayoutUnlock()
        {
            float titleWidth=Width(app.unlockTitle,app.unlockTitle.text,42);app.unlockTitle.fontSize=Mathf.Min(42,Mathf.FloorToInt(42*440/Mathf.Max(titleWidth,1)));
            Rect(app.unlockTitle.rectTransform,66,0,492,96);float description=DescriptionHeight(app.unlockDescription,84);
            Rect(app.unlockDescription.rectTransform,35,380,554,description);unlockCard.sizeDelta=new Vector2(624,520+description-84);CenterCard(unlockCard);
        }
        public void SetPurchaseReceiving(bool value)
        {purchaseCard.gameObject.SetActive(!value);purchaseShade.gameObject.SetActive(!value);}
        public void ApplyReceipt(float age,RectTransform target)
        {
            var canvas=(RectTransform)app.canvas.transform;var size=canvas.rect.size;var center=Vector2.Scale(size,new Vector2(.5f,.47f));
            var destination=app.DesignPoint(RectTransformUtility.WorldToScreenPoint(null,target.TransformPoint(target.rect.center)));var destinationSize=target.rect.size;
            float pop=Mathf.Clamp01(age/.18f),p=pop-1,popScale=Mathf.Max(0,1+2.7f*p*p*p+1.7f*p*p);
            float flight=Mathf.Clamp01((age-.58f)/.7f),ending=Mathf.Clamp01((age-1.28f)/.2f),ease=flight*flight;
            var bend=center+Vector2.Scale(destination-center,new Vector2(.2f,.6f));var position=Vector2.Lerp(Vector2.Lerp(center,bend,ease),Vector2.Lerp(bend,destination,ease),ease);
            var iconSize=Vector2.Lerp(Vector2.one*200,destinationSize,ease);if(flight<=0)iconSize*=popScale;if(ending>0)iconSize*=1+.18f*Mathf.Sin(ending*Mathf.PI);
            var icon=app.rewardIcon.rectTransform;icon.sizeDelta=iconSize;icon.anchoredPosition=new Vector2(position.x,-position.y);receiptIconOpacity.alpha=1-ending;
            receiptShade.color=new Color(.12f,.08f,.19f,.5f*Mathf.Clamp01(age/.1f)*(1-ending));
            app.rewardRays.anchoredPosition=new Vector2(center.x,-center.y);app.rewardRays.localScale=Vector3.one*popScale;app.rewardRays.localRotation=Quaternion.Euler(0,0,-age*.12f*Mathf.Rad2Deg);app.rewardRays.GetComponent<CanvasGroup>().alpha=1-Mathf.Clamp01(flight*6);
            float exit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.3f,flight));var badge=app.rewardAmount.rectTransform;
            badge.anchoredPosition=new Vector2(center.x,-center.y-78-34+16*exit);badge.sizeDelta=new Vector2(160,68);badge.localScale=Vector3.one*popScale;receiptAmountOpacity.alpha=1-exit;
        }
    }
}
