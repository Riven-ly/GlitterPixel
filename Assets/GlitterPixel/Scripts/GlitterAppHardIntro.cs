using UnityEngine;
using UnityEngine.UI;

namespace GlitterPixel
{
    public sealed partial class GlitterApp
    {
        public GameObject hardIntroPage;
        public RectTransform hardIntroCard;
        public CanvasGroup hardIntroOpacity;
        public Text hardIntroMessage;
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
            if(!gameplay||!Levels[LevelIndex].IsHard||FirstTutorialShowing||hadSavedAttempt||State.Count>0||State.Complete||Modal)return;
            hardIntroActive=true;hardIntroElapsed=0;SaveProgress();hardIntroMessage.text=HardIntroMessages[Random.Range(0,HardIntroMessages.Length)];hardIntroPage.SetActive(true);ApplyHardIntroPose();hardIntroLastClock=Time.realtimeSinceStartup;
        }
        void CloseHardIntro(){hardIntroActive=false;hardIntroPage.SetActive(false);}
        void TickHardIntro()
        {
            if(!hardIntroActive||applicationPaused)return;if(!gamePage.activeInHierarchy||Completing||Modal){CloseHardIntro();return;}
            float now=Time.realtimeSinceStartup;hardIntroElapsed+=now-hardIntroLastClock;hardIntroLastClock=now;if(hardIntroElapsed>=1.4f){CloseHardIntro();return;}ApplyHardIntroPose();
        }
        void PauseHardIntro(bool paused){if(hardIntroActive){if(!paused)hardIntroLastClock=Time.realtimeSinceStartup;hardIntroPage.SetActive(!paused);}}
        void ApplyHardIntroPose()
        {
            var safeScreen=Screen.safeArea;Vector2 safeTop=DesignPoint(new Vector2(safeScreen.xMin,safeScreen.yMax)),safeBottom=DesignPoint(new Vector2(safeScreen.xMax,safeScreen.yMin));
            float viewTop=DesignPoint(new Vector2(0,ScreenRect(board.viewport).yMax)).y,paletteTop=DesignPoint(new Vector2(0,ScreenRect(paletteScroll.transform).yMax)).y;
            float top=Mathf.Max(safeTop.y+126,viewTop),bottom=Mathf.Min(safeBottom.y,paletteTop),unit=Mathf.Min(1,Mathf.Min((safeBottom.x-safeTop.x)/554,Mathf.Max(1,bottom-top)/326));
            Vector2 position=new Vector2((safeTop.x+safeBottom.x)*.5f-261*unit,top+(bottom-top-302*unit)*.5f);
            float entered=Mathf.Clamp01(hardIntroElapsed/.14f);entered=1-Mathf.Pow(1-entered,2);float fade=1-Mathf.Clamp01((hardIntroElapsed-1.2f)/.2f);
            hardIntroOpacity.alpha=Mathf.Min(entered,fade);hardIntroCard.localScale=Vector3.one*unit;position.y-=10*(1-entered)*unit;hardIntroCard.anchoredPosition=new Vector2(position.x,-position.y);
        }
    }
}
