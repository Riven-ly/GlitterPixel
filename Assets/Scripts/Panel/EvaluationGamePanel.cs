using System;
using GlitterPixel;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The imported rating dialog. Its first actual display permanently consumes the prompt.</summary>
public sealed class EvaluationGamePanel : GlitterUIPanel
{
    public const string ShownPreferenceKey = "EvaluationGame";
    public static bool HasBeenShown => !string.IsNullOrEmpty(PlayerPrefs.GetString(ShownPreferenceKey, ""));
    public static bool ShouldShowOnLevelStart(int levelIndex) => levelIndex >= 4 && !HasBeenShown;

    public Transform bg1, bg2;
    public Button btn1, btn2, btn3, btn4;
    public Button star1, star2, star3, star4, star5;
    public GameObject starObj1, starObj2, starObj3, starObj4, starObj5;
    public event Action<string, float> SoundRequested;
    public int SelectedStars => star;

    Button[] buttons;
    int star;
    bool connected, ratingClosing;

    void Awake() => ConnectButtons();

    void ConnectButtons()
    {
        if (connected) return;
        if (!bg1 || !bg2 || !btn1 || !btn2 || !btn3 || !btn4 ||
            !star1 || !star2 || !star3 || !star4 || !star5 ||
            !starObj1 || !starObj2 || !starObj3 || !starObj4 || !starObj5)
            throw new InvalidOperationException("EvaluationGamePanel is missing its authored controls.");
        buttons = new[] { btn1, btn2, btn3, btn4, star1, star2, star3, star4, star5 };
        btn1.onClick.AddListener(Close);
        btn2.onClick.AddListener(ShowStars);
        btn3.onClick.AddListener(Close);
        btn4.onClick.AddListener(Rate);
        star1.onClick.AddListener(ChooseOne);
        star2.onClick.AddListener(ChooseTwo);
        star3.onClick.AddListener(ChooseThree);
        star4.onClick.AddListener(ChooseFour);
        star5.onClick.AddListener(ChooseFive);
        connected = true;
    }

    public override void Open(object data = null, Action onClosed = null)
    {
        base.Open(data, onClosed);
        if (!isOpen || !isActiveAndEnabled) return;
        OtherSdkManager.Instance.CustomEvent("game_rating_show", "time", RatingEventTime());
        if (HasBeenShown) return;
        PlayerPrefs.SetString(ShownPreferenceKey, "shown");
        PlayerPrefs.Save();
    }

    public override void Refresh(object data = null)
    {
        ConnectButtons();
        ratingClosing = false;
        foreach (var button in buttons) button.interactable = true;
        bg1.gameObject.SetActive(false);
        bg2.gameObject.SetActive(true);
        SetStar(5);
    }

    bool CanInteract => !ratingClosing && isOpen && isActiveAndEnabled;
    void PlayClick() => SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);

    public void Close()
    {
        if (!CanInteract) return;
        PlayClick();
        Hide();
    }

    void ShowStars()
    {
        if (!CanInteract) return;
        PlayClick();
        bg1.gameObject.SetActive(false);
        bg2.gameObject.SetActive(true);
    }

    void ChooseOne() => ChooseStar(1);
    void ChooseTwo() => ChooseStar(2);
    void ChooseThree() => ChooseStar(3);
    void ChooseFour() => ChooseStar(4);
    void ChooseFive() => ChooseStar(5);
    void ChooseStar(int value)
    {
        if (!CanInteract) return;
        PlayClick();
        SetStar(value);
    }

    public void SetStar(int value)
    {
        star = Mathf.Clamp(value, 0, 5);
        starObj1.SetActive(star >= 1);
        starObj2.SetActive(star >= 2);
        starObj3.SetActive(star >= 3);
        starObj4.SetActive(star >= 4);
        starObj5.SetActive(star >= 5);
    }

    void Rate()
    {
        if (!CanInteract) return;
        PlayClick();
        if (star >= 4) AddCallback(OpenStore);
        Hide();
    }

    public override void Hide()
    {
        if (!CanInteract) return;
        ratingClosing = true;
        OtherSdkManager.Instance.CustomEvent("rating_close_time", "time", RatingEventTime());
        foreach (var button in buttons) button.interactable = false;
        AddCallback(ResetInterstitial);
        base.Hide();
    }

    static void ResetInterstitial()
    {
        if (AdManager.Instance) AdManager.Instance.ResetInterstitialAfterEvaluation();
    }

    static string RatingEventTime()
    {
        long seconds = (long)Time.realtimeSinceStartupAsDouble;
        return $"{seconds / 3600:D2}:{seconds / 60 % 60:D2}:{seconds % 60:D2}";
    }

    static void OpenStore()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Application.OpenURL("https://play.google.com/store/apps/details?id=" + Application.identifier);
#endif
    }

    protected override void OnDestroy()
    {
        if (connected)
        {
            if (btn1) btn1.onClick.RemoveListener(Close);
            if (btn2) btn2.onClick.RemoveListener(ShowStars);
            if (btn3) btn3.onClick.RemoveListener(Close);
            if (btn4) btn4.onClick.RemoveListener(Rate);
            if (star1) star1.onClick.RemoveListener(ChooseOne);
            if (star2) star2.onClick.RemoveListener(ChooseTwo);
            if (star3) star3.onClick.RemoveListener(ChooseThree);
            if (star4) star4.onClick.RemoveListener(ChooseFour);
            if (star5) star5.onClick.RemoveListener(ChooseFive);
        }
        connected = false;
        base.OnDestroy();
    }
}
