using DG.Tweening;
using GlitterPixel;
using UnityEngine;
using UnityEngine.UI;

public sealed class NetworkCheckerPanel : GlitterUIPanel
{
    [SerializeField] Button retryButton;
    [SerializeField] CanvasGroup retryOpacity;
    [SerializeField] Text title, description, retryLabel;

    Tween retryCooldown;

    void Awake() => retryButton.onClick.AddListener(Retry);

    public override void Refresh(object data = null)
    {
        StopRetryCooldown();
        SetRetryEnabled(true);
        var language = LanguageManager.Instance;
        title.text = language.GetText("NetworkTitle");
        description.text = language.GetText("NetworkStr");
        retryLabel.text = language.GetText("RETRY");
    }

    void Retry()
    {
        var checker = NetworkChecker.Instance;
        if (!checker) return;
        checker.PlayRetrySound();
        SetRetryEnabled(false);
        if (checker.CheckNetworkManually())
        {
            AddCallback(checker.OnRetryClosed);
            Hide();
            return;
        }

        retryCooldown = DOVirtual.DelayedCall(2f, () =>
        {
            retryCooldown = null;
            SetRetryEnabled(true);
        }).SetUpdate(true);
    }

    void SetRetryEnabled(bool enabled)
    {
        retryButton.interactable = enabled;
        retryOpacity.alpha = enabled ? 1f : .5f;
    }

    void StopRetryCooldown()
    {
        retryCooldown?.Kill();
        retryCooldown = null;
    }

    protected override void OnDisable()
    {
        StopRetryCooldown();
        base.OnDisable();
    }

    protected override void OnDestroy()
    {
        StopRetryCooldown();
        if (retryButton) retryButton.onClick.RemoveListener(Retry);
        base.OnDestroy();
    }
}
