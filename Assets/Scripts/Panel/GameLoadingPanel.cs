using System;
using System.Collections;
using DG.Tweening;
using GlitterPixel;
using UnityEngine;
using UnityEngine.UI;

public sealed class GameLoadingPanel : UIBase
{
    public Slider slider;
    public Text loadingText, progressText;
    [SerializeField] GlitterUIFlow startupFlow;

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
        // Render 0% first and let the synchronous preparation frame finish before tweening.
        yield return null;
        yield return AnimateProgress(.9f, 1.8f).WaitForCompletion();
        yield return AnimateProgress(1, .2f).WaitForCompletion();
        yield return new WaitForSecondsRealtime(.1f);

        AddCallback(startupFlow.Initialize);
        Hide();
    }

    Tween AnimateProgress(float target, float duration) =>
        slider.DOValue(target, duration)
            .SetEase(Ease.Linear).SetUpdate(true).SetTarget(this)
            .OnUpdate(RefreshProgressText);

    void RefreshProgressText() => progressText.text = Mathf.RoundToInt(slider.value * 100) + "%";

    void OnDisable()
    {
        isOpen = false;
        StopAllCoroutines();
        DOTween.Kill(this);
    }
}
