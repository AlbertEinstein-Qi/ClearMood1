using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using TMPro;

public class ViewSwitchManager1 : MonoBehaviour
{
    [Header("核心组件")]
    public Transform xrOrigin;
    public Transform cameraHead;
    public Transform leftHandTarget;

    [Header("【新增】手部发光设置")]
    public Renderer handRenderer;
    public Renderer rightHandRenderer;
    [ColorUsage(true, true)]
    public Color targetGlowColor = new Color(0, 1, 1, 1) * 2f;

    private Material handMatInstance;
    private Color defaultEmissionColor;

    [Header("移动组件控制")]
    public ActionBasedContinuousMoveProvider moveProvider;
    public ActionBasedSnapTurnProvider turnProvider;

    [Header("位置锚点")]
    public Transform bedAnchor;
    public Transform floorAnchor;

    [Header("UI 组件")]
    public CanvasGroup fadeCanvasGroup;
    public TextMeshProUGUI subtitleText;

    [Header("叙事设置")]
    [TextArea] public string[] storyLines;
    public float timePerLine = 3.0f;

    [Header("注视设置")]
    public float lookAtThreshold = 20f;
    public float requiredTime = 3.0f;

    private float currentLookTimer = 0f;
    private bool isInBedMode = true;
    private bool isTransitioning = false;
    private bool isInteractionAllowed = false;

    void Start()
    {
        if (handRenderer != null)
        {
            handMatInstance = handRenderer.material;
            handMatInstance.EnableKeyword("_EMISSION");
            defaultEmissionColor = handMatInstance.GetColor("_EmissionColor");
        }

        fadeCanvasGroup.alpha = 1f; // 场景初始全黑
        SetBedMode();

        StartCoroutine(OpeningFadeSequence());
    }

    void SetHandVisible(bool isVisible)
    {
        if (handRenderer != null) handRenderer.enabled = isVisible;
        if (rightHandRenderer != null) rightHandRenderer.enabled = isVisible;
    }

    IEnumerator OpeningFadeSequence()
    {
        SetHandVisible(false);//开始黑屏时隐藏手。可删
        yield return StartCoroutine(Fade(1, 0));
        SetHandVisible(true);//可删
        StartCoroutine(PlayOpeningStory());
    }

    void Update()
    {
        if (isInBedMode && !isTransitioning && isInteractionAllowed)
        {
            CheckGaze();
        }
    }

    IEnumerator PlayOpeningStory()
    {
        isInteractionAllowed = false;
        foreach (string line in storyLines)
        {
            subtitleText.text = line;
            yield return new WaitForSeconds(timePerLine);
        }
        subtitleText.text = "testtesttest";
        isInteractionAllowed = true;
        subtitleText.text = "2";
    }

    void CheckGaze()
    {
        Vector3 directionToHand = (leftHandTarget.position - cameraHead.position).normalized;
        float angle = Vector3.Angle(cameraHead.forward, directionToHand);

        if (angle < lookAtThreshold)
        {
            currentLookTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(currentLookTimer / requiredTime);
            UpdateHandGlow(progress);

            if (subtitleText) subtitleText.text = $"and then I leave the bed...";

            if (currentLookTimer >= requiredTime)
            {
                StartCoroutine(SwitchToFloorSequence());
            }
        }
        else
        {
            currentLookTimer = 0f;
            UpdateHandGlow(0f);

            if (isInteractionAllowed) subtitleText.text = "I reach out my left hand and gaze at it";
        }
    }

    void UpdateHandGlow(float progress)
    {
        if (handMatInstance == null) return;

        Color currentColor = Color.Lerp(defaultEmissionColor, targetGlowColor, progress);
        handMatInstance.SetColor("_EmissionColor", currentColor);
    }

    void SetBedMode()
    {
        isInBedMode = true;
        if (moveProvider) moveProvider.enabled = false;
        if (turnProvider) turnProvider.enabled = false;
        TeleportTo(bedAnchor);
    }

    void TeleportTo(Transform target)
    {
        CharacterController characterController = xrOrigin.GetComponent<CharacterController>();

        if (characterController != null)
        {
            characterController.enabled = false;
        }

        xrOrigin.position = target.position;
        float rotationDiff = target.eulerAngles.y - cameraHead.eulerAngles.y;
        xrOrigin.Rotate(0, rotationDiff, 0);

        if (characterController != null)
        {
            characterController.enabled = true;
        }
    }

    void SetFreeMode()
    {
        isInBedMode = false;
        if (moveProvider) moveProvider.enabled = true;
        if (turnProvider) turnProvider.enabled = true;
    }

    IEnumerator SwitchToFloorSequence()
    {
        isTransitioning = true;
        subtitleText.text = "";
        UpdateHandGlow(0f);

        yield return StartCoroutine(Fade(0, 1));
        SetHandVisible(false);
        TeleportTo(floorAnchor);
        SetFreeMode();
        yield return new WaitForSeconds(0.8f);
        SetHandVisible(true);
        yield return StartCoroutine(Fade(1, 0));
        isTransitioning = false;
    }

    IEnumerator Fade(float startAlpha, float endAlpha)
    {
        float elapsedTime = 0f;
        while (elapsedTime < 1.0f)
        {
            elapsedTime += Time.deltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, elapsedTime);
            yield return null;
        }
        fadeCanvasGroup.alpha = endAlpha;
    }
}
