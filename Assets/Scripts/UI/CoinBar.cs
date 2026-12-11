using TMPro;
using UnityEngine;

namespace FartTogether.UI
{
    public sealed class CoinBar : MonoBehaviour
    {
        public TMP_Text amount;
        private void OnEnable() => amount.text = LocalGame.Coins.ToString();
    }
}
