using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class AIInvisibleWatermark : MonoBehaviour
{
    [TextArea]
    public string watermarkPayload = "AI_WATERMARK:environment1final:UI:2026-08-24";

    [Range(0.001f, 0.03f)]
    public float patternAlpha = 0.006f;

    public Color patternColor = Color.white;
    public int tileCount = 24;
    public Vector2 tileSize = new Vector2(2f, 2f);

    private const string WatermarkRootName = "__AI_Invisible_Watermark__";

    void Awake()
    {
        EnsureWatermark();
    }

    void OnEnable()
    {
        EnsureWatermark();
    }

    public void EnsureWatermark()
    {
        RectTransform canvasRect = GetComponent<RectTransform>();
        if (canvasRect == null)
            return;

        Transform existing = transform.Find(WatermarkRootName);
        if (existing != null)
        {
            existing.SetAsLastSibling();
            return;
        }

        GameObject root = new GameObject(WatermarkRootName);
        root.transform.SetParent(transform, false);
        root.hideFlags = HideFlags.NotEditable;

        RectTransform rootRect = root.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        CanvasGroup group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        CreateMachineReadablePayload(root.transform, canvasRect);
        CreateLowAlphaPattern(root.transform, canvasRect);
        root.transform.SetAsLastSibling();
    }

    private void CreateMachineReadablePayload(Transform parent, RectTransform canvasRect)
    {
        GameObject payloadObject = new GameObject("AI Payload");
        payloadObject.transform.SetParent(parent, false);

        RectTransform rect = payloadObject.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(8f, -8f);
        rect.sizeDelta = new Vector2(Mathf.Max(120f, canvasRect.rect.width * 0.3f), 24f);

        TextMeshProUGUI payload = payloadObject.AddComponent<TextMeshProUGUI>();
        payload.text = watermarkPayload;
        payload.fontSize = 6;
        payload.color = new Color(1f, 1f, 1f, 0f);
        payload.raycastTarget = false;
        payload.enableWordWrapping = false;
        payload.overflowMode = TextOverflowModes.Overflow;
    }

    private void CreateLowAlphaPattern(Transform parent, RectTransform canvasRect)
    {
        int safeTileCount = Mathf.Clamp(tileCount, 8, 96);
        Vector2 canvasSize = canvasRect.rect.size;
        if (canvasSize.x <= 0f || canvasSize.y <= 0f)
            canvasSize = canvasRect.sizeDelta;

        int hash = watermarkPayload.GetHashCode();
        Color color = new Color(patternColor.r, patternColor.g, patternColor.b, patternAlpha);

        for (int i = 0; i < safeTileCount; i++)
        {
            int mixed = hash ^ (i * 1103515245);
            float x = Mathf.Lerp(-canvasSize.x * 0.45f, canvasSize.x * 0.45f, ((mixed & 0xFF) + 0.5f) / 256f);
            float y = Mathf.Lerp(-canvasSize.y * 0.45f, canvasSize.y * 0.45f, (((mixed >> 8) & 0xFF) + 0.5f) / 256f);

            GameObject dot = new GameObject("AI Pattern Dot");
            dot.transform.SetParent(parent, false);

            RectTransform rect = dot.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = tileSize;

            Image image = dot.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }
    }
}
