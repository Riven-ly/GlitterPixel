using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        static readonly string[] toolIds={"hint","bomb","magic"};
        static readonly string[] toolNames={"Hint","Color Bomb","Magic Wand"};
        static readonly string[] toolCopy={"Find your next spot to color.","Complete a large section of coloring.","Fill all areas with the same number."};
        int hintGeneration;
        string unlockTool="";
        bool collecting;
        float toastUntil;
        public void Hint()=>UseTool("hint");
        public void Bomb()=>UseTool("bomb");
        public void Magic()=>UseTool("magic");
        public void UseTool(string id)
        {
            LastInteraction=Time.unscaledTime;
            bool blocked=id=="hint"?applicationPaused||!gamePage.activeSelf||Completing||Modal||board.IsHintMove:InputBlocked;
            if(blocked||tutorialPhase>0||Math.Max(Player.currentLevel+1,LevelIndex+1)<Config.Unlock(id))return;
            Click();
            if(Player.Count(id)<=0){CancelTool();OpenPurchase(id);return;}
            if(id=="hint"){UseHint();return;}
            ClearDoubleTap();Armed=Armed==id?"":id;board.ToolArmed=Armed.Length>0;board.MarkDirty();
            ToolTutorialToolsChanged();
        }
        void RefreshInventory()
        {
            for(int i=0;i<3;i++)
            {
                string id=toolIds[i];bool unlocked=Math.Max(Player.currentLevel+1,LevelIndex+1)>=Config.Unlock(id);
                toolIcons[i].gameObject.SetActive(unlocked);toolLocks[i].gameObject.SetActive(!unlocked);toolLockLabels[i].gameObject.SetActive(!unlocked);
                toolLockLabels[i].text="Lv."+Config.Unlock(id);toolBadges[i].gameObject.SetActive(unlocked);
                string marker=InventoryMarker(id);toolCounts[i].text=marker;toolCounts[i].gameObject.SetActive(marker!="+");toolCounts[i].fontSize=20;toolBadges[i].sprite=GlitterAssets.Sprite(marker=="+"?"assets/ui/gameplay/tools/stock_plus":"assets/ui/gameplay/img_hongdian");
                toolButtons[i].targetGraphic.color=Armed==id?new Color32(231,219,255,255):Color.white;
            }
            if(toastLabel.gameObject.activeSelf&&Time.unscaledTime>toastUntil)toastLabel.gameObject.SetActive(false);
        }
        void UseHint()
        {
            CancelTool();if(State.Complete||board.IsHintMove)return;
            int target=board.HintTarget;
            int group=Selected>=0&&!State.IsComplete(Selected)?Selected:State.NextGroup(-1);
            if(!State.CanFill(target))
            {
                board.ClearHint();
                target=-1;
                for(int step=0;step<State.Board.Pixels.Length;step++)
                {
                    int g=(group+step)%State.Board.Pixels.Length;
                    foreach(int i in State.Board.Pixels[g])if(State.CanFill(i)){target=i;break;}
                    if(target>=0)break;
                }
            }
            if(target<0)return;
            float priorHintStarted=board.HintStarted;SelectGroup(State.Board.Groups[target],false);board.HintTarget=target;board.HintStarted=priorHintStarted;
            var b=State.Board;float aspect=board.viewport.rect.width/board.viewport.rect.height;
            float zoom=(float)b.Width/b.Height>aspect?b.Width/8f:b.Height*aspect/8f;zoom=Mathf.Max(.9f,zoom);
            if(zoom>board.MaxZoom){board.MaxZoom=zoom;board.DisplayMaterial.SetFloat("max_scale",zoom);}int token=++hintGeneration;int page=generation;
            Vector2Int cell=b.Cell(target);Vector2 pan=board.ClampPan(new Vector2(cell.x+.5f-b.Width*.5f,cell.y+.5f-b.Height*.5f),zoom);
            var delta=(pan-board.Pan)*board.BaseCell*zoom;
            bool already=Mathf.Abs(zoom-board.Zoom)<=.001f&&Mathf.Abs(delta.x)<=1&&Mathf.Abs(delta.y)<=1;
            float duration=already?.12f:b.Width*b.Height>20000?.3f:.5f;
            if(already)pan.y+=10.6666667f/(board.BaseCell*zoom);
            int chosen=target;
            board.MoveTo(zoom,pan,duration,true,()=>
            {
                if(token!=hintGeneration||page!=generation||Player.hints<=0)return;
                Player.hints--;levelSave.hintUses++;Player.Save();LearnToolTutorial("hint");RefreshInventory();board.HintTarget=chosen;board.HintStarted=Time.unscaledTime;
            },linear:already,renderInterval:b.Width*b.Height>20000?.032f:0);
            TickToolTutorial(0);
        }
        void StartTool(string id,int cell,Vector2 screen)
        {
            if(!State.CanFill(cell)||presenting)return;
            if(toolIntroMounted)SetToolTutorialVisible(false);else if(navigationKind==NavigationKind.None)guidePanel.SetActive(false);
            presenting=true;presentingId=id;toolCell=cell;toolSourceScreen=screen;toolStarted=Time.unscaledTime;int token=++toolGeneration;effects.BeginTool();
            toolEffectIcon.sprite=GlitterAssets.Sprite("assets/ui/gameplay/tools/"+(id=="magic"?"wand":"bomb"));
            toolEffectIcon.gameObject.SetActive(true);
            if(id=="magic"){magicSweep=GlitterAssets.Audio("assets/audio/sfx/hint_activate");PlayToolCue("assets/audio/sfx/hint_activate",.45f);}
            UpdateToolPose();StartCoroutine(ToolPresentation(id,cell,token,generation));
        }
        IEnumerator ToolPresentation(string id,int cell,int token,int page)
        {
            float contact=id=="magic"?.92f:.28f;
            while(Time.unscaledTime-toolStarted<contact)
            {if(token!=toolGeneration||page!=generation||Modal){CancelTool();yield break;}yield return null;}
            if(token!=toolGeneration||page!=generation||!State.CanFill(cell)||Player.Count(id)<=0){CancelTool();yield break;}
            var targets=GlitterRules.ToolTargets(State,id,cell);
            if(targets.Count==0){CancelTool();yield break;}
            if(id=="bomb")PlayToolCue("assets/audio/tools/bomb_pop",.8f);
            Player.Change(id,-1);Player.Save();presenting=false;Armed="";board.ToolArmed=false;board.MarkDirty();ToolTutorialToolsChanged();RefreshInventory();
            Fill(targets,cell,id,toolSourceScreen);
            Player.toolTutorials.Add("use_"+id);Player.Save();LearnToolTutorial(id);
            if(id=="magic")PlayToolCue("assets/audio/sfx/group_connect",.65f);
            effects.TriggerImpact(id,cell);
            float end=id=="magic"?1.2f:.84f;
            while(Time.unscaledTime-toolStarted<end){if(token!=toolGeneration||page!=generation)yield break;yield return null;}
            if(token==toolGeneration)StopToolPresentation();
        }
        public void CancelTool()
        {
            if(Armed.Length==0&&!presenting)return;
            toolGeneration++;presenting=false;presentingId=Armed="";
            if(board!=null){board.ToolArmed=false;board.MarkDirty();}
            if(toolEffectIcon!=null)toolEffectIcon.gameObject.SetActive(false);
            toolSource.Stop();ToolTutorialToolsChanged();
        }
        void StopToolPresentation(){toolGeneration++;presentingId="";toolEffectIcon.gameObject.SetActive(false);toolSource.Stop();}
        void PlayToolCue(string path,float gain)
        {toolSource.Stop();if(!Player.sound)return;toolSource.clip=GlitterAssets.Audio(path);toolSource.volume=.7f*gain;toolSource.Play();}
        void UpdateToolPose()
        {
            if(presentingId.Length==0||toolCell<0||State==null)return;
            if(Modal||!gamePage.activeInHierarchy){CancelTool();StopToolPresentation();return;}
            if(!Player.sound)toolSource.Stop();
            float age=ToolAge;Vector2 center=DesignPoint(board.ScreenCenter(toolCell));var rt=toolEffectIcon.rectTransform;
            if(presentingId=="magic")
            {
                if(age<.92f&&toolSource.clip==magicSweep&&toolSource.isPlaying)toolSource.volume=.315f*(1-Mathf.Clamp01((age-.78f)/.14f));
                Vector2 offset;
                if(age<.72f){float a=age/.72f*Mathf.PI*4;offset=new Vector2(Mathf.Cos(a)*26,Mathf.Sin(a)*14-32);}
                else if(age<.92f)offset=Vector2.Lerp(new Vector2(26,-32),Vector2.zero,GlitterRules.Ease((age-.72f)/.2f));
                else offset=new Vector2(6,-18)*Mathf.Clamp01((age-.92f)/.28f);
                rt.pivot=new Vector2(.6f,1-.377778f);rt.sizeDelta=Vector2.one*117;
                rt.anchoredPosition=new Vector2(center.x+offset.x,-center.y-offset.y);
                rt.localRotation=Quaternion.Euler(0,0,-Mathf.Rad2Deg*(age<.72f?Mathf.Sin(age/.72f*Mathf.PI*4)*.12f:Mathf.Lerp(0,-.42f,Mathf.Clamp01((age-.72f)/.2f))));
                toolEffectIcon.color=new Color(1,1,1,age<.92f?1:1-Mathf.Clamp01((age-.92f)/.28f));
            }
            else
            {
                float t=Mathf.Clamp01(age/.28f);rt.pivot=new Vector2(.477778f,1-.566667f);
                rt.sizeDelta=Vector2.one*90*Mathf.Lerp(1.6f,.75f,t*t);rt.anchoredPosition=new Vector2(center.x,-center.y+76*(1-t*t));
                rt.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(.16f,0,t)*Mathf.Rad2Deg);toolEffectIcon.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,t)));
                toolEffectIcon.gameObject.SetActive(age<.28f);
            }
        }
        public void ClaimFloatingHint()=>floatingController.Claim();
        public void ToggleZoom()
        {
            if(!CanToggleZoom||ForcedDoubleGuide)return;bool reset=board.ShouldResetZoom;float target=reset?1:board.MaxZoom;
            NavigationZoomButtonPressed();if(!Mathf.Approximately(target,board.Zoom))OnManualZoom();Click();
            board.MoveTo(target,reset?Vector2.zero:board.Pan,.32f,false,null,true);
        }
        void ClosePanels()
        {
            CloseHardIntro();FinishReceipt(false);ResetPreferences();SetToolTutorialVisible(false);
            foreach(var p in new[]{settingsPanel,skinPanel,purchasePanel,rewardPanel,guidePanel,unlockPanel})if(p!=null)p.SetActive(false);
        }
        public void ClosePurchase(){if(receiptActive)FinishReceipt(false);purchasePanel.SetActive(false);}
        public void SystemBack()
        {
            if(rewardPanel.activeSelf){if(receiptPurchased)ClosePurchase();return;}
            if(settingsPanel.activeSelf){CloseSettings();return;}if(skinPanel.activeSelf){CloseSkins();return;}if(purchasePanel.activeSelf){ClosePurchase();return;}
            if(unlockPanel.activeSelf){AcceptUnlock();return;}if(completionPage.activeSelf)return;if(galleryPage.activeSelf){galleryView.SystemBack();return;}
            if(gamePage.activeSelf)OpenSettings();
        }
        public void ShowHome()=>ShowHomeCore(true);
        void ShowHomeCore(bool audible)
        {
            if(Player==null||collecting)return;if(audible)Click();CancelTool();hintGeneration++;board.CancelMove();SaveProgress();EndProgressContext();int index=ResolveHomeIndex();
            LoadLevelCore(index,false);ClosePanels();gamePage.SetActive(false);completionPage.SetActive(false);galleryPage.SetActive(false);homePage.SetActive(true);
            board.Selected=-1;board.OnCompletionHandoff();board.enabled=false;homeView.Show(index,State);UpdateCoins();
        }
        public void OpenGallery()
        {
            if(Modal||homeTransitioning||!homePage.activeSelf)return;Click();SaveProgress();homePage.SetActive(false);gamePage.SetActive(false);completionPage.SetActive(false);galleryPage.SetActive(true);galleryView.Show();
        }
        void UpdateCoins()
        {
            int coins=Player.coins;
            foreach(var label in coinLabels)label.text=coins<10000?coins.ToString():coins<1000000?(coins/1000f).ToString("0.#")+"K":(coins/1000000f).ToString("0.#")+"M";
            completionCoinBalance.WalletChanged(coins);
            homeView.coinBalance.WalletChanged(coins);
        }
        void RefreshMilestones()
        {
            progressView.Render();
        }
        public void Toast(string message){toastLabel.text=message;toastLabel.gameObject.SetActive(true);toastUntil=Time.unscaledTime+2;}

        void FinalizeCompletionRecord()
        {
            FreezeAndGenerateArtwork();
            Player.RecordCompletion(levelSave,LevelIndex,Levels.Length,Levels[LevelIndex].IsHard?Config.HardLevelCoinReward:Config.NormalLevelCoinReward,Config.CompletionAdMultiplier);
            SaveProgress();
            StartNextLevelPreparation();
        }
        void ShowResults(bool animate)
        {
            ClosePanels();Completing=true;gamePage.SetActive(false);homePage.SetActive(false);galleryPage.SetActive(false);completionPage.SetActive(true);
            board.Selected=-1;board.ClearHint();board.MarkDirty();if(!animate)PlayCompletionAudio("assets/audio/sfx/completion_reveal");var receipt=levelSave.CompletionReceipt;completionView.Layout();completionCoinBalance.Setup(receipt,Player.coins);completionReplay.Initialize(State.Board,board.DisplayMaterial,State.Order,board.Skin);UpdateCoins();completionView.Show(CompletionSummary,State.Board,receipt,receipt!=null&&receipt.ad_multiplier>1&&LevelIndex+1>=Config.CompletionAdUnlockLevel);board.OnCompletionHandoff();
        }
        public void StartReplay()
        {
            Click();completionReplay.Replay();
        }
        public void NextLevel()
        {
            if(collecting||ContinuingCompletion||Modal||!completionPage.activeSelf||!completionView.Ready)return;Click();resultNext.interactable=false;if(completionView.HasReward)BeginCompletionCollection(levelSave.CompletionReceipt.@base);else ContinueAfterCompletion();
        }
        public void ClaimBonus()
        {
            if(!completionPage.activeInHierarchy||!completionView.Ready||collecting||ContinuingCompletion||Modal||!State.Complete||LevelIndex+1<Config.CompletionAdUnlockLevel)return;
            var receipt=levelSave.CompletionReceipt;if(receipt==null||receipt.ad_multiplier<=1||!receipt.ClaimBonus(ref Player.coins))return;
            levelSave.bonusGranted=levelSave.coinsCollected=true;Player.Save();Click();BeginCompletionCollection(receipt.@base*receipt.ad_multiplier);
        }
    }
}
