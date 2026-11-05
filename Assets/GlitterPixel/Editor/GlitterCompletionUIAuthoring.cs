using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterFeedbackAuthoring
    {
        [MenuItem("Glitter Pixel/Apply 19 completion UI")]
        public static void ApplyCompletionUI()
        {
            var prefab=PrefabUtility.LoadPrefabContents(Base+"Prefabs/GlitterPixelUI.prefab");BindCompletionUI(prefab.GetComponent<GlitterApp>());PrefabUtility.SaveAsPrefabAsset(prefab,Base+"Prefabs/GlitterPixelUI.prefab");PrefabUtility.UnloadPrefabContents(prefab);
            BindCompletionUI(Object.FindObjectOfType<GlitterApp>());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("[GlitterPixel 19.4] Static completion UI saved.");
        }
        static RectTransform UIBox(Transform parent,string name,float x,float y,float w,float h,bool centered=false)
        {
            var rect=Child(parent,name,x,y,w,h);rect.pivot=centered?new Vector2(.5f,.5f):new Vector2(0,1);rect.anchoredPosition=new Vector2(x+(centered?w*.5f:0),-y-(centered?h*.5f:0));return rect;
        }
        static Image CompletionImage(Transform parent,string name,string texture,float x,float y,float w,float h,bool centered=false)
        {
            var rect=UIBox(parent,name,x,y,w,h,centered);var image=rect.gameObject.AddComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/"+texture+".png");image.raycastTarget=false;image.type=Image.Type.Simple;return image;
        }
        static CanvasGroup Opacity(RectTransform rect)
        {var value=rect.GetComponent<CanvasGroup>();if(value==null)value=rect.gameObject.AddComponent<CanvasGroup>();value.alpha=1;return value;}
        static Text CompletionText(Transform parent,string name,string value,float x,float y,float w,float h,int size,Color color,Color? outline=null,float radius=0)
        {
            var text=Label(parent,name,value,x,y,w,h,size,color);text.alignment=TextAnchor.MiddleCenter;text.rectTransform.pivot=new Vector2(0,1);text.rectTransform.anchoredPosition=new Vector2(x,-y);if(outline.HasValue){var stroke=text.gameObject.AddComponent<GlitterTextOutline>();stroke.stroke=outline.Value;stroke.radius=radius;}return text;
        }
        static Button CompletionButton(Transform parent,string name,string texture,Rect box,UnityAction callback)
        {
            var image=CompletionImage(parent,name,texture,box.x,box.y,box.width,box.height,true);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;button.navigation=new Navigation{mode=Navigation.Mode.None};if(callback!=null)UnityEventTools.AddPersistentListener(button.onClick,callback);return button;
        }
        static Material CompletionMaterial(string name,float gray)
        {
            string path=Base+"Materials/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material==null){material=new Material(Shader.Find("GlitterPixel/CompletionIcon"));AssetDatabase.CreateAsset(material,path);}material.SetFloat("_CircleGray",gray);EditorUtility.SetDirty(material);return material;
        }
        public static void BindCompletionUI(GlitterApp app)
        {
            var page=(RectTransform)app.completionPage.transform;var otherCoins=app.coinLabels.Where(label=>label!=null&&!label.transform.IsChildOf(page)).ToList();foreach(Transform child in page.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            var canvas=page.GetComponent<Canvas>();if(canvas==null)canvas=page.gameObject.AddComponent<Canvas>();var settings=new SerializedObject(canvas);settings.FindProperty("m_OverrideSorting").boolValue=true;settings.FindProperty("m_SortingOrder").intValue=40;settings.ApplyModifiedPropertiesWithoutUndo();if(page.GetComponent<GraphicRaycaster>()==null)page.gameObject.AddComponent<GraphicRaycaster>();
            var view=page.GetComponent<GlitterCompletionView>();if(view==null)view=page.gameObject.AddComponent<GlitterCompletionView>();view.app=app;app.completionView=view;
            var backdrop=CompletionImage(page,"Backdrop","assets/ui/home/img_bj",0,0,720,1280);backdrop.rectTransform.anchorMin=Vector2.zero;backdrop.rectTransform.anchorMax=Vector2.one;backdrop.rectTransform.offsetMin=backdrop.rectTransform.offsetMax=Vector2.zero;backdrop.raycastTarget=true;
            view.pictureBase=CompletionImage(page,"PictureBase","assets/ui/completion/img_huakuang_di",90,113,540,540).rectTransform;
            var slot=UIBox(page,"ReplayBoard",90,113,540,540);view.replaySlot=slot;var surface=UIBox(slot,"Surface",0,0,540,540,true);surface.anchorMin=surface.anchorMax=new Vector2(.5f,.5f);surface.anchoredPosition=Vector2.zero;view.artwork=surface.gameObject.AddComponent<RawImage>();view.artwork.raycastTarget=false;view.artwork.uvRect=new Rect(0,1,1,-1);app.resultImage=view.artwork;
            var replay=slot.gameObject.AddComponent<GlitterCompletionReplay>();replay.display=view.artwork;app.completionReplay=replay;
            view.pictureFrame=CompletionImage(page,"PictureFrame","assets/ui/completion/img_huakuang",75,49,570,622).rectTransform;
            view.save=CompletionButton(page,"SaveButton","assets/ui/completion/btn_baocun",new Rect(91,582,70,70),app.SaveArtwork);view.replay=CompletionButton(page,"ReplayButton","assets/ui/completion/btn_chongbo",new Rect(559,114,70,70),app.StartReplay);
            view.share=CompletionButton(page,"ShareButton","assets/ui/completion/btn_baocun",new Rect(559,582,70,70),view.RequestShare);view.share.GetComponent<Image>().material=CompletionMaterial("CompletionGrayCircle",1);var glyph=CompletionImage(view.share.transform,"Glyph","assets/ui/completion/img_fenxiang",17,14,36,42);glyph.material=CompletionMaterial("CompletionWhiteIcon",0);
            view.utilityOpacity=new[]{Opacity((RectTransform)view.save.transform),Opacity((RectTransform)view.replay.transform),Opacity((RectTransform)view.share.transform)};
            view.cards=new RectTransform[3];view.cardOpacity=new CanvasGroup[3];view.values=new Text[3];view.badges=new RectTransform[3];view.badgeImages=new Image[3];view.badgeOpacity=new CanvasGroup[3];string[] cardNames={"TimeCard","MaxComboCard","RatingCard"},titles={"Time","Combo","Rating"};
            view.badgeA=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/completion/img_pingfen_1.png");view.badgeS=AssetDatabase.LoadAssetAtPath<Sprite>(Base+"Resources/Original/assets/ui/completion/img_pingfen_2.png");
            for(int i=0;i<3;i++)
            {
                view.cards[i]=CompletionImage(page,cardNames[i],"assets/ui/completion/img_pingfen_di",59+i*207,712,188,128,true).rectTransform;view.cardOpacity[i]=Opacity(view.cards[i]);CompletionText(view.cards[i],"Title",titles[i],0,9,188,48,30,Color.white,new Color32(157,73,193,255),2);view.values[i]=CompletionText(view.cards[i],"Value",i==0?"00:00":i==1?"0":"S",7,61,174,54,36,i==2?new Color32(220,48,48,255):new Color32(145,94,82,255));
                if(i==2){var value=view.values[i].rectTransform;value.pivot=new Vector2(.5f,.5f);value.anchoredPosition=new Vector2(94,-88);Opacity(value);}
                var badge=CompletionImage(page,titles[i]+"Badge","assets/ui/completion/img_pingfen_2",206+i*207,698,62,62,true);view.badgeImages[i]=badge;view.badges[i]=badge.rectTransform;view.badgeOpacity[i]=Opacity(badge.rectTransform);
            }
            app.resultTime=view.values[0];app.resultCombo=view.values[1];app.resultRating=view.values[2];app.resultGrades=view.badgeImages;
            view.messageText=CompletionText(page,"ResultMessage","",54,858,612,100,32,new Color32(91,85,117,255),new Color(1,1,1,.72f),1);view.messageText.supportRichText=true;view.messageText.horizontalOverflow=HorizontalWrapMode.Wrap;view.messageText.verticalOverflow=VerticalWrapMode.Overflow;view.message=view.messageText.rectTransform;view.messageOpacity=Opacity(view.message);app.resultMessage=view.messageText;
            view.reward=UIBox(page,"CompletionCoins",300,940,120,120,true);view.rewardOpacity=Opacity(view.reward);CompletionImage(view.reward,"Glow","assets/ui/completion/coins/reward_glow",-2,-2,124,124);CompletionImage(view.reward,"CoinIcon","assets/ui/completion/coins/reward_coin",24,24,72,72);view.amountText=CompletionText(view.reward,"Amount","x45",72,70,100,50,35,Color.white,new Color32(173,54,13,255),4);view.amountText.alignment=TextAnchor.MiddleLeft;app.resultReward=view.amountText;
            view.next=CompletionButton(page,"ContinueButton","assets/ui/completion/coins/next_button",new Rect(170,1080,380,118),app.NextLevel);view.nextText=CompletionText(view.next.transform,"Label","Next",0,0,380,104,50,Color.white,new Color32(76,136,19,255),4);view.nextOpacity=Opacity((RectTransform)view.next.transform);app.resultNext=view.next;app.nextCaption=view.nextText;
            view.bonus=CompletionButton(page,"CoinAdButton","assets/ui/completion/coins/ad_button",new Rect(376,1076,280,118),app.ClaimBonus);view.bonusText=CompletionText(view.bonus.transform,"Label","Coins x3",0,4,280,104,45,Color.white,new Color32(173,54,13,255),4);view.bonusOpacity=Opacity((RectTransform)view.bonus.transform);app.resultBonus=view.bonus;
            view.coinHeader=UIBox(page,"CompletionCoinBalance",548,30,160,46);CompletionImage(view.coinHeader,"Background","assets/ui/common/currency/balance_background",26,0,134,46);CompletionImage(view.coinHeader,"Coin","assets/ui/common/currency/coin",1,-4,54,54);var amountClip=UIBox(view.coinHeader,"AmountClip",55,-2.5f,92,46);amountClip.gameObject.AddComponent<RectMask2D>();var amount=CompletionText(amountClip,"Amount","200",0,0,92,46,32,Color.white);amount.horizontalOverflow=HorizontalWrapMode.Overflow;amount.verticalOverflow=VerticalWrapMode.Overflow;otherCoins.Add(amount);app.coinLabels=otherCoins.ToArray();
            BindCompletionCoins(app);BindCompletionActions(app);view.PrepareStaticPose();page.gameObject.SetActive(false);EditorUtility.SetDirty(app);EditorUtility.SetDirty(view);EditorUtility.SetDirty(canvas);
        }
    }
}
