using UnityEngine;

public class ReverseClockAnim : MonoBehaviour
{
    [Header("指针绑定")]
    public Transform hourHand;   // 时针
    public Transform minuteHand; // 分针
    public Transform secondHand; // 秒针

    [Header("时间流速")]
    // 1.0 代表正常速度，-1.0 代表倒流，-60 代表倒流速度快60倍
    public float timeSpeed = -1.0f;

    void Update()
    {
        // 现实时间每秒流逝的度数：
        // 秒针：每秒 6度 (360/60)
        // 分针：每秒 0.1度 (6/60)
        // 时针：每秒 0.0083度 (360/12/60/60)

        float dt = Time.deltaTime * timeSpeed;

        if (secondHand) secondHand.Rotate(6f * dt, 0, 0); // X 轴
        if (minuteHand) minuteHand.Rotate(0.1f * dt, 0, 0);
        if (hourHand) hourHand.Rotate(0.0083f * dt, 0, 0);

        // 注意：这里假设你的模型指针是绕着自身的 X轴 旋转的。
        // 如果你的模型是绕 Y轴或 X轴，请把上面的 (0, 0, ...) 改为 (0, ..., 0) 或 (..., 0, 0)
    }
}