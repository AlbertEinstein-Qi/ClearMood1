using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class sceneloader : MonoBehaviour
{
    public static sceneloader Instance { get; private set; }

    [Header("淡入淡出")]
    public float fadeInDuration = 0.5f;
    public float fadeOutDuration = 0.5f;
    public Color fadeColor = new Color(0f, 0f, 0f, 1f);
    public float waitAfterLoad = 0.4f;

    [Header("文字")]
    public string loadingText = "Loading...";
    public int fontSize = 36;
    public Color textColor = Color.white;

    private Image fadeImage;
    private Text loadingTextComp;
    private bool isLoading = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        CreateUI();
    }

    void CreateUI()
    {
        GameObject canvasObj = new GameObject("LoadingCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject bgObj = new GameObject("FadeBG");
        bgObj.transform.SetParent(canvasObj.transform, false);
        fadeImage = bgObj.AddComponent<Image>();
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        StretchToFill(bgObj.GetComponent<RectTransform>());

        GameObject textObj = new GameObject("LoadingText");
        textObj.transform.SetParent(canvasObj.transform, false);
        loadingTextComp = textObj.AddComponent<Text>();
        loadingTextComp.text = loadingText;
        loadingTextComp.fontSize = fontSize;
        loadingTextComp.alignment = TextAnchor.MiddleCenter;
        loadingTextComp.color = new Color(textColor.r, textColor.g, textColor.b, 0f);
        loadingTextComp.raycastTarget = false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font != null) loadingTextComp.font = font;

        StretchToFill(textObj.GetComponent<RectTransform>());
    }

    void StretchToFill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void LoadScene(string sceneName)
    {
        if (Instance == null)
        {
            GameObject obj = new GameObject("SceneLoader");
            obj.AddComponent<sceneloader>();
        }
        Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        if (isLoading) yield break;
        isLoading = true;

        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / fadeInDuration);
            fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, a);
            loadingTextComp.color = new Color(textColor.r, textColor.g, textColor.b, a);
            yield return null;
        }
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 1f);
        loadingTextComp.color = new Color(textColor.r, textColor.g, textColor.b, 1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone) yield return null;

        yield return new WaitForSeconds(waitAfterLoad);

        t = 0f;
        while (t < fadeOutDuration)
        {
            t += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(t / fadeOutDuration);
            fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, a);
            loadingTextComp.color = new Color(textColor.r, textColor.g, textColor.b, a);
            yield return null;
        }
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        loadingTextComp.color = new Color(textColor.r, textColor.g, textColor.b, 0f);

        isLoading = false;
    }
}
