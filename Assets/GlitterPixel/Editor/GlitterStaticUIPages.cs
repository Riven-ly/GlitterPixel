using System;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel.Editor
{
    public static partial class GlitterStaticUIBuilder
    {
        static void BuildHome()
        {
            var page=Full("Home",root);app.homePage=page.gameObject;
            Img("Backdrop",page,"assets/ui/home/img_bj",0,0,720,1280);Img("Logo",page,"assets/ui/home/img_logo",164,120,392,176);
            Img("PictureBase",page,"assets/ui/home/img_tuxiang_di",65,310,590,590);
            app.homePreview=Raw("ProgressArtwork",page,106.3f,351.3f,507.4f,507.4f);
            Img("PictureFrame",page,"assets/ui/home/img_tuxiang_kuang",65,310,590,590);
            Button("PlayPreview",page,"",65,310,590,590,app.PlayCurrent);
            Img("ProgressTrack",page,"assets/ui/home/img_jdt_di",144,910,432,36,true);
            app.homeProgress=Label("Progress",page,"Completed  0%",144,910,432,36,25,Color.white,Purple,1);
            var play=Button("ContinueLevel",page,"assets/ui/home/btn_anniu_lv",135,985,450,118,app.PlayCurrent);
            app.homeLevel=Label("LevelNumber",play.transform,"Level 1",0,0,450,104,50,Color.white,new Color32(76,136,19,255),3);
            var gallery=Button("Gallery",page,"assets/ui/home/btn_tj",305,1128,110,110,app.OpenGallery);
            Label("CollectionCaption",page,"Gallery",275,1235,170,40,28,Color.white,Purple,2);
            var settings=Button("Settings",page,"assets/ui/gameplay/btn_shezhidi",622,14,80,80,app.OpenSettings);
            Img("Gear",settings.transform,"assets/ui/gameplay/img_shezhi",20,18,40,44);Coins(page);
        }
        static void BuildSettings()
        {
            var page=Modal("SettingsDialog");app.settingsPanel=page.gameObject;
            var panel=Img("Panel",page,"assets/ui/settings/img_diban",29,258,662,696,true);
            Label("Title",panel.transform,"Settings",110,11,442,86,60,Color.white,new Color32(126,57,185,255),4);
            Button("Close",panel.transform,"assets/ui/settings/btn_guanbi",567,9,80,80,app.CloseSettings);
            Img("InnerPanel",panel.transform,"assets/ui/settings/img_diban_2",20,131,622,414,true);
            app.settingLabels=new Text[4];app.settingTracks=new Image[4];app.settingKnobs=new Image[4];
            string[] labels={"Sound","Vibration","Highlight selected cells","Auto-switch colors"};
            string[] icons={"img_shengyin","img_zhendong","img_gaoliang","img_qiehuan"};
            for(int i=0;i<4;i++)
            {
                float y=148+i*96;Img("Icon"+i,panel.transform,"assets/ui/settings/"+icons[i],41,y+14,54,54);
                app.settingLabels[i]=Label("SettingName"+i,panel.transform,labels[i],113,y+4,330,76,30,new Color32(126,104,99,255));
                app.settingLabels[i].alignment=TextAnchor.MiddleLeft;
                var toggle=Button("Toggle"+i,panel.transform,"assets/ui/settings/btn_kaiguan_kai",494,y+13,108,58,null);
                app.settingTracks[i]=toggle.GetComponent<Image>();app.settingKnobs[i]=Img("Knob",toggle.transform,"assets/ui/settings/img_kaiguan",50,0,58,58);
                app.settingKnobs[i].rectTransform.pivot=new Vector2(.5f,.5f);app.settingKnobs[i].rectTransform.anchoredPosition=new Vector2(79,-29);
                if(i<3)Img("Divider"+i,panel.transform,"assets/ui/settings/img_fengexian",45,y+92,566,2);
            }
            var exit=Button("Exit",panel.transform,"assets/ui/settings/btn_anniu_hong",28,554,298,118,app.ShowHome);
            Label("Caption",exit.transform,"Exit",0,0,298,104,48,Color.white,new Color32(182,39,48,255),3);
            var resume=Button("Continue",panel.transform,"assets/ui/settings/btn_anniu_lv",336,554,298,118,app.CloseSettings);
            Label("Caption",resume.transform,"Continue",0,0,298,104,48,Color.white,new Color32(76,136,19,255),3);
        }
        static void BuildSkins()
        {
            var page=Modal("SkinPicker");app.skinPanel=page.gameObject;
            var panel=Img("SkinList",page,"assets/ui/gameplay/skins/picker_panel",45,316,630,644,true);CloseButton(panel.transform,570,-6,app.CloseSkins);
            string[] names={"Gem","Yarn","Shimmer"},icons={"assets/skins/gem/icon","assets/skins/yarn/yarn_skin_icon","assets/skins/shimmer/shimmer_skin_icon"};
            UnityEngine.Events.UnityAction[] actions={app.UseGem,app.UseYarn,app.UseShimmer};
            for(int i=0;i<3;i++)
            {
                var row=Img(names[i],panel.transform,"assets/ui/gameplay/skins/picker_row",25,70+i*152,580,140,true);
                var icon=Img("Icon",row.transform,icons[i],30,20,100,100);icon.preserveAspect=true;
                Label("Name",row.transform,names[i],160,25,185,60,35,new Color32(86,81,122,255));
                var button=Button("Use",row.transform,"assets/ui/gameplay/skins/use_button",364,26,196,87,actions[i]);
                Label("Caption",button.transform,"Use",0,0,196,80,36,Color.white,new Color32(76,136,19,255),3);
                if(i==0)
                {
                    var variant=Button("FillVariant",row.transform,"",146,88,210,35,app.ToggleGemVariant);
                    Label("Caption",variant.transform,"Single / Multiple",0,0,210,35,20,Purple);
                }
            }
            Label("ComingSoon",panel.transform,"More styles coming soon!",35,544,560,76,35,new Color32(110,90,185,255));
        }
        static void BuildPurchase()
        {
            var page=Modal("ToolPurchase");app.purchasePanel=page.gameObject;Coins(page);
            var panel=Img("PurchaseCard",page,"assets/ui/gameplay/tool_purchase/panel",48,365,624,550,true);
            app.purchaseTitle=Label("Title",panel.transform,"Hint",66,0,492,82,60,Color.white,new Color32(58,63,159,255),4);
            CloseButton(panel.transform,540,12,app.ClosePurchase);
            Img("Preview",panel.transform,"assets/ui/gameplay/tool_purchase/preview_background",162,122,300,182);
            app.purchaseIcon=Img("Tool",panel.transform,"assets/ui/gameplay/tool_purchase/hint",250,151,124,124);app.purchaseIcon.preserveAspect=true;
            app.purchaseQuantity=Label("Quantity",panel.transform,"x2",342,244,82,54,42,new Color32(216,121,23,255),Color.white,4);
            app.purchaseDescription=Label("Description",panel.transform,"Find your next spot to color.",35,306,554,96,40,new Color32(97,87,177,255));
            var buy=Button("Buy",panel.transform,"assets/ui/gameplay/tool_purchase/buy_button",18,414,280,118,app.BuyTool);
            Img("Coin",buy.transform,"assets/ui/common/currency/coin",35,27,54,56);
            app.purchasePrice=Label("Price",buy.transform,"200",88,0,170,104,50,Color.white,new Color32(76,136,19,255),3);
            var free=Button("FreeReward",panel.transform,"assets/ui/gameplay/tool_purchase/ad_button",326,414,280,118,app.ClaimFreeTool);
            app.purchaseFree=Label("Caption",free.transform,"Free",0,3,280,104,50,Color.white,new Color32(173,54,13,255),3);
        }
        static void BuildReward()
        {
            var page=Modal("ToolReceipt");app.rewardPanel=page.gameObject;page.gameObject.AddComponent<CanvasGroup>();
            page.Find("Shade").GetComponent<Image>().color=new Color(.12f,.08f,.19f,.5f);
            var rays=Rect("RewardRays",page,360,1280*.47f,1,1);rays.pivot=new Vector2(.5f,.5f);
            rays.gameObject.AddComponent<CanvasGroup>();var graphic=rays.gameObject.AddComponent<GlitterRaysGraphic>();graphic.raycastTarget=false;app.rewardRays=rays;
            app.rewardIcon=Img("Icon",page,"assets/ui/gameplay/tool_purchase/hint",360,1280*.47f,200,200);app.rewardIcon.rectTransform.pivot=new Vector2(.5f,.5f);app.rewardIcon.preserveAspect=true;
            app.rewardAmount=Label("Amount",page,"+2",280,1280*.47f+78,160,68,44,new Color32(91,52,140,255),Color.white,4);
        }
        static void BuildGuide()
        {
            var page=Full("TutorialGuide",root);app.guidePanel=page.gameObject;
            GlitterTutorialAuthoring.BindDefaults(app);
        }
        static void BuildUnlock()
        {
            var page=Modal("ToolUnlocked");app.unlockPanel=page.gameObject;
            var panel=Img("UnlockCard",page,"assets/ui/gameplay/tool_purchase/panel",48,380,624,520,true);
            app.unlockTitle=Label("Title",panel.transform,"Hint Unlocked!",66,0,492,96,42,Color.white,new Color32(58,63,159,255),4);
            Img("PreviewBackground",panel.transform,"assets/ui/gameplay/tool_purchase/preview_background",162,162,300,182);
            app.unlockIcon=Img("Tool",panel.transform,"assets/ui/gameplay/tool_purchase/hint",250,192,124,124);app.unlockIcon.preserveAspect=true;
            app.unlockDescription=Label("Description",panel.transform,"Find your next spot to color.",35,340,554,65,34,new Color32(97,87,177,255));
            var use=Button("Continue",panel.transform,"assets/ui/gameplay/tool_purchase/buy_button",172,414,280,100,app.AcceptUnlock);
            Label("Caption",use.transform,"Continue",0,0,280,90,40,Color.white,new Color32(76,136,19,255),3);
        }
        static void BuildCompletion()
        {
            var page=Full("Completion",root);app.completionPage=page.gameObject;
            Img("Backdrop",page,"assets/ui/home/img_bj",0,0,720,1280);
            Img("PictureBase",page,"assets/ui/completion/img_huakuang_di",90,113,540,540);
            app.resultImage=Raw("ReplayArtwork",page,90,113,540,540);
            Img("PictureFrame",page,"assets/ui/completion/img_huakuang",75,49,570,622);
            Button("Save",page,"assets/ui/completion/btn_baocun",91,582,70,70,app.SaveArtwork);
            Button("Replay",page,"assets/ui/completion/btn_chongbo",559,114,70,70,app.StartReplay);
            var home=Button("Home",page,"",24,30,70,60,app.ShowHome);Label("Arrow",home.transform,"<",0,0,70,60,50,Purple);
            string[] titles={"Time","Combo","Rating"};Text[] values=new Text[3];app.resultGrades=new Image[3];
            for(int i=0;i<3;i++)
            {
                float x=59+i*207;var card=Img(titles[i]+"Card",page,"assets/ui/completion/img_pingfen_di",x,712,188,128);
                Label("Title",card.transform,titles[i],0,9,188,48,30,Color.white,new Color32(157,73,193,255),2);
                values[i]=Label("Value",card.transform,i==0?"00:00":i==1?"0":"S",7,61,174,54,36,Brown);
                app.resultGrades[i]=Img("Grade"+i,page,"assets/ui/completion/img_pingfen_2",206+i*207,698,62,62);
            }
            app.resultTime=values[0];app.resultCombo=values[1];app.resultRating=values[2];
            app.resultMessage=Label("ResultMessage",page,"",54,858,612,100,35,Brown);
            var glow=Img("CoinGlow",page,"assets/ui/completion/coins/reward_glow",298,938,124,124);
            Img("RewardCoin",page,"assets/ui/completion/coins/reward_coin",324,964,72,72);
            app.resultReward=Label("RewardAmount",page,"x45",372,1010,100,50,35,Color.white,new Color32(173,54,13,255),4);
            app.resultNext=Button("Continue",page,"assets/ui/completion/coins/next_button",170,1080,380,118,app.NextLevel);
            app.nextCaption=Label("Caption",app.resultNext.transform,"Next",0,0,380,104,50,Color.white,new Color32(76,136,19,255),3);
            app.resultBonus=Button("FreeBonus",page,"assets/ui/completion/coins/ad_button",376,1076,280,118,app.ClaimBonus);
            Label("Caption",app.resultBonus.transform,"Free x3",0,0,280,104,40,Color.white,new Color32(173,54,13,255),3);Coins(page);
        }
        static void BuildGallery()
        {
            var page=Full("Gallery",root);app.galleryPage=page.gameObject;
            GlitterFeedbackAuthoring.BindGallery(app);
        }
    }
}
