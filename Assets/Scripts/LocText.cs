using TMPro;
using UnityEngine;

namespace FartTogether
{
    // Translates its TMP text whenever the game writes new (English) text into it, and re-renders on
    // language changes. The English source is serialized so cloned labels keep it.
    [DisallowMultipleComponent]
    public sealed class LocText : MonoBehaviour
    {
        [SerializeField] private string source;
        [SerializeField] private string shown;
        private TMP_Text text;

        private void Awake() => text = GetComponent<TMP_Text>();
        private void OnEnable()
        {
            Loc.Changed += Refresh;
            Sync();
        }
        private void OnDisable() => Loc.Changed -= Refresh;
        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (!text || text.text == shown)
                return;
            source = text.text;
            Refresh();
        }

        private void Refresh()
        {
            if (!text || source == null)
                return;
            shown = Loc.T(source);
            text.text = shown;
        }
    }
}
