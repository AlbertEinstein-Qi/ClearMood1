using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement; // 必须引用：用于切换场景

public class DoorTransition : MonoBehaviour
{
    [Header("UI 设置")]
    public CanvasGroup fadeCanvasGroup; // 拖入你的黑色 Panel
    public float fadeDuration = 2.0f;   // 淡入黑屏需要多久

    [Header("手部模型 (用于隐藏)")]
    // 这是一个数组，你可以把你所有的手部模型（左手、右手）都拖进来
    public Renderer[] handRenderers;

    [Header("场景跳转")]
    public string nextSceneName = "Scene4"; // 也就是你的场景4的名字

    private bool hasTriggered = false;

    // 当有物体进入触发器时调用
    private void OnTriggerEnter(Collider other)
    {
        // 防止重复触发
        if (hasTriggered) return;

        // 检测进入的是不是玩家
        // 请确保你的 XR Origin 物体上的 Tag 是 "Player"
        if (other.CompareTag("Player"))
        {
            hasTriggered = true;
            StartCoroutine(TransitionSequence());
        }
    }

    IEnumerator TransitionSequence()
    {
        Debug.Log("进入传送门，开始黑屏...");

        // 1. 开始黑屏淡入 (Alpha 从 0 变到 1)
        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            // 计算进度
            float progress = timer / fadeDuration;

            // 改变黑屏透明度
            if (fadeCanvasGroup != null)
                fadeCanvasGroup.alpha = Mathf.Lerp(0, 1, progress);

            yield return null;
        }

        // 确保完全变黑
        if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = 1;

        // 2. 屏幕全黑后，立刻隐藏双手
        // 这样做是为了防止加载新场景前的一瞬间，手部模型因为光照变化产生闪烁
        foreach (var hand in handRenderers)
        {
            if (hand != null) hand.enabled = false;
        }

        // 3. 加载下一个场景
        Debug.Log("加载场景: " + nextSceneName);
        SceneManager.LoadScene(nextSceneName);
    }
}