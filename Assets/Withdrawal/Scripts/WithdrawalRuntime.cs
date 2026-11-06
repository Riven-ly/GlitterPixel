using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GlitterPixel.Withdrawal
{
    /// <summary>Registers the local withdrawal prefabs with the existing UI manager.</summary>
    [DisallowMultipleComponent]
    public sealed class WithdrawalRuntime : MonoBehaviour
    {
        const string PrefabDirectory = "TxElement/Prefab/";
        public TxElementMananger Manager { get; private set; }

        public void Initialize(GlitterGameSession session, Action openMain, Action requestPlay,
            Action<string,float> playSound, Action<int> grantCoins)
        {
            if (Manager) return;
            var managerObject = Instantiate(Load("TxElementMananger"));
            managerObject.name = "TxElementMananger";
            SceneManager.MoveGameObjectToScene(managerObject, gameObject.scene);
            Manager = managerObject.GetComponent<TxElementMananger>();
            if (!Manager) throw new InvalidOperationException("The withdrawal manager prefab is missing its script.");
            Manager.Configure(session, openMain, requestPlay, playSound, grantCoins);
            Register("TxElementPanel");
            Register("TxElementTypeSelectPanel");
            Register("TxElementFinalStepPanel");
            Register("TxElementGameStartPanel");
        }

        static GameObject Load(string fileName)
        {
            string path = PrefabDirectory + fileName;
            var prefab = Resources.Load<GameObject>(path);
            if (!prefab) throw new InvalidOperationException("Missing withdrawal prefab: " + path);
            return prefab;
        }

        static void Register(string fileName) => UIManager.Instance.AddSpecialUI(Load(fileName));
        public void ShowMain() => UIManager.Instance.OpenUI<TxElementPanel>();
        public void ShowLevelStart(Action onClosed = null)
        {
            UIManager.Instance.OpenUI<TxElementGameStartPanel>();
            UIManager.Instance.GetUI<TxElementGameStartPanel>().AddCallback(onClosed);
        }
        void OnDestroy()
        {
            if (Manager) Destroy(Manager.gameObject);
        }
    }
}
