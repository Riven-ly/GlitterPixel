using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        static readonly string[] toolIds={"hint","bomb","magic"};
        int toolAccessLevel;
        int hintGeneration;
        long toolToken,hintToken;
        void CancelHint(){if(hintToken!=0){session?.CancelHint(hintToken);hintToken=0;}}
        string receiptTool="",receiptMarker="";
        bool receiptPresentation,receiptPending;
        long receiptSession;
        public void ToolReceiptPresented(string toolId,bool pending,int previousCount)
        {
            receiptTool=toolId;receiptPending=pending;receiptPresentation=true;receiptSession=session?.SessionId??0;
            receiptMarker=previousCount>0?previousCount.ToString():"+";RefreshInventory();
        }
        public void ReceiptFinished(string toolId,bool arm)
        {
            bool sameSession=session!=null&&receiptSession==session.SessionId;
            receiptPending=receiptPresentation=false;receiptTool="";RefreshInventory();
            if(!arm||!sameSession||levelStartGuidesHeld||State.Complete||!isActiveAndEnabled||Modal||presenting||board.Moving||toolId=="hint"||toolAccessLevel<Config.Unlock(toolId)||session.CountTool(toolId)<=0)return;
            ClearDoubleTap();Armed=toolId;board.ToolArmed=true;board.MarkDirty();ToolTutorialToolsChanged();RefreshInventory();
        }
        public string InventoryMarker(string id)=>receiptPending&&receiptTool==id?receiptMarker:session.CountTool(id)>0?session.CountTool(id).ToString():"+";
        public void Hint()=>UseTool("hint");
        public void Bomb()=>UseTool("bomb");
        public void Magic()=>UseTool("magic");
        public void UseTool(string id)
        {
            LastInteraction=Time.unscaledTime;
            bool blocked=id=="hint"?levelStartGuidesHeld||applicationPaused||!gameObject.activeSelf||Completing||Modal||board.IsHintMove:InputBlocked;
            if(blocked||tutorialPhase>0||toolAccessLevel<Config.Unlock(id))return;
            Click();
            if(session.CountTool(id)<=0){CancelTool();PurchaseRequested?.Invoke(id);return;}
            if(id=="hint"){UseHint();return;}
            ClearDoubleTap();Armed=Armed==id?"":id;board.ToolArmed=Armed.Length>0;board.MarkDirty();
            ToolTutorialToolsChanged();RefreshInventory();
        }
        void RefreshInventory()
        {
            if(session==null)return;
            for(int i=0;i<3;i++)
            {
                string id=toolIds[i];bool unlocked=toolAccessLevel>=Config.Unlock(id);
                toolIcons[i].gameObject.SetActive(unlocked);toolLocks[i].gameObject.SetActive(!unlocked);toolLockLabels[i].gameObject.SetActive(!unlocked);
                toolLockLabels[i].text="Lv."+Config.Unlock(id);toolBadges[i].gameObject.SetActive(unlocked);
                string marker=InventoryMarker(id);toolCounts[i].text=marker;toolCounts[i].gameObject.SetActive(marker!="+");toolCounts[i].fontSize=30;toolBadges[i].sprite=GlitterAssets.Sprite(marker=="+"?"assets/ui/gameplay/tools/stock_plus":"assets/ui/gameplay/img_hongdian");
                toolButtons[i].targetGraphic.color=Armed==id?new Color32(231,219,255,255):Color.white;
            }
        }
        void UseHint()
        {
            CancelTool();CancelHint();if(State.Complete||board.IsHintMove)return;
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
            bool already=Mathf.Abs(zoom-board.Zoom)<=.001f&&Mathf.Abs(delta.x)<=1.5f&&Mathf.Abs(delta.y)<=1.5f;
            float duration=already?.12f:b.Width*b.Height>20000?.3f:.5f;
            if(already)pan.y+=16f/(board.BaseCell*zoom);
            int chosen=target;hintToken=session.BeginHint(chosen);if(hintToken==0)return;long spendToken=hintToken;
            board.MoveTo(zoom,pan,duration,true,()=>
            {
                if(token!=hintGeneration||page!=generation||!session.CommitHint(spendToken))return;hintToken=0;
                LearnToolTutorial("hint");RefreshInventory();board.HintTarget=chosen;board.HintStarted=Time.unscaledTime;
            },linear:already,renderInterval:b.Width*b.Height>20000?.032f:0);
            TickToolTutorial(0);
        }
        void StartTool(string id,int cell,Vector2 screen)
        {
            if(!State.CanFill(cell)||presenting)return;toolToken=session.BeginTool(id,cell);if(toolToken==0)return;
            if(toolIntroMounted)SetToolTutorialVisible(false);else if(navigationKind==NavigationKind.None)SetLocalActive(guidePanel,false);
            presenting=true;presentingId=id;toolCell=cell;toolSourceScreen=screen;toolStarted=Time.unscaledTime;int token=++toolGeneration;effects.BeginTool();
            toolEffectIcon.sprite=GlitterAssets.Sprite("assets/ui/gameplay/tools/"+(id=="magic"?"wand":"bomb"));
            toolEffectIcon.gameObject.SetActive(true);
            if(id=="magic")PlayToolCue("assets/audio/sfx/hint_activate",.45f);
            UpdateToolPose();StartCoroutine(ToolPresentation(id,cell,token,generation));
        }
        IEnumerator ToolPresentation(string id,int cell,int token,int page)
        {
            float contact=id=="magic"?.92f:.28f;
            while(Time.unscaledTime-toolStarted<contact)
            {if(token!=toolGeneration||page!=generation||Modal){CancelTool();yield break;}yield return null;}
            if(token!=toolGeneration||page!=generation||!State.CanFill(cell)||session.CountTool(id)<=0){CancelTool();yield break;}
            if(id=="bomb")PlayToolCue("assets/audio/tools/bomb_pop",.8f);
            long spendToken=toolToken;toolToken=0;requestSources[spendToken]=toolSourceScreen;
            if(!session.CommitTool(spendToken)){requestSources.Remove(spendToken);CancelTool();yield break;}
            presenting=false;Armed="";board.ToolArmed=false;board.MarkDirty();ToolTutorialToolsChanged();RefreshInventory();LearnToolTutorial(id);
            if(id=="magic")PlayToolCue("assets/audio/sfx/group_connect",.65f);
            effects.TriggerImpact(id,cell,board.ScreenCenter(cell),board.Zoom);
            float end=id=="magic"?1.2f:.84f;
            while(Time.unscaledTime-toolStarted<end){if(token!=toolGeneration||page!=generation)yield break;yield return null;}
            if(token==toolGeneration)StopToolPresentation();
        }
        public void CancelTool()
        {
            if(toolToken!=0){session?.CancelTool(toolToken);toolToken=0;}
            if(Armed.Length==0&&!presenting)return;
            toolGeneration++;presenting=false;presentingId=Armed="";
            if(board!=null){board.ToolArmed=false;board.MarkDirty();}
            if(toolEffectIcon!=null)toolEffectIcon.gameObject.SetActive(false);
            audioFeedback?.StopTool();ToolTutorialToolsChanged();RefreshInventory();
        }
        void StopToolPresentation(){toolGeneration++;presentingId="";toolEffectIcon.gameObject.SetActive(false);audioFeedback?.StopTool();}
        void PlayToolCue(string path,float gain){audioFeedback?.StopTool();if(session.Sound)audioFeedback?.PlayTool(path,.7f*gain);}
        void UpdateToolPose()
        {
            if(presentingId.Length==0||toolCell<0||State==null)return;
            if(Modal||!gameObject.activeInHierarchy){CancelTool();StopToolPresentation();return;}
            if(!session.Sound)audioFeedback?.StopTool();
            float age=ToolAge;Vector2 center=DesignPoint(board.ScreenCenter(toolCell));var rt=toolEffectIcon.rectTransform;
            if(presentingId=="magic")
            {
                if(age<.92f&&age>=.78f)audioFeedback?.SetToolGain(.315f*(1-Mathf.Clamp01((age-.78f)/.14f)));
                Vector2 offset;
                if(age<.72f){float a=age/.72f*Mathf.PI*4;offset=new Vector2(Mathf.Cos(a)*39,Mathf.Sin(a)*21-48);}
                else if(age<.92f)offset=Vector2.Lerp(new Vector2(39,-48),Vector2.zero,GlitterRules.Ease((age-.72f)/.2f));
                else offset=new Vector2(9,-27)*Mathf.Clamp01((age-.92f)/.28f);
                rt.pivot=new Vector2(.6f,1-.377778f);rt.sizeDelta=Vector2.one*175.5f;
                GlitterUILayout.SetPivotPosition(rt,center+offset);
                rt.localRotation=Quaternion.Euler(0,0,-Mathf.Rad2Deg*(age<.72f?Mathf.Sin(age/.72f*Mathf.PI*4)*.12f:Mathf.Lerp(0,-.42f,Mathf.Clamp01((age-.72f)/.2f))));
                toolEffectIcon.color=new Color(1,1,1,age<.92f?1:1-Mathf.Clamp01((age-.92f)/.28f));
            }
            else
            {
                float t=Mathf.Clamp01(age/.28f);rt.pivot=new Vector2(.477778f,1-.566667f);
                rt.sizeDelta=Vector2.one*135*Mathf.Lerp(1.6f,.75f,t*t);GlitterUILayout.SetPivotPosition(rt,center-new Vector2(0,114*(1-t*t)));
                rt.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(.16f,0,t)*Mathf.Rad2Deg);toolEffectIcon.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1,t)));
                toolEffectIcon.gameObject.SetActive(age<.28f);
            }
        }
        public void ToggleZoom()
        {
            if(!CanToggleZoom||ForcedDoubleGuide)return;bool reset=board.ShouldResetZoom;float target=reset?1:board.MaxZoom;
            NavigationZoomButtonPressed();if(!Mathf.Approximately(target,board.Zoom))OnManualZoom();Click();
            board.MoveTo(target,reset?Vector2.zero:board.Pan,.32f,false,null,true);
        }
    }
}
