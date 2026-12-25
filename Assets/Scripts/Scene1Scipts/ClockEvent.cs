using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;
using UnityEngine.SceneManagement; // <<< 新增：用于场景切换

public class ClockEvent : MonoBehaviour
{
    [Header("UI 引用 (把场景里的拖进来)")]
    public TextMeshProUGUI subtitleText;
    public CanvasGroup fadeCanvasGroup;

    [Header("闹钟音效引用")]
    public AudioSource clockSound;

    [Header("剧情设置")]
    [TextArea] public string[] endingLines;
    public float timePerLine = 3.0f;

    [Header("加速设置")] // <<< 新增：加速相关的变量
    public float targetSpeedMultiplier = -50f; // 目标速度乘数（-50 代表倒流速度加快50倍）
    public float accelerationDuration = 5.0f; // 达到目标速度所需时间

    [Header("场景切换")] // <<< 新增：场景切换变量
    public string nextSceneName = "Scene2"; // 目标场景名称

    private XRGrabInteractable grabInteractable;
    private ReverseClockAnim clockAnim; // <<< 新增：引用时钟动画脚本
    private bool isTriggered = false;

    void Start()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        clockAnim = GetComponent<ReverseClockAnim>(); // <<< 新增：获取时钟动画脚本

        if (grabInteractable != null)
            grabInteractable.selectEntered.AddListener(OnPickUp);
    }

    void OnPickUp(SelectEnterEventArgs args)
    {
        if (isTriggered) return;
        isTriggered = true;

        // 让闹钟“黏在手上”，不需要删任何组件
        Transform handTransform = args.interactorObject.transform;
        transform.SetParent(handTransform);

        // 禁止后续的交互，等同于“锁定”
        grabInteractable.interactionLayers = 0;

        if (clockSound != null)
        {
            clockSound.Stop();
        }

        StartCoroutine(AccelerateClock());
        StartCoroutine(PlayEndingSequence());
    }


    // <<< 新增协程：平滑加速时钟速度 >>>
    IEnumerator AccelerateClock()
    {
        if (clockAnim == null) yield break;

        float startSpeed = clockAnim.timeSpeed; // 获取初始速度（默认为 -1.0f）
        float targetSpeed = targetSpeedMultiplier;
        float timer = 0f;

        while (timer < accelerationDuration)
        {
            timer += Time.deltaTime;
            // 使用 Lerp 平滑插值 timeSpeed
            clockAnim.timeSpeed = Mathf.Lerp(startSpeed, targetSpeed, timer / accelerationDuration);
            yield return null;
        }
        clockAnim.timeSpeed = targetSpeed; // 确保最终达到目标速度
    }

    IEnumerator PlayEndingSequence()
    {
        // 播放字幕
        foreach (string line in endingLines)
        {
            subtitleText.text = line;
            yield return new WaitForSeconds(timePerLine);
        }

        subtitleText.text = "";

        // --- 3. 黑屏淡出 ---
        yield return StartCoroutine(FadeOut());

        // --- 4. 场景切换 ---
        // 确保目标场景已在 Build Settings 中添加
        SceneManager.LoadScene(nextSceneName); // <<< 切换到 Scene3
    }

    // 淡出变黑的协程
    IEnumerator FadeOut()
    {
        float duration = 2.0f;
        float timer = 0f;
        while (timer < duration)
        {
            timer += Time.deltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(0, 1, timer / duration);
            yield return null;
        }
        fadeCanvasGroup.alpha = 1;
    }

    void OnDestroy()
    {
        if (grabInteractable != null)
            grabInteractable.selectEntered.RemoveListener(OnPickUp);
    }
}
