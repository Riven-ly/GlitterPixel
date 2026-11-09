using System;
using System.Collections;
using UnityEngine;

public sealed class NetworkChecker : MonoBehaviour
{
    public static NetworkChecker Instance { get; private set; }
    public bool IsNetworkAvailable { get; private set; } = true;
    public bool IsBlocking => panel && panel.isOpen;
    public event Action<bool> BlockingChanged;

    NetworkCheckerPanel panel;
    Action<string, float> playSound;
    Coroutine checking;
    bool initialized;

    void Awake() => Instance = this;

    public void Initialize(Action<string, float> sound)
    {
        if (initialized) return;
        initialized = true;
        playSound = sound;
        StartChecking();
    }

    void OnEnable()
    {
        if (initialized) StartChecking();
    }

    void StartChecking()
    {
        CheckNetworkManually();
        if (checking == null && isActiveAndEnabled)
            checking = StartCoroutine(CheckPeriodically());
    }

    IEnumerator CheckPeriodically()
    {
        while (true)
        {
            yield return new WaitForSecondsRealtime(IsNetworkAvailable ? 5f : 2f);
            CheckNetworkManually();
        }
    }

    public bool CheckNetworkManually()
    {
        IsNetworkAvailable = Application.internetReachability != NetworkReachability.NotReachable;
        if (!IsNetworkAvailable && !IsBlocking && UIManager.Instance)
        {
            UIManager.Instance.OpenUI<NetworkCheckerPanel>();
            panel = UIManager.Instance.GetUI<NetworkCheckerPanel>();
            if (IsBlocking) BlockingChanged?.Invoke(true);
        }
        return IsNetworkAvailable;
    }

    internal void PlayRetrySound() => playSound?.Invoke("assets/audio/sfx/ui_tap", .7f);

    internal void OnRetryClosed()
    {
        if (CheckNetworkManually()) BlockingChanged?.Invoke(false);
    }

    void OnApplicationFocus(bool focused)
    {
        if (initialized && focused) CheckNetworkManually();
    }

    void OnApplicationPause(bool paused)
    {
        if (initialized && !paused) CheckNetworkManually();
    }

    void OnDisable()
    {
        if (checking != null) StopCoroutine(checking);
        checking = null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
