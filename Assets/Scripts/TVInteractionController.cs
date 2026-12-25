
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class TVInteractionController : MonoBehaviour
{
    [Header("--- 电视设置 ---")]
    [Tooltip("电视屏幕的模型渲染器")]
    public Renderer tvScreenRenderer;

    [Tooltip("电视开启时的发光颜色")]
    [ColorUsage(true, true)]
    public Color emissionColor = new Color(0.8f, 0.8f, 0.8f, 1f);

    [Header("--- 字幕设置 ---")]
    public GameObject subtitleCanvas; // 字幕的Canvas对象
    public TextMeshProUGUI subtitleText; // 字幕文本组件
    [TextArea] public string messageContent = "这里是可编辑的字幕内容..."; // 可编辑的字幕

    [Header("--- 按钮动画设置 ---")]
    public Transform buttonTop; // 按钮的可移动部分
    public float pressDepth = 0.02f;
    public float returnSpeed = 10f;

    [Header("--- 渐变与冷却设置 ---")]
    [Tooltip("屏幕和字幕从亮到灭或从灭到亮所需的时间")]
    public float fadeDuration = 1.0f;
    [Tooltip("两次按键触发之间的最短间隔（秒），防止连击")]
    public float cooldownDuration = 0.5f;

    // --- 内部状态变量 ---
    private bool isTvOn = false;
    private Material screenMat;
    private Vector3 initialButtonPos;

    // 冷却控制
    private float lastToggleTime;

    // 屏幕渐变控制变量
    private Color offColor = Color.black;
    private Color fadeStartColor;
    private Color fadeTargetColor;

    // 字幕渐变控制变量 (NEW)
    private float fadeStartAlpha;
    private float fadeTargetAlpha;
    private Color initialSubtitleColor; // 用于保存字幕的RGB颜色
    private float fadeStartTime;

    void Start()
    {
        // 1. 获取材质实例并设置 Emission 属性
        if (tvScreenRenderer != null)
        {
            screenMat = tvScreenRenderer.material;
            screenMat.EnableKeyword("_EMISSION");
        }

        // 2. 记录按钮初始位置
        if (buttonTop != null)
        {
            initialButtonPos = buttonTop.localPosition;
        }

        // 3. 初始化字幕颜色和状态
        if (subtitleText != null)
        {
            initialSubtitleColor = subtitleText.color; // 存储RGB颜色
            initialSubtitleColor.a = 0f; // 初始透明度设为0
            subtitleText.color = initialSubtitleColor;
        }

        // 4. 初始化屏幕颜色状态
        fadeStartColor = offColor;
        fadeTargetColor = offColor;
        screenMat.SetColor("_EmissionColor", offColor);

        // 5. 确保 Canvas 在初始是关闭的，避免穿帮
        if (subtitleCanvas != null)
            subtitleCanvas.SetActive(false);
    }

    void Update()
    {
        // 1. 按钮的平滑回弹动画 
        if (buttonTop != null)
        {
            buttonTop.localPosition = Vector3.Lerp(buttonTop.localPosition, initialButtonPos, Time.deltaTime * returnSpeed);
        }

        // 2. 渐变逻辑核心
        float elapsed = Time.time - fadeStartTime;
        // t 是 0 到 1 之间的过渡百分比，当超过 fadeDuration 后保持在 1
        float t = Mathf.Clamp01(elapsed / fadeDuration);

        if (screenMat != null)
        {
            // 屏幕颜色渐变
            Color currentEmissionColor = Color.Lerp(fadeStartColor, fadeTargetColor, t);
            screenMat.SetColor("_EmissionColor", currentEmissionColor);
        }

        // 字幕透明度渐变 (NEW)
        if (subtitleText != null)
        {
            float currentAlpha = Mathf.Lerp(fadeStartAlpha, fadeTargetAlpha, t);
            // 只更新 alpha，保持原始 RGB
            Color finalColor = initialSubtitleColor;
            finalColor.a = currentAlpha;
            subtitleText.color = finalColor;
        }

        // 3. 渐变结束后的收尾工作 (NEW)
        if (t >= 1.0f)
        {
            // 如果电视关闭，且渐变结束，则彻底禁用 Canvas
            if (!isTvOn && subtitleCanvas != null)
            {
                subtitleCanvas.SetActive(false);
            }
        }
    }

    // --- 这个方法将绑定到 XR Simple Interactable 的 Hover Entered 事件上 ---
    public void ToggleTV()
    {
        // 1. 冷却时间检查
        if (Time.time < lastToggleTime + cooldownDuration)
        {
            return;
        }
        lastToggleTime = Time.time;

        // 2. 切换开关状态
        isTvOn = !isTvOn;

        // 3. 立即启用 Canvas (如果我们要开启电视)，确保渐变可以在 Update 中进行
        if (isTvOn && subtitleCanvas != null)
        {
            // 开启时，立即显示 Canvas，让字幕从透明度0开始渐变
            subtitleCanvas.SetActive(true);
            subtitleText.text = messageContent;
        }

        // 4. 设置按钮按下的视觉效果
        if (buttonTop != null)
        {
            buttonTop.localPosition = initialButtonPos - new Vector3(0, pressDepth, 0);
        }

        // 5. 启动屏幕颜色和字幕渐变 (更新渐变参数)
        fadeStartTime = Time.time;

        // 屏幕颜色目标
        fadeStartColor = screenMat.GetColor("_EmissionColor");
        fadeTargetColor = isTvOn ? emissionColor : offColor;

        // 字幕透明度目标 (NEW)
        fadeStartAlpha = subtitleText != null ? subtitleText.color.a : 0f;
        fadeTargetAlpha = isTvOn ? 1f : 0f; // 开电视时，目标透明度为1；关电视时，目标透明度为0
    }
}