// GENERATED DATA-ONLY BINDING. No original game/SDK methods or lifecycle behavior is implemented.
// Source: Scripts/Foundation.JobTween/Foundation/JobTween/Animations/LocalScaleAnimation.cs
// Original identity: Foundation.JobTween :: Foundation.JobTween.Animations.LocalScaleAnimation
// Original MonoScript GUID: 0faa37015cf574f6f716aea69a61a546
// Public fields preserve editable serialized data and static scene/prefab references.
// Any type substitutions and limitations are listed in component-map.json.
namespace RoyalSmash.RecoveredData.Foundation_JobTween.Foundation.JobTween.Animations
{
    [global::UnityEngine.AddComponentMenu("Royal Smash/Recovered Data/LocalScaleAnimation (Data Only)")]
    public class LocalScaleAnimation : global::UnityEngine.MonoBehaviour
    {
        // Original Foundation.JobTween.Animations.AnimationBase :: Transform
        public global::UnityEngine.Object Target;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool InitialState;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool UseAnimationGroupBroadcast;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool StartFromFixedState;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool Loop;

        // Original Foundation.JobTween.Animations.AnimationBase :: TweenLoopType
        public DataEnum_TweenLoopType_5a6820ff LoopType;

        // Original Foundation.JobTween.Animations.AnimationBase :: int
        public int LoopCount;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool StartOnAwake;

        // Original Foundation.JobTween.Animations.AnimationBase :: Vector3
        public global::UnityEngine.Vector3 InValue;

        // Original Foundation.JobTween.Animations.AnimationBase :: float
        public float InDuration;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool AllowCustomInEase;

        // Original Foundation.JobTween.Animations.AnimationBase :: JTEase
        public DataEnum_JTEase_4f950289 InEase;

        // Original Foundation.JobTween.Animations.AnimationBase :: EaseSelector
        public Data_EaseSelector_313b1f93 InEaseSelector;

        // Original Foundation.JobTween.Animations.AnimationBase :: float
        public float InDelay;

        // Original Foundation.JobTween.Animations.AnimationBase :: Vector3
        public global::UnityEngine.Vector3 OutValue;

        // Original Foundation.JobTween.Animations.AnimationBase :: float
        public float OutDuration;

        // Original Foundation.JobTween.Animations.AnimationBase :: bool
        public bool AllowCustomOutEase;

        // Original Foundation.JobTween.Animations.AnimationBase :: JTEase
        public DataEnum_JTEase_4f950289 OutEase;

        // Original Foundation.JobTween.Animations.AnimationBase :: EaseSelector
        public Data_EaseSelector_313b1f93 OutEaseSelector;

        // Original Foundation.JobTween.Animations.AnimationBase :: float
        public float OutDelay;

        // Original Foundation.JobTween.Animations.AnimationBase :: UnityEvent
        public global::UnityEngine.Events.UnityEvent OnInStarted;

        // Original Foundation.JobTween.Animations.AnimationBase :: UnityEvent
        public global::UnityEngine.Events.UnityEvent OnInCompleted;

        // Original Foundation.JobTween.Animations.AnimationBase :: UnityEvent
        public global::UnityEngine.Events.UnityEvent OnOutStarted;

        // Original Foundation.JobTween.Animations.AnimationBase :: UnityEvent
        public global::UnityEngine.Events.UnityEvent OnOutCompleted;

        // Original Foundation.JobTween.Animations.LocalScaleAnimation :: bool
        public bool UseGerpInterpolation;

    }

    // Original enum identity: Foundation.JobTween :: Foundation.JobTween.TweenLoopType
    public enum DataEnum_TweenLoopType_5a6820ff : int
    {
        None = 0,
        Restart = 1,
        Yoyo = 2,
    }

    // Original enum identity: Foundation.JobTween :: Foundation.JobTween.JTEase
    public enum DataEnum_JTEase_4f950289 : int
    {
        Linear = 0,
        InQuad = 1,
        OutQuad = 2,
        InOutQuad = 3,
        InCubic = 28,
        OutCubic = 29,
        InOutCubic = 30,
        InQuint = 4,
        OutQuint = 5,
        InOutQuint = 6,
        InBack = 7,
        OutBack = 8,
        InOutBack = 9,
        InElastic = 10,
        OutElastic = 11,
        InOutElastic = 12,
        InBounce = 13,
        OutBounce = 14,
        InOutBounce = 15,
        InSine = 16,
        OutSine = 17,
        InOutSine = 18,
        Pow_1_3 = 19,
        LoopBackQuad = 20,
        OutInQuad = 21,
        InExpo = 22,
        OutExpo = 23,
        InOutExpo = 24,
        OutInExpo = 25,
        OutInQuint = 26,
        SmoothStep = 27,
    }

    // Original enum identity: Foundation.JobTween :: Foundation.JobTween.EaseType
    public enum DataEnum_EaseType_b878c966 : byte
    {
        BuiltIn = 0,
        EaseAsset = 5,
    }

    // Editable serialized data only. Original identity: Foundation.JobTween :: Foundation.JobTween.EaseSelector
    [global::System.Serializable]
    public class Data_EaseSelector_313b1f93
    {
        // Original Foundation.JobTween.EaseSelector :: EaseType
        public DataEnum_EaseType_b878c966 Type;

        // Original Foundation.JobTween.EaseSelector :: JTEase
        public DataEnum_JTEase_4f950289 Ease;

        // Original Foundation.JobTween.EaseSelector :: CustomEaseAsset
        public global::UnityEngine.Object EaseAsset;

    }

}
