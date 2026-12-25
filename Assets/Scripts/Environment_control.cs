using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Environment_control : MonoBehaviour
{
    [Header("手部交互控制")]
    public bool enableHandEffects = false;
    public Transform leftHandTarget;
    public Transform rightHandTarget;
    public float heavyDamping = 2.0f;  // 焦虑时的移动速度（越低越重）
    public float lightDamping = 25.0f; // 放松时的移动速度（越高越灵敏）
    public Transform leftHandModel;
    public Transform rightHandModel;

    [Header("核心引用 (从左侧层级拖拽)")]
    public Volume globalVolume;
    public Camera mainCamera;       // 负责压迫感
    public Transform cameraOffset;  // 负责惊恐震动 
                                    
    public float handShakeIntensity = 0.01f; // 手部抖动系数
    public float shakeSpeed = 10f; // 震颤的频率/速度

    [Header("控制参数 (0:极度焦虑 - 1:完全放松)")]
    [Range(0f, 1f)] public float emotionalIndex = 0.5f;
    public float lerpSpeed = 1.5f;

    private WhiteBalance _wb;
    private ColorAdjustments _ca;
    private Vignette _vin;
    private DepthOfField _dof;

    private Vector3 _originalOffsetPos;
    private float _currentVal = 0.5f;
    private float _noiseTimer = 0f;


    // 内部变量用于存储真实的物理位置
    private Vector3 _leftSmoothPos;
    private Vector3 _rightSmoothPos;
    void Start()
    {
        // 抓取后处理配置
        if (globalVolume != null && globalVolume.profile != null)
        {
            globalVolume.profile.TryGet(out _wb);
            globalVolume.profile.TryGet(out _ca);
            globalVolume.profile.TryGet(out _vin);
            globalVolume.profile.TryGet(out _dof);
        }
        //else
        //{
        //    Debug.LogError("请检查是否正确拖拽了 Global Volume！");
        //}

        // 记录虚拟基线的初始位置
        if (cameraOffset != null)
        {
            _originalOffsetPos = cameraOffset.localPosition;
        }
    }

    void Update()
    {
        // 核心：线性插值平滑过滤
        _currentVal = Mathf.Lerp(_currentVal, emotionalIndex, Time.deltaTime * lerpSpeed);

        // Keep the tracked camera rig stable. Anxiety is represented through
        // environmental colour and controller/hand feedback only.
        if (cameraOffset != null)
            cameraOffset.localPosition = _originalOffsetPos;

        // 3. 视觉环境映射
        if (_wb != null) _wb.temperature.value = Mathf.Lerp(-50f, 50f, _currentVal);
        if (_ca != null) _ca.saturation.value = Mathf.Lerp(-20f, 20f, _currentVal);
        if (_vin != null) _vin.intensity.value = Mathf.Lerp(0.6f, 0f, _currentVal);
        // Do not blur world-space UI; it must remain readable in the headset.
        if (_dof != null) _dof.active = false;

        // --- 手部移动受阻逻辑 ---
        // 默认关闭，避免覆盖 XR / AutoHand 的真实手柄追踪。
        if (enableHandEffects &&
            leftHandTarget != null &&
            rightHandTarget != null &&
            leftHandModel != null &&
            rightHandModel != null)
        {
            // 计算当前手部的跟随灵敏度：0时极慢(沉重)，1时同步(轻快)
            float currentDamping = Mathf.Lerp(heavyDamping, lightDamping, _currentVal);

            _leftSmoothPos = Vector3.Lerp(_leftSmoothPos, leftHandTarget.position, Time.deltaTime * currentDamping);
            _rightSmoothPos = Vector3.Lerp(_rightSmoothPos, rightHandTarget.position, Time.deltaTime * currentDamping);

            // 2. 计算震颤位移（只有焦虑时才显著）
            // 当 Index 越接近 0，震颤越明显
            Vector3 handShake = Vector3.zero;
            if (_currentVal < 0.3f)
            {
                float currentIntensity = (0.3f - _currentVal) * handShakeIntensity;

                // 2. 累加噪声时间
                _noiseTimer += Time.deltaTime * shakeSpeed;

                // 3. 使用柏林噪声生成平滑的 XYZ 偏移
                // Mathf.PerlinNoise 返回 0-1 之间的平滑值，-0.5f 是为了让它在正负之间抖动
                float x = (Mathf.PerlinNoise(_noiseTimer, 0f) - 0.5f) * currentIntensity;
                float y = (Mathf.PerlinNoise(0f, _noiseTimer) - 0.5f) * currentIntensity;
                float z = (Mathf.PerlinNoise(_noiseTimer, _noiseTimer) - 0.5f) * currentIntensity;

                handShake = new Vector3(x, y, z);
            }

            // 3. 应用位置：平滑跟随 + 随机抖动
            // 注意：这里修改的是视觉模型的位置，不要改原始 Controller 的追踪坐标
            _leftSmoothPos = Vector3.Lerp(_leftSmoothPos, leftHandTarget.position, Time.deltaTime * currentDamping);
            _rightSmoothPos = Vector3.Lerp(_rightSmoothPos, rightHandTarget.position, Time.deltaTime * currentDamping);

            // 最终赋值给你的手部模型（或者 Controller 的子物体 Visual）
            // 这里的 transform 替换为你手部模型的引用
            leftHandModel.position = _leftSmoothPos + handShake;
            rightHandModel.position = _rightSmoothPos + handShake;

        }
    }
}
