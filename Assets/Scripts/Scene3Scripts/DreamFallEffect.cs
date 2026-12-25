using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit; // 引用XR组件
using UnityEngine.UI; // 用于Canvas Group的底层Image，实现闪烁（如果需要）

public class DreamFallEffect : MonoBehaviour
{
    [Header("核心组件")]
    public CharacterController characterController; // 拖入 XR Origin 上的 Character Controller
    public Transform cameraHead;                      // 拖入 Main Camera

    [Header("落地震动设置")]
    public float minFallDuration = 0.5f; // 触发震动的最短坠落时间
    public float shakeDuration = 0.4f;   // 震动持续时间
    public float shakeIntensity = 0.1f;  // 震动强度 (建议 0.05 ~ 0.2)

    private bool wasFalling = false;
    private float fallStartTime;
    private Vector3 originalCameraLocalPos;

    void Start()
    {
        // 缓存 Main Camera 的局部初始位置，用于震动后的复位
        if (cameraHead)
        {
            originalCameraLocalPos = cameraHead.localPosition;
        }
    }

    void Update()
    {
        if (characterController == null) return;

        bool isGrounded = characterController.isGrounded;
        float yVelocity = characterController.velocity.y;

        // 1. 正在坠落（不在地上且速度向下）
        if (!isGrounded && yVelocity < -0.5f)
        {
            if (!wasFalling)
            {
                fallStartTime = Time.time; // 记录开始坠落时间
            }
            wasFalling = true;

            // 【音效建议】可以在这里触发一个渐强的“风声”或“气流声”
        }
        // 2. 刚刚落地
        else if (isGrounded && wasFalling)
        {
            wasFalling = false;
            float fallDuration = Time.time - fallStartTime;

            // 只有当坠落时间超过阈值时才触发落地效果
            if (fallDuration >= minFallDuration)
            {
                StartCoroutine(HandleDreamLanding(fallDuration));
            }

            // 【音效建议】在这里停止风声，并播放一个低沉的“落地闷响”
        }
    }

    // 落地处理协程
    IEnumerator HandleDreamLanding(float fallDuration)
    {
        float elapsed = 0.0f;

        // 震动强度与坠落时间挂钩 (落得越高，震得越厉害)
        // 使用 Mathf.Clamp 限制最大震动强度，防止过度震动
        float currentIntensity = Mathf.Clamp(shakeIntensity * fallDuration, 0.01f, 0.25f);

        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;

            // 计算震动幅度：使用 1 - percentComplete 的方式让震动逐渐衰减
            float percentComplete = elapsed / shakeDuration;
            float damper = 1.0f - Mathf.Clamp01(percentComplete);

            // 随机生成一个偏移向量
            Vector3 shakeVector = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f)
            ) * currentIntensity * damper;

            // 将偏移应用到 Main Camera 的局部坐标上
            cameraHead.localPosition = originalCameraLocalPos + shakeVector;

            yield return null;
        }

        cameraHead.localPosition = originalCameraLocalPos; // 确保相机位置复位
    }
}