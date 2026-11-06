using System;
using GlitterPixel;
using UnityEngine;
using UnityEngine.UI;

/// <summary>RoyalSmash's settings presentation, using the current game's saved preferences.</summary>
public sealed class SettingPanel : GlitterUIPanel
{
    public Button hideBtn, privacyPolicy, termsOfServic;
    public Button musicBtn, nomusicBtn, soundBtn, nosoundBtn, vibrationBtn, novibrationBtn;
    public Transform btnAll, panel1, panel1_btnRoot, panel2, panel2_btnRoot;
    public Button continueBtn, resetGameBtn;
    public event Action<GlitterSettingId, bool> Changed;
    public event Action RestartRequested;
    public event Action<string, float> SoundRequested;

    Button[] buttons;
    bool connected, settingsClosing, fromHome, musicEnabled, soundEnabled, vibrationEnabled;

    void Awake() => ConnectButtons();

    void ConnectButtons()
    {
        if (connected) return;
        if (!hideBtn || !privacyPolicy || !termsOfServic || !musicBtn || !nomusicBtn ||
            !soundBtn || !nosoundBtn || !vibrationBtn || !novibrationBtn ||
            !btnAll || !panel1 || !panel2 || !panel2_btnRoot || !continueBtn || !resetGameBtn)
            throw new InvalidOperationException("SettingPanel is missing its authored controls.");
        buttons = new[] { hideBtn, privacyPolicy, termsOfServic, musicBtn, nomusicBtn,
            soundBtn, nosoundBtn, vibrationBtn, novibrationBtn, continueBtn, resetGameBtn };
        hideBtn.onClick.AddListener(Close);
        continueBtn.onClick.AddListener(Close);
        resetGameBtn.onClick.AddListener(ResetLevel);
        musicBtn.onClick.AddListener(DisableMusic);
        nomusicBtn.onClick.AddListener(EnableMusic);
        soundBtn.onClick.AddListener(DisableSound);
        nosoundBtn.onClick.AddListener(EnableSound);
        vibrationBtn.onClick.AddListener(DisableVibration);
        novibrationBtn.onClick.AddListener(EnableVibration);
        privacyPolicy.onClick.AddListener(OpenPrivacyPolicy);
        termsOfServic.onClick.AddListener(OpenTermsOfService);
        connected = true;
    }

    public override void Refresh(object data = null)
    {
        if (!(data is GlitterSettingsPanelData snapshot))
            throw new ArgumentException("SettingPanel requires a settings snapshot.", nameof(data));
        ConnectButtons();
        settingsClosing = false;
        foreach (var button in buttons) button.interactable = true;
        // The source's complete card owns the close button and legal links.
        panel1.gameObject.SetActive(false);
        panel2.gameObject.SetActive(true);
        btnAll.SetParent(panel2_btnRoot, false);
        btnAll.localPosition = Vector3.zero;
        continueBtn.gameObject.SetActive(false);
        ApplySnapshot(snapshot);
    }

    public void ApplySnapshot(GlitterSettingsPanelData snapshot)
    {
        fromHome = snapshot.FromHome;
        musicEnabled = snapshot.Music;
        soundEnabled = snapshot.Sound;
        vibrationEnabled = snapshot.Vibration;
        ShowPair(musicBtn, nomusicBtn, musicEnabled);
        ShowPair(soundBtn, nosoundBtn, soundEnabled);
        ShowPair(vibrationBtn, novibrationBtn, vibrationEnabled);
        resetGameBtn.gameObject.SetActive(!fromHome);
    }

    static void ShowPair(Button on, Button off, bool enabled)
    {
        on.gameObject.SetActive(enabled);
        off.gameObject.SetActive(!enabled);
    }

    bool CanInteract => isOpen && isActiveAndEnabled && !settingsClosing;
    void Click() => SoundRequested?.Invoke("assets/audio/sfx/ui_tap", .7f);
    void DisableMusic() => Set(GlitterSettingId.Music, false);
    void EnableMusic() => Set(GlitterSettingId.Music, true);
    void DisableSound() => Set(GlitterSettingId.Sound, false);
    void EnableSound() => Set(GlitterSettingId.Sound, true);
    void DisableVibration() => Set(GlitterSettingId.Vibration, false);
    void EnableVibration() => Set(GlitterSettingId.Vibration, true);

    void Set(GlitterSettingId setting, bool enabled)
    {
        if (!CanInteract) return;
        if (setting == GlitterSettingId.Music) { musicEnabled = enabled; ShowPair(musicBtn, nomusicBtn, enabled); }
        else if (setting == GlitterSettingId.Sound) { soundEnabled = enabled; ShowPair(soundBtn, nosoundBtn, enabled); }
        else { vibrationEnabled = enabled; ShowPair(vibrationBtn, novibrationBtn, enabled); }
        Changed?.Invoke(setting, enabled);
        Click();
    }

    public void Close()
    {
        if (!CanInteract) return;
        Click();
        Hide();
    }

    void ResetLevel()
    {
        if (!CanInteract || fromHome) return;
        Click();
        AddCallback(RequestRestart);
        Hide();
    }

    void RequestRestart() => RestartRequested?.Invoke();

    void OpenPrivacyPolicy()
    {
        if (!CanInteract) return;
        Click();
        Application.OpenURL("https://sites.google.com/view/smash-blast-block-puzzle");
    }

    void OpenTermsOfService()
    {
        if (!CanInteract) return;
        Click();
        Application.OpenURL("https://sites.google.com/view/smash-blast-puzzle-terms");
    }

    public override void Hide()
    {
        if (!CanInteract) return;
        settingsClosing = true;
        foreach (var button in buttons) button.interactable = false;
        base.Hide();
    }

    protected override void OnDestroy()
    {
        if (connected)
        {
            if (hideBtn) hideBtn.onClick.RemoveListener(Close);
            if (continueBtn) continueBtn.onClick.RemoveListener(Close);
            if (resetGameBtn) resetGameBtn.onClick.RemoveListener(ResetLevel);
            if (musicBtn) musicBtn.onClick.RemoveListener(DisableMusic);
            if (nomusicBtn) nomusicBtn.onClick.RemoveListener(EnableMusic);
            if (soundBtn) soundBtn.onClick.RemoveListener(DisableSound);
            if (nosoundBtn) nosoundBtn.onClick.RemoveListener(EnableSound);
            if (vibrationBtn) vibrationBtn.onClick.RemoveListener(DisableVibration);
            if (novibrationBtn) novibrationBtn.onClick.RemoveListener(EnableVibration);
            if (privacyPolicy) privacyPolicy.onClick.RemoveListener(OpenPrivacyPolicy);
            if (termsOfServic) termsOfServic.onClick.RemoveListener(OpenTermsOfService);
        }
        connected = false;
        base.OnDestroy();
    }
}
