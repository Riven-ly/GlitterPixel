using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterGameplayPanel
    {
        [System.NonSerialized] public GameObject hardIntroPage;
        [System.NonSerialized] public RectTransform hardIntroCard;
        [System.NonSerialized] public CanvasGroup hardIntroOpacity;
        [System.NonSerialized] public Text hardIntroMessage;
        float hardIntroElapsed,hardIntroLastClock;
        static readonly string[] HardIntroMessages={
            "Believe  in  your  abilities\nand  keep  moving  forward!",
            "Believe in yourself.\nYou can do this!",
            "Trust yourself.\nLet your colors shine!",
            "You’ve got this!",
            "Tricky? Maybe.\nImpossible? Never!"
        };
        void TryPresentHardIntro(bool gameplay)
        {
            if(levelStartGuidesHeld||!gameplay||!session.CurrentLevel.IsHard||FirstTutorialShowing||hadSavedAttempt||State.Count>0||State.Complete||Modal)return;
            hardIntroActive=true;hardIntroElapsed=0;session.Save();hardIntroMessage.text=HardIntroMessages[Random.Range(0,HardIntroMessages.Length)];SetLocalActive(hardIntroPage,true);ApplyHardIntroPose();hardIntroLastClock=Time.realtimeSinceStartup;
        }
        void CloseHardIntro(){hardIntroActive=false;SetLocalActive(hardIntroPage,false);}
        void TickHardIntro()
        {
            if(levelStartGuidesHeld||!hardIntroActive||applicationPaused)return;if(!gameObject.activeInHierarchy||Completing||Modal){CloseHardIntro();return;}
            float now=Time.realtimeSinceStartup;hardIntroElapsed+=now-hardIntroLastClock;hardIntroLastClock=now;if(hardIntroElapsed>=1.4f){CloseHardIntro();return;}ApplyHardIntroPose();
        }
        void PauseHardIntro(bool paused){if(hardIntroActive){if(!paused)hardIntroLastClock=Time.realtimeSinceStartup;SetLocalActive(hardIntroPage,!paused);}}
        void ApplyHardIntroPose()
        {
            var safeScreen=Screen.safeArea;Vector2 safeTop=DesignPoint(new Vector2(safeScreen.xMin,safeScreen.yMax)),safeBottom=DesignPoint(new Vector2(safeScreen.xMax,safeScreen.yMin));
            float viewTop=DesignPoint(new Vector2(0,ScreenRect(board.viewport).yMax)).y,paletteTop=DesignPoint(new Vector2(0,ScreenRect(paletteScroll.transform).yMax)).y;
            float top=Mathf.Max(safeTop.y+189,viewTop),bottom=Mathf.Min(safeBottom.y,paletteTop),unit=Mathf.Min(1,Mathf.Min((safeBottom.x-safeTop.x)/831,Mathf.Max(1,bottom-top)/489));
            Vector2 position=new Vector2((safeTop.x+safeBottom.x)*.5f-391.5f*unit,top+(bottom-top-453*unit)*.5f);
            float entered=Mathf.Clamp01(hardIntroElapsed/.14f);entered=1-Mathf.Pow(1-entered,2);float fade=1-Mathf.Clamp01((hardIntroElapsed-1.2f)/.2f);
            hardIntroOpacity.alpha=Mathf.Min(entered,fade);hardIntroCard.localScale=Vector3.one*unit;position.y-=15*(1-entered)*unit;
            GlitterUILayout.SetPivotPosition(hardIntroCard,position+Vector2.Scale(hardIntroCard.rect.size,new Vector2(hardIntroCard.pivot.x,1-hardIntroCard.pivot.y))*unit);
        }
    }
}
