using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ClearMood.CBT
{
    [DisallowMultipleComponent]
    public sealed class CBTAnxietyVASView : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color32(244, 242, 235, 250);
        private static readonly Color InkColor = new Color32(31, 36, 33, 255);


        private TMP_FontAsset runtimeFont;
        private FourPointAnxietyOptions options;
        private TextMeshProUGUI confirmLabel;
        private Button confirmButton;

        public float Value => options != null ? options.Value : 0;
        public bool HasResponse => options != null && options.HasResponse;

        public bool Build(
            Transform playerCamera,
            Font sourceFont,
            float viewingDistance,
            float heightOffset,
            Action onConfirm)
        {
            if (playerCamera == null || sourceFont == null)
            {
                Debug.LogError(
                    "CBT anxiety VAS requires a player camera and Chinese-capable font.",
                    this);
                return false;
            }

            EnsureEventSystem();
            runtimeFont = TMP_FontAsset.CreateFontAsset(sourceFont);
            if (runtimeFont == null)
            {
                Debug.LogError("CBT anxiety VAS could not create its runtime TMP font.", this);
                return false;
            }
            runtimeFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = playerCamera.GetComponent<Camera>();
            gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 18f;
            gameObject.AddComponent<GraphicRaycaster>();
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            RectTransform rootRect = GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(900f, 520f);
            transform.localScale = Vector3.one * 0.0015f;
            PlaceOnce(playerCamera, viewingDistance, heightOffset);

            Image panel = gameObject.AddComponent<Image>();
            panel.color = PanelColor;

            TextMeshProUGUI question = CreateText(
                transform,
                "Question",
                new Vector2(0f, 155f),
                new Vector2(800f, 95f),
                40f,
                FontStyles.Bold,
                "此时此刻，你感到多大程度的焦虑？");
            question.enableAutoSizing = true;
            question.fontSizeMin = 30f;
            question.fontSizeMax = 40f;

            options = new FourPointAnxietyOptions(transform, runtimeFont,
                new Vector2(0f, -20f), RefreshConfirm);

            confirmButton = CreateButton(
                transform,
                "Confirm Button",
                new Vector2(0f, -205f),
                new Vector2(300f, 78f),
                "确认");
            confirmLabel = confirmButton.GetComponentInChildren<TextMeshProUGUI>();
            confirmButton.onClick.AddListener(() => { if (HasResponse) onConfirm?.Invoke(); });
            RefreshConfirm();

            AIInvisibleWatermark watermark = gameObject.AddComponent<AIInvisibleWatermark>();
            watermark.EnsureWatermark();
            gameObject.SetActive(false);
            return true;
        }

        public void Show(Transform playerCamera, float viewingDistance, float heightOffset)
        {
            PlaceOnce(playerCamera, viewingDistance, heightOffset);
            options.ResetSelection();
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            options?.SetInteractable(false);
            if (confirmButton != null) confirmButton.interactable = false;
            gameObject.SetActive(false);
        }

        public void SetInteractable(bool interactable)
        {
            options?.SetInteractable(interactable);
            if (confirmButton != null) confirmButton.interactable = interactable && HasResponse;
        }

        private void RefreshConfirm()
        {
            if (confirmButton == null) return;
            confirmButton.interactable = HasResponse;
            confirmLabel.text = "确认";
        }

        public void ShowSaveError()
        {
            SetInteractable(true);
            confirmLabel.text = "保存失败，重试";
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
            string text)
        {
            GameObject buttonObject = new GameObject(objectName);
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color32(255, 254, 249, 255);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = new Color32(255, 254, 249, 255);
            colors.highlightedColor = new Color32(225, 232, 220, 255);
            colors.pressedColor = new Color32(190, 205, 184, 255);
            colors.selectedColor = colors.normalColor;
            button.colors = colors;

            TextMeshProUGUI label = CreateText(
                buttonObject.transform,
                "Label",
                Vector2.zero,
                size - new Vector2(30f, 10f),
                29f,
                FontStyles.Normal,
                text);
            label.enableAutoSizing = true;
            label.fontSizeMin = 22f;
            label.fontSizeMax = 29f;
            return button;
        }

        private void PlaceOnce(Transform playerCamera, float distance, float heightOffset)
        {
            Vector3 forward = Vector3.ProjectOnPlane(playerCamera.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            transform.position = playerCamera.position + forward * Mathf.Max(1.5f, distance) +
                Vector3.up * heightOffset;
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
