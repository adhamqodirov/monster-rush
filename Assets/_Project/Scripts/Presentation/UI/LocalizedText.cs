using System;
using MonsterRush.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterRush.Presentation.UI
{
    /// <summary>Keeps a TMP label in sync with the current language. Add via <see cref="Localize(TextMeshProUGUI,string)"/>.</summary>
    public sealed class LocalizedText : MonoBehaviour
    {
        private TextMeshProUGUI _label;
        private Func<string> _source;

        public static LocalizedText Bind(TextMeshProUGUI label, Func<string> source)
        {
            if (!label.TryGetComponent(out LocalizedText binding))
            {
                binding = label.gameObject.AddComponent<LocalizedText>();
            }

            binding._label = label;
            binding._source = source;
            binding.Refresh();
            return binding;
        }

        public void Refresh()
        {
            if (_label != null && _source != null)
            {
                _label.text = _source();
            }
        }

        private void OnEnable() => Loc.Changed += Refresh;

        private void OnDisable() => Loc.Changed -= Refresh;
    }

    public static class LocalizationExtensions
    {
        public static TextMeshProUGUI Localize(this TextMeshProUGUI label, string key)
        {
            LocalizedText.Bind(label, () => Loc.T(key));
            return label;
        }

        public static TextMeshProUGUI Localize(this TextMeshProUGUI label, Func<string> source)
        {
            LocalizedText.Bind(label, source);
            return label;
        }

        public static Button Localize(this Button button, string key)
        {
            button.GetComponentInChildren<TextMeshProUGUI>().Localize(key);
            return button;
        }
    }
}
