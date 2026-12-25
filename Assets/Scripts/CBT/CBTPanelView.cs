using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ClearMood.CBT
{
    [DisallowMultipleComponent]
    public sealed class CBTPanelView : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color32(244, 242, 235, 250);
        private static readonly Color InkColor = new Color32(31, 36, 33, 255);
        private static readonly Color SageColor = new Color32(120, 158, 107, 255);
        private static readonly Color SelectedColor = new Color32(203, 215, 197, 255);
        private static readonly Color ButtonColor = new Color32(255, 254, 249, 255);

        private Canvas canvas;
        private TMP_FontAsset runtimeFont;
        private TextMeshProUGUI phaseLabel;
        private TextMeshProUGUI contextLabel;
        private TextMeshProUGUI bodyLabel;
        private TextMeshProUGUI exampleLabel;
        private TextMeshProUGUI selectionLabel;
        private Image readingBand;
        private readonly Button[] optionButtons = new Button[4];
        private readonly TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[4];
        private readonly string[] optionIds = new string[4];
        private Button pauseButton;
        private Button exitButton;
        private GameObject pauseOverlay;
        private bool optionsVisible;
        private Action<string> optionSelected;

        public bool Build(
            Transform playerCamera,
            Font sourceFont,
            float viewingDistance,
            float heightOffset,
            Action onPause,
            Action onResume,
            Action onExit)
        {
            if (playerCamera == null || sourceFont == null)
            {
                Debug.LogError("CBT panel requires a player camera and a Chinese-capable source font.", this);
                return false;
            }

            EnsureEventSystem();
            runtimeFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (runtimeFont == null)
            {
                Debug.LogError("CBT panel could not create its runtime TMP font.", this);
                return false;
            }
            runtimeFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = playerCamera.GetComponent<Camera>();
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 18f;
            gameObject.AddComponent<GraphicRaycaster>();
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            RectTransform rootRect = GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(1100f, 900f);
            transform.localScale = Vector3.one * 0.0013f;
            PlaceOnce(playerCamera, viewingDistance, heightOffset);

            Image panel = gameObject.AddComponent<Image>();
            panel.color = PanelColor;

            CreateText(transform, "Title", new Vector2(0f, 395f), new Vector2(900f, 55f),
                38f, FontStyles.Bold, "认知重构练习");
            phaseLabel = CreateText(transform, "Phase", new Vector2(0f, 345f), new Vector2(900f, 42f),
                25f, FontStyles.Normal, string.Empty);
            phaseLabel.color = new Color32(75, 91, 72, 255);

            exampleLabel = CreateText(transform, "Example Label", new Vector2(390f, 345f),
                new Vector2(190f, 42f), 23f, FontStyles.Bold, "练习示例");
            exampleLabel.color = new Color32(91, 78, 63, 255);
            exampleLabel.gameObject.SetActive(false);

            contextLabel = CreateText(transform, "Context", new Vector2(0f, 285f), new Vector2(920f, 70f),
                26f, FontStyles.Normal, string.Empty);
            contextLabel.color = new Color32(70, 82, 68, 255);
            contextLabel.gameObject.SetActive(false);

            GameObject bandObject = new GameObject("Reading Area");
            bandObject.transform.SetParent(transform, false);
            RectTransform bandRect = bandObject.AddComponent<RectTransform>();
            bandRect.anchoredPosition = new Vector2(0f, 155f);
            bandRect.sizeDelta = new Vector2(960f, 210f);
            readingBand = bandObject.AddComponent<Image>();
            readingBand.color = new Color(0.47f, 0.62f, 0.42f, 0.08f);
            readingBand.raycastTarget = false;

            bodyLabel = CreateText(bandObject.transform, "Main Text", Vector2.zero, new Vector2(890f, 175f),
                36f, FontStyles.Normal, string.Empty);
            bodyLabel.enableAutoSizing = true;
            bodyLabel.fontSizeMin = 27f;
            bodyLabel.fontSizeMax = 40f;

            float firstOptionY = 30f;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                optionButtons[i] = CreateButton(
                    transform,
                    "Option " + (i + 1),
                    new Vector2(0f, firstOptionY - i * 88f),
                    new Vector2(920f, 74f),
                    string.Empty,
                    29f);
                optionLabels[i] = optionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                int capturedIndex = i;
                optionButtons[i].onClick.AddListener(() => HandleOptionClick(capturedIndex));
                optionButtons[i].gameObject.SetActive(false);
            }

            selectionLabel = CreateText(transform, "Selection", new Vector2(0f, -324f),
                new Vector2(900f, 48f), 25f, FontStyles.Normal, string.Empty);
            selectionLabel.color = new Color32(67, 78, 65, 255);
            selectionLabel.gameObject.SetActive(false);

            pauseButton = CreateButton(transform, "Pause Button", new Vector2(-135f, -397f),
                new Vector2(220f, 58f), "暂停", 27f);
            pauseButton.onClick.AddListener(() => onPause?.Invoke());
            exitButton = CreateButton(transform, "Exit Button", new Vector2(135f, -397f),
                new Vector2(220f, 58f), "退出练习", 27f);
            exitButton.onClick.AddListener(() => onExit?.Invoke());

            BuildPauseOverlay(onResume, onExit);

            AIInvisibleWatermark watermark = gameObject.AddComponent<AIInvisibleWatermark>();
            watermark.EnsureWatermark();
            gameObject.SetActive(false);
            return true;
        }

        public void Show(Transform playerCamera, float viewingDistance, float heightOffset)
        {
            PlaceOnce(playerCamera, viewingDistance, heightOffset);
            gameObject.SetActive(true);
            SetPaused(false);
        }

        public void Hide()
        {
            optionSelected = null;
            gameObject.SetActive(false);
        }

        public void SetReading(
            string phase,
            string text,
            string context,
            bool showExampleLabel,
            CBTSupportLevel support)
        {
            phaseLabel.text = phase ?? string.Empty;
            bodyLabel.text = text ?? string.Empty;
            contextLabel.text = context ?? string.Empty;
            contextLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(context));
            exampleLabel.gameObject.SetActive(showExampleLabel);

            bool enhanced = support == CBTSupportLevel.Enhanced;
            readingBand.color = enhanced
                ? new Color(0.47f, 0.62f, 0.42f, 0.22f)
                : new Color(0.47f, 0.62f, 0.42f, 0.08f);
            bodyLabel.fontStyle = enhanced ? FontStyles.Bold : FontStyles.Normal;
            bodyLabel.fontSizeMax = enhanced ? 43f : 40f;
        }

        public void ShowOptions(
            IReadOnlyList<CBTSessionConfig.Choice> choices,
            string selectedId,
            Action<string> onSelected)
        {
            optionsVisible = true;
            optionSelected = onSelected;
            int count = choices == null ? 0 : Mathf.Min(choices.Count, optionButtons.Length);
            for (int i = 0; i < optionButtons.Length; i++)
            {
                bool active = i < count;
                optionButtons[i].gameObject.SetActive(active);
                optionButtons[i].interactable = active;
                optionIds[i] = active ? choices[i].id : string.Empty;
                if (!active) continue;

                string prefix = GetChoicePrefix(choices[i].id, i);
                optionLabels[i].text = prefix + choices[i].text;
            }
            selectionLabel.gameObject.SetActive(true);
            SetSelectedOption(selectedId, choices);
        }

        public void SetSelectedOption(
            string selectedId,
            IReadOnlyList<CBTSessionConfig.Choice> choices)
        {
            string selectedText = string.Empty;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (!optionButtons[i].gameObject.activeSelf) continue;
                bool selected = string.Equals(optionIds[i], selectedId, StringComparison.Ordinal);
                ApplySelectionVisual(optionButtons[i], selected);
                if (selected && choices != null && i < choices.Count)
                    selectedText = choices[i].text;
            }
            selectionLabel.text = string.IsNullOrEmpty(selectedText)
                ? "当前选择：尚未选择"
                : "当前选择：" + selectedText;
        }

        public void HideOptions()
        {
            optionsVisible = false;
            optionSelected = null;
            foreach (Button button in optionButtons)
            {
                button.interactable = false;
                button.gameObject.SetActive(false);
            }
            selectionLabel.gameObject.SetActive(false);
        }

        public void SetPaused(bool paused)
        {
            if (pauseOverlay != null) pauseOverlay.SetActive(paused);
            if (pauseButton != null) pauseButton.interactable = !paused;
            if (exitButton != null) exitButton.interactable = !paused;
            foreach (Button button in optionButtons)
                button.interactable = !paused && optionsVisible;
        }

        private void HandleOptionClick(int index)
        {
            if (index < 0 || index >= optionIds.Length || string.IsNullOrEmpty(optionIds[index]))
                return;
            optionSelected?.Invoke(optionIds[index]);
        }

        private void BuildPauseOverlay(Action onResume, Action onExit)
        {
            pauseOverlay = new GameObject("Pause Overlay");
            pauseOverlay.transform.SetParent(transform, false);
            RectTransform overlayRect = pauseOverlay.AddComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.sizeDelta = Vector2.zero;
            Image overlay = pauseOverlay.AddComponent<Image>();
            overlay.color = new Color(0.09f, 0.11f, 0.1f, 0.94f);

            TextMeshProUGUI paused = CreateText(pauseOverlay.transform, "Paused Label", new Vector2(0f, 90f),
                new Vector2(500f, 80f), 44f, FontStyles.Bold, "练习已暂停");
            paused.color = Color.white;
            Button resume = CreateButton(pauseOverlay.transform, "Resume Button", new Vector2(0f, -20f),
                new Vector2(320f, 70f), "继续", 31f);
            resume.onClick.AddListener(() => onResume?.Invoke());
            Button leave = CreateButton(pauseOverlay.transform, "Pause Exit Button", new Vector2(0f, -115f),
                new Vector2(320f, 70f), "退出练习", 31f);
            leave.onClick.AddListener(() => onExit?.Invoke());
            pauseOverlay.SetActive(false);
        }

        private TextMeshProUGUI CreateText(
            Transform parent,
            string objectName,
            Vector2 position,
            Vector2 size,
            float fontSize,
            FontStyles style,
            string value)
        {
            GameObject textObject = new GameObject(objectName);
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            TextMeshProUGUI label = textObject.AddComponent<TextMeshProUGUI>();
            label.font = runtimeFont;
            label.text = value;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = InkColor;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = true;
            label.raycastTarget = false;
            return label;
        }

        private Button CreateButton(
            Transform parent,
            string objectName,
            Vector2 position,
            Vector2 size,
            string text,
            float fontSize)
        {
            GameObject buttonObject = new GameObject(objectName);
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = buttonObject.AddComponent<Image>();
            image.color = ButtonColor;
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = new Color32(225, 232, 220, 255);
            colors.pressedColor = new Color32(190, 205, 184, 255);
            colors.selectedColor = ButtonColor;
            button.colors = colors;

            TextMeshProUGUI label = CreateText(buttonObject.transform, "Label", Vector2.zero,
                size - new Vector2(40f, 10f), fontSize, FontStyles.Normal, text);
            label.enableAutoSizing = true;
            label.fontSizeMin = 21f;
            label.fontSizeMax = fontSize;
            return button;
        }

        private static void ApplySelectionVisual(Button button, bool selected)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = selected ? SelectedColor : ButtonColor;
            colors.selectedColor = colors.normalColor;
            colors.highlightedColor = selected
                ? new Color32(185, 204, 177, 255)
                : new Color32(225, 232, 220, 255);
            colors.pressedColor = selected
                ? new Color32(169, 192, 160, 255)
                : new Color32(190, 205, 184, 255);
            button.colors = colors;
            button.targetGraphic.color = colors.normalColor;
        }

        private static string GetChoicePrefix(string id, int index)
        {
            if (id == "A" || id == "B" || id == "C" || id == "D") return id + ".  ";
            if (id == "NO_FIT") return string.Empty;
            return (index + 1) + ".  ";
        }

        private void PlaceOnce(Transform playerCamera, float distance, float heightOffset)
        {
            Vector3 forward = Vector3.ProjectOnPlane(playerCamera.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            transform.position = playerCamera.position + forward * Mathf.Max(1.5f, distance) +
                Vector3.up * heightOffset;
            // World-space UI faces the XR ray with its forward axis along the viewing direction.
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }
            if (eventSystem.GetComponent<XRUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<XRUIInputModule>();
        }

        private void OnDestroy()
        {
            if (runtimeFont == null) return;
            foreach (Texture2D texture in runtimeFont.atlasTextures)
                if (texture != null) Destroy(texture);
            if (runtimeFont.material != null) Destroy(runtimeFont.material);
            Destroy(runtimeFont);
        }
    }
}
