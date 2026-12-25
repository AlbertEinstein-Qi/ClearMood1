using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ClearMood.STAI
{
    public sealed class STAIQuestionnaireView : MonoBehaviour
    {
        private TextMeshProUGUI title, progress, instructions, question;
        private TMP_FontAsset font;
        private readonly Button[] options = new Button[4];
        private readonly TextMeshProUGUI[] optionLabels = new TextMeshProUGUI[4];
        private Button previous, next, pause;
        private TextMeshProUGUI nextLabel;
        private GameObject overlay;
        private bool canGoBack, canGoNext, optionsVisible;
        private static readonly Color Ink = new Color32(31, 36, 33, 255);
        private static readonly Color Normal = new Color32(248, 249, 246, 255);
        private static readonly Color Selected = new Color32(183, 211, 172, 255);

        public void Build(Camera camera, Font sourceFont, Action<int> choose,
            Action goBack, Action goNext, Action togglePause, Action resume, Action quit)
        {
            EventSystem eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem == null) eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
            if (eventSystem.GetComponent<XRUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<XRUIInputModule>();
            foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
                if (!(module is XRUIInputModule)) module.enabled = false;

            font = TMP_FontAsset.CreateFontAsset(sourceFont, 90, 9,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048);
            font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            gameObject.AddComponent<GraphicRaycaster>();
            gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            GetComponent<RectTransform>().sizeDelta = new Vector2(1480, 1120);
            transform.localScale = Vector3.one * 0.001f;
            Image background = gameObject.AddComponent<Image>();
            background.color = new Color32(238, 242, 238, 255);
            background.raycastTarget = false;

            title = Text(transform, "Title", new Vector2(0, 480), new Vector2(1300, 110), 64);
            progress = Text(transform, "Progress", new Vector2(0, 390), new Vector2(1300, 60), 40);
            instructions = Text(transform, "Instructions", new Vector2(0, 275), new Vector2(1280, 140), 48);
            question = Text(transform, "Question", new Vector2(0, 115), new Vector2(1280, 180), 52);
            for (int i = 0; i < options.Length; i++)
            {
                int response = i + 1;
                options[i] = Button(transform, "Response " + response,
                    new Vector2(-495 + i * 330, -60), new Vector2(280, 140), "", () => choose(response));
                optionLabels[i] = options[i].GetComponentInChildren<TextMeshProUGUI>();
            }
            previous = Button(transform, "Previous", new Vector2(-210, -260),
                new Vector2(340, 120), "上一题", goBack);
            next = Button(transform, "Next", new Vector2(210, -260),
                new Vector2(340, 120), "下一题", goNext);
            nextLabel = next.GetComponentInChildren<TextMeshProUGUI>();
            pause = Button(transform, "Pause", new Vector2(-210, -440),
                new Vector2(340, 120), "暂停", togglePause);
            Button(transform, "Exit", new Vector2(210, -440), new Vector2(340, 120), "退出", quit);

            overlay = new GameObject("Pause Overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(transform, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.sizeDelta = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color32(238, 242, 238, 255);
            Text(overlay.transform, "Paused", new Vector2(0, 150), new Vector2(1000, 120), 64).text = "已暂停";
            Button(overlay.transform, "Resume", new Vector2(0, -40), new Vector2(400, 120), "继续", resume);
            Button(overlay.transform, "Exit", new Vector2(0, -230), new Vector2(400, 120), "退出", quit);
            overlay.SetActive(false);
            gameObject.SetActive(false);
        }

        public void Place(Transform camera, float distance, float verticalOffset = 0.2f)
        {
            Vector3 forward = Vector3.ProjectOnPlane(camera.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            transform.position = camera.position + forward * Mathf.Clamp(distance, 1.5f, 3f)
                + Vector3.up * Mathf.Clamp(verticalOffset, -0.3f, 1.5f);
            // XRI 2.6 tests ray direction dot graphic.forward > 0 for front-facing UI.
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            gameObject.SetActive(true);
        }

        public void ShowInstructions(string heading, string originalInstructions)
        {
            SetPaused(false);
            title.text = heading;
            progress.text = "";
            instructions.text = "";
            question.rectTransform.anchoredPosition = new Vector2(0, 170);
            question.rectTransform.sizeDelta = new Vector2(1280, 400);
            question.text = originalInstructions;
            SetOptionsVisible(false);
            canGoBack = false;
            canGoNext = true;
            nextLabel.text = "开始填写";
            ApplyNavigation();
        }

        public void ShowItem(string heading, int index, int count, STAIItem item,
            string[] labels, int response, int answered)
        {
            SetPaused(false);
            title.text = heading;
            progress.text = "第 " + (index + 1) + " / " + count + " 题 · 已答 " + answered + " 题";
            instructions.text = "";
            question.rectTransform.anchoredPosition = new Vector2(0, 170);
            question.rectTransform.sizeDelta = new Vector2(1280, 260);
            question.text = item.text;
            SetOptionsVisible(true);
            for (int i = 0; i < options.Length; i++)
            {
                optionLabels[i].text = labels[i];
                ColorBlock colors = options[i].colors;
                colors.normalColor = i + 1 == response ? Selected : Normal;
                colors.selectedColor = colors.normalColor;
                colors.highlightedColor = new Color32(211, 225, 204, 255);
                colors.pressedColor = new Color32(163, 193, 152, 255);
                options[i].colors = colors;
                options[i].targetGraphic.color = colors.normalColor;
            }
            canGoBack = index > 0;
            canGoNext = response >= 1 && response <= 4;
            nextLabel.text = index + 1 == count ? "提交" : "下一题";
            ApplyNavigation();
        }

        public void ShowError(string message)
        {
            ShowInstructions("量表暂不可用", message);
            nextLabel.text = "重试";
        }

        public void ShowAction(string heading, string message, string buttonLabel, Action action)
        {
            gameObject.SetActive(true);
            ShowInstructions(heading, message);
            previous.gameObject.SetActive(false);
            pause.gameObject.SetActive(false);
            nextLabel.text = buttonLabel;
            next.onClick.RemoveAllListeners();
            next.onClick.AddListener(() => action?.Invoke());
        }

        public void SetPaused(bool paused)
        {
            if (overlay != null) overlay.SetActive(paused);
            foreach (Button button in options) if (button != null) button.interactable = !paused && optionsVisible;
            if (previous != null) previous.interactable = !paused && canGoBack;
            if (next != null) next.interactable = !paused && canGoNext;
            if (pause != null) pause.interactable = !paused;
        }

        public void Hide()
        {
            SetOptionsVisible(false);
            gameObject.SetActive(false);
        }

        private void ApplyNavigation()
        {
            previous.interactable = canGoBack;
            next.interactable = canGoNext;
        }

        private void SetOptionsVisible(bool visible)
        {
            optionsVisible = visible;
            foreach (Button button in options)
            {
                button.interactable = visible;
                button.gameObject.SetActive(visible);
            }
        }

        private TextMeshProUGUI Text(Transform parent, string objectName, Vector2 position, Vector2 size, float fontSize)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = fontSize;
            text.enableAutoSizing = false;
            text.enableWordWrapping = true;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ink;
            text.raycastTarget = false;
            return text;
        }

        private Button Button(Transform parent, string objectName, Vector2 position, Vector2 size,
            string label, Action click)
        {
            var go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.targetGraphic.color = Normal;
            button.onClick.AddListener(() => click?.Invoke());
            Text(go.transform, "Label", Vector2.zero, size - new Vector2(24, 14), 48).text = label;
            return button;
        }

        private void OnDestroy()
        {
            if (font == null) return;
            foreach (Texture2D texture in font.atlasTextures) if (texture != null) Destroy(texture);
            if (font.material != null) Destroy(font.material);
            Destroy(font);
        }
    }
}
