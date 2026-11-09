using System;
using System.Collections;
using DG.Tweening;
using GlitterPixel;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameLoadingPanel : UIBase
{
    const float LoadingReportDelay = 1f;

    public Slider slider;
    public Text loadingText, progressText;
    [SerializeField] GlitterUIFlow startupFlow;
    Tween progressTween;

    void OnEnable() => isOpen = true;

    void Start()
    {
        if (!startupFlow || !LanguageManager.Instance)
            throw new InvalidOperationException("The loading panel requires the scene startup flow and language manager.");

        string caption = LanguageManager.Instance.GetText("Loading");
        slider.SetValueWithoutNotify(0);
        RefreshProgressText();
        loadingText.text = caption + ".";
        DOTween.Sequence()
            .AppendCallback(() => loadingText.text = caption + ".")
            .AppendInterval(.3f)
            .AppendCallback(() => loadingText.text = caption + "..")
            .AppendInterval(.3f)
            .AppendCallback(() => loadingText.text = caption + "...")
            .AppendInterval(.3f)
            .SetLoops(-1)
            .SetUpdate(true)
            .SetTarget(this);

        StartCoroutine(LoadGame());
    }

    IEnumerator LoadGame()
    {
        yield return null;
        startupFlow.PrepareStartup();
        NetworkChecker.Instance.BlockingChanged += OnNetworkBlockingChanged;
        // Render 0% first and let the synchronous preparation frame finish before tweening.
        yield return null;
        yield return AnimateProgress(.9f, 1.8f)
            .InsertCallback(LoadingReportDelay, () => OtherSdkManager.Instance.CustomEvent("load_page_start"))
            .WaitForCompletion();
        yield return AnimateProgress(1, .2f, .1f).WaitForCompletion();

        OtherSdkManager.Instance.CustomEvent("load_page_end");
        AddCallback(startupFlow.Initialize);
        Hide();
    }

    Sequence AnimateProgress(float target, float duration, float hold = 0)
    {
        var sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        sequence.Append(slider.DOValue(target, duration).SetEase(Ease.Linear).OnUpdate(RefreshProgressText));
        if (hold > 0) sequence.AppendInterval(hold);
        progressTween = sequence;
        if (NetworkChecker.Instance.IsBlocking) progressTween.Pause();
        return sequence;
    }

    void OnNetworkBlockingChanged(bool blocked)
    {
        if (progressTween == null || !progressTween.IsActive()) return;
        if (blocked) progressTween.Pause();
        else progressTween.Play();
    }

    void RefreshProgressText() => progressText.text = Mathf.RoundToInt(slider.value * 100) + "%";

    void OnDisable()
    {
        isOpen = false;
        if (NetworkChecker.Instance) NetworkChecker.Instance.BlockingChanged -= OnNetworkBlockingChanged;
        progressTween = null;
        StopAllCoroutines();
        DOTween.Kill(this);
    }
}
