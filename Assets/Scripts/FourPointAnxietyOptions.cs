using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ClearMood
{
    // A single ordinal anxiety item, not a VAS or the STAI questionnaire.
    public sealed class FourPointAnxietyOptions
    {
        public const string InstrumentVersion = "ANXIETY_SINGLE_ITEM_4_ZH_1.0";
        private static readonly string[] Labels =
        {
            "完全不焦虑", "有一点焦虑", "比较焦虑", "非常焦虑"
        };
        private readonly Button[] buttons = new Button[4];
        private readonly Outline[] outlines = new Outline[4];
        private readonly TextMeshProUGUI[] texts = new TextMeshProUGUI[4];
        private readonly Action selectionChanged;
        private bool interactable;

        public int Value { get; private set; }
        public bool HasResponse => Value >= 1 && Value <= 4;
        public static string ResponseLabel(int value) =>
            value >= 1 && value <= 4 ? Labels[value - 1] : string.Empty;

        public FourPointAnxietyOptions(Transform parent, TMP_FontAsset font,
            Vector2 center, Action onSelectionChanged)
        {
            selectionChanged = onSelectionChanged;
            for (int i = 0; i < buttons.Length; i++)
            {
                int response = i + 1;
                var root = new GameObject("Anxiety Option " + response, typeof(RectTransform));
                root.transform.SetParent(parent, false);
                var rect = (RectTransform)root.transform;
                rect.sizeDelta = new Vector2(360f, 78f);
                rect.anchoredPosition = center + new Vector2(i % 2 == 0 ? -198f : 198f,
                    i < 2 ? 56f : -56f);
                Image image = root.AddComponent<Image>();
                image.color = Color.white;
                Button button = root.AddComponent<Button>();
                button.targetGraphic = image;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => Select(response));
                buttons[i] = button;
                outlines[i] = root.AddComponent<Outline>();
                outlines[i].effectColor = new Color32(45, 63, 45, 255);
                outlines[i].effectDistance = new Vector2(3f, -3f);
                var textObject = new GameObject("Label", typeof(RectTransform));
                textObject.transform.SetParent(root.transform, false);
                var textRect = (RectTransform)textObject.transform;
                textRect.sizeDelta = new Vector2(330f, 68f);
                var text = textObject.AddComponent<TextMeshProUGUI>();
                text.font = font;
                text.text = Labels[i];
                text.fontSize = 34f;
                text.color = new Color32(31, 36, 33, 255);
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                texts[i] = text;
            }
            ResetSelection();
        }

        public void ResetSelection()
        {
            Value = 0;
            SetInteractable(true);
            selectionChanged?.Invoke();
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool selected = Value == i + 1;
                var colors = buttons[i].colors;
                colors.normalColor = selected
                    ? new Color32(194, 213, 188, 255) : new Color32(250, 251, 248, 255);
                colors.highlightedColor = selected
                    ? new Color32(180, 201, 174, 255) : new Color32(226, 234, 223, 255);
                colors.pressedColor = new Color32(167, 190, 161, 255);
                colors.selectedColor = colors.normalColor;
                buttons[i].colors = colors;
                buttons[i].interactable = value;
                outlines[i].enabled = selected;
                texts[i].fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        private void Select(int value)
        {
            if (!interactable || !buttons[value - 1].gameObject.activeInHierarchy) return;
            Value = value;
            SetInteractable(true);
            selectionChanged?.Invoke();
        }
    }
}
