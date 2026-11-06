using UnityEngine;

namespace GlitterPixel.Withdrawal
{
    public static class WithdrawalAssets
    {
        public static Sprite Sprite(string path) => Resources.Load<Sprite>("TxElement/" + path);
        public static GameObject Prefab(string path) => Resources.Load<GameObject>("TxElement/" + path);
    }
}
