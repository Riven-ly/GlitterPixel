using System;

namespace GlitterPixel
{
    [Serializable] public sealed class GlitterCompletionReceipt
    {
        public int version,@base,ad_multiplier=3;
        public string level_id;
        public bool bonus_claimed,settled,inferredLegacy;
        public int BeforeCollection(int balance)=>Math.Max(0,balance-(settled?0:Math.Max(0,@base)));
        public bool ClaimBonus(ref int balance)
        {
            if(settled||bonus_claimed||@base<=0)return false;
            balance+=@base*(Math.Max(1,ad_multiplier)-1);bonus_claimed=settled=true;return true;
        }
    }

    // board_controller completion_* methods; a controller lifetime caches rating and message.
    public sealed class GlitterCompletionSummary
    {
        public readonly string TimeText,TimeGrade,ComboGrade,Rating,Message;
        public readonly int ElapsedSeconds,MaxCombo,Percent;
        static readonly string[] S={"Your completion speed beat %d%% of players! A well-deserved S rank!","Perfect clear! Your overall score beat %d%% of players!"};
        static readonly string[] A={"Sharp eyes! Your overall score beat %d%% of players!","Great job! Your overall score beat %d%% of players! Just one step away from S!"};
        static readonly string[] B={"So close! Your overall score beat %d%% of players!"};
        public static string GradeTime(double elapsed,int fillSteps,double average)
        {
            double expected=fillSteps*Math.Max(.01,average);if(elapsed<expected*1.05)return "S";if(elapsed<expected*1.2)return "A";return "";
        }
        public GlitterCompletionSummary(double elapsed,int fillSteps,double average,int maxCombo,string comboGrade,string skin,Func<int,int,int> random)
        {
            ElapsedSeconds=Math.Max(0,(int)Math.Floor(elapsed));TimeText=(ElapsedSeconds/60).ToString("00")+":"+(ElapsedSeconds%60).ToString("00");MaxCombo=maxCombo;ComboGrade=comboGrade;TimeGrade=GradeTime(elapsed,fillSteps,average);Rating=TimeGrade=="S"?"S":TimeGrade=="A"?"A":"B";
            Percent=random(Rating=="S"?90:Rating=="A"?85:80,Rating=="S"?100:Rating=="A"?91:86);var options=Rating=="S"?S:Rating=="A"?A:B;string template=options[random(0,options.Length)];
            if(skin=="yarn")
            {
                string[] yarn={Rating=="S"?"Beautiful stitches! Your overall score beat %d%% of players!":Rating=="A"?"Great stitching! Your overall score beat %d%% of players!":"Keep stitching! Your overall score beat %d%% of players!"};template=yarn[random(0,yarn.Length)];
            }
            Message=template.Replace("%d%%",Percent+"%");
        }
    }
}
