using UnityEngine;

public class SimpleHUDFollow : MonoBehaviour
{
    public Transform cameraHead;  // 拖入 Main Camera
    public float distance = 2.0f; // UI 距离眼睛多远
    public float smoothSpeed = 5.0f; // 跟随的平滑程度（越小越慢/越飘，越大越紧）

    void LateUpdate()
    {
        if (cameraHead == null) return;

        // 1. 计算目标位置：在相机正前方 distance 米处
        Vector3 targetPosition = cameraHead.position + (cameraHead.forward * distance);

        // 2. 计算目标朝向：始终面向相机
        Quaternion targetRotation = Quaternion.LookRotation(transform.position - cameraHead.position);

        // 3. 平滑插值移动 (Lerp)
        // 这就是让它看起来不生硬的关键
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * smoothSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * smoothSpeed);
    }
}
