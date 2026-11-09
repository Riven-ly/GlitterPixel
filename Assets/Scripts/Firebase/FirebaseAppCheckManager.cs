using Firebase;
using Firebase.Extensions;
using UnityEngine;

public class FirebaseAppCheckManager : MonoBehaviour
{
    public static bool IsReady { get; private set; }
    private FirebaseApp app;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => IsReady = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        if (FindObjectOfType<FirebaseAppCheckManager>(true)) return;
        var host = new GameObject("FirebaseAppCheckManager");
        DontDestroyOnLoad(host);
        host.AddComponent<FirebaseAppCheckManager>();
    }

    private void Start()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            if (this == null) return;
            if (task.IsCanceled || task.IsFaulted)
            {
                IsReady = false;
                Debug.LogError("[Firebase] Dependency check failed: " + task.Exception);
                return;
            }
            var dependencyStatus = task.Result;
            // 无论成功失败都打出来，方便真机 logcat 验证 Firebase 是否真的起来了
            Debug.Log("[Firebase] DependencyStatus = " + dependencyStatus);
            if (dependencyStatus == DependencyStatus.Available)
            {
                try
                {
                    app = FirebaseApp.DefaultInstance;
                    //FirebaseMessagingSetup.Initialize();
                    IsReady = true;
                }
                catch (System.Exception exception)
                {
                    IsReady = false;
                    Debug.LogError("[Firebase] Notification initialization failed: " + exception.Message);
                }
            }
            else
            {
                IsReady = false;
                Debug.LogError(System.String.Format(
                  "Could not resolve all Firebase dependencies: {0}", dependencyStatus));
                // Firebase Unity SDK is not safe to use here.
            }
        });
    }

}
