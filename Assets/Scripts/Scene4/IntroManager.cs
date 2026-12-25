using System.Collections;
using UnityEngine;
using TMPro; // 引用 TextMeshPro

public class SceneIntroManager : MonoBehaviour
{
    [Header("UI 组件")]
    public TextMeshProUGUI subtitleText; // 拖入你的字幕 Text
    public CanvasGroup fadeCanvasGroup;  // 拖入你的黑色 Panel

    [Header("叙事设置")]
    [TextArea] public string[] storyLines; // 在 Inspector 里写台词
    public float timePerLine = 3.0f;       // 每句话显示多久
    public float fadeInDuration = 2.0f;    // 开场从黑屏变亮的时间

    void Start()
    {
        // 1. 游戏一开始，先把屏幕设为全黑
        // 这样能完美衔接 Scene 3 结尾的黑屏，不会有画面闪烁
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 1f;
        }

        // 2. 启动开场流程
        StartCoroutine(PlayIntroSequence());
    }

    IEnumerator PlayIntroSequence()
    {
        // 等待一小会儿，防止场景刚加载时的卡顿影响体验
        yield return new WaitForSeconds(0.5f);

        // 3. 淡入 (从黑 1 变透明 0)
        yield return StartCoroutine(Fade(1, 0));

        // 4. 循环播放字幕
        foreach (string line in storyLines)
        {
            subtitleText.text = line;
            yield return new WaitForSeconds(timePerLine);
        }

        // 5. 播放完毕，清空字幕
        subtitleText.text = "";
    }

    // 通用的淡入淡出逻辑
    IEnumerator Fade(float startAlpha, float endAlpha)
    {
        float timer = 0f;
        while (timer < fadeInDuration)
        {
            timer += Time.deltaTime;
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, timer / fadeInDuration);
            }
            yield return null;
        }
        // 确保最终值准确
        if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = endAlpha;
    }
}