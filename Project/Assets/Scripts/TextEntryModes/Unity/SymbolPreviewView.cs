using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TextEntryModes.Unity
{
    /// <summary>Symbols and separators are separate graphics, so punctuation stays unambiguous.</summary>
    public sealed class SymbolPreviewView : MonoBehaviour
    {
        private readonly List<Text> _symbols = new List<Text>();
        private readonly List<Text> _separators = new List<Text>();
        private Font _font;

        public static SymbolPreviewView Create(Transform parent, Vector2 position)
        {
            var obj = new GameObject("Symbol Preview", typeof(RectTransform), typeof(SymbolPreviewView));
            obj.layer = 5;
            obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(360, 80);
            return obj.GetComponent<SymbolPreviewView>();
        }

        public void SetSymbols(IReadOnlyList<string> symbols)
        {
            if (symbols == null) throw new ArgumentNullException(nameof(symbols));
            if (!_font) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            while (_symbols.Count < symbols.Count)
            {
                _symbols.Add(CreateText("Symbol", 28, new Color(0.94f, 0.91f, 0.98f), 112));
                _separators.Add(CreateText("Separator", 20, new Color(0.42f, 0.48f, 0.58f, 0.8f), 20));
            }
            for (var i = 0; i < _symbols.Count; ++i)
            {
                var active = i < symbols.Count;
                _symbols[i].gameObject.SetActive(active);
                _separators[i].gameObject.SetActive(false);
                if (!active) continue;
                var row = i / 3;
                var column = i % 3;
                var columns = Mathf.Min(3, symbols.Count - row * 3);
                var x = (column - (columns - 1) * 0.5f) * 120f;
                _symbols[i].rectTransform.anchoredPosition = new Vector2(x, -row * 38f);
                _symbols[i].text = symbols[i] == " " ? "пробел" : symbols[i];
                if (column == columns - 1) continue;
                _separators[i].rectTransform.anchoredPosition = new Vector2(x + 60f, -row * 38f);
                _separators[i].text = "·";
                _separators[i].gameObject.SetActive(true);
            }
        }

        private Text CreateText(string name, int size, Color color, float width)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            obj.layer = 5;
            obj.transform.SetParent(transform, false);
            var rect = (RectTransform)obj.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(width, 38);
            var text = obj.GetComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }
    }
}
