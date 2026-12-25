using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using ClearMood.STAI;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ExamQuestionController : MonoBehaviour
{
    [Header("Runtime UI")]
    public bool buildUIOnStart = true;
    public Transform playerCamera;
    public Transform deskAnchor;
    public GameObject tabletopPaper;
    public Font chineseSourceFont;

    [Header("Exam Settings")]
    public float timeLimit = 90f;
    public bool allowRetryAfterWrongAnswer = true;
    public float retryDelay = 1.0f;
    public float paperClickDistance = 1.8f;
    public float controllerStallMin = 1.0f;
    public float controllerStallMax = 2.0f;
    public float systemDelay = 3.0f;

    [Header("Completion Teleport")]
    public Transform xrOrigin;
    public Transform teleportAnchorMinus1;
    public Transform teleportAnchorMinus2;

    [Header("Post-VAS1 State Anxiety Questionnaire")]
    public STAIQuestionnaireController postVAS1STAI;
    public string ExperimentSessionId { get; private set; } = System.Guid.NewGuid().ToString("N");
    private bool postVAS1STAICompleted;
    private bool staiResumeButtonCreated;
    private TeleportationProvider[] lockedTeleportProviders;
    private bool[] teleportProviderEnabledStates;

    [Header("UI Text")]
    [TextArea] public string promptText = "请在90秒内完成全部题目。\n使用射线指向选项并按下扳机确认。";
    [TextArea] public string questionText = "第1题：答案似乎就在眼前，但究竟是哪一个？";
    public string[] optionTexts = new string[]
    {
        "A. ________",
        "B. ________",
        "C. ________",
        "D. ________"
    };

    [Header("Optional Manual UI References")]
    public Canvas examCanvas;
    public Canvas menuCanvas;
    public Canvas wrongAnswerCanvas;
    public Canvas vasCanvas;
    [Header("Initial VAS-0 Position")]
    [Tooltip("VAS-0 uses the Start Menu UI world height when assigned; this position supplies X/Z and the fallback height.")]
    public Vector3 initialVASPosition = new Vector3(0.32f, 1.09f, 4.43f);
    private Vector3 originalVASPosition;
    private bool hasOriginalVASPosition;
    public TextMeshProUGUI timerLabel;
    public TextMeshProUGUI promptLabel;
    public TextMeshProUGUI questionLabel;
    public Button[] optionButtons;

    [Header("Anxiety Link")]
    public Environment_control environmentControl;
    [Range(0f, 1f)] public float wrongAnswerEmotion = 0.1f;
    [Range(0f, 1f)] public float timeoutEmotion = 0.0f;

    private float remainingTime;
    private bool examFinished;
    private bool waitingForRetry;
    private bool examStarted;
    private bool paperReady;
    private int currentQuestionIndex;
    private bool hasExamCanvasBasePosition;
    private Vector3 examCanvasBasePosition;
    private bool scenePaperSearchCompleted;
    private bool paperInteractionReady;
    private bool teleportButtonCreated;
    private TMP_FontAsset runtimeChineseFont;
    private ClearMood.FourPointAnxietyOptions vasOptions;
    private double vasShownAt;
    private TextMeshProUGUI vasStageLabel;
    private Button vasConfirmButton;
    private VASStage currentVASStage;
    private bool t0Completed;
    private bool t1Completed;

    public float T0AnxietyVAS { get; private set; } = -1f;
    public float T1AnxietyVAS { get; private set; } = -1f;

    private enum VASStage { None, T0, T1 }

    private readonly string[] questionBank = new string[]
    {
        "第1题：答案似乎就在眼前，但究竟是哪一个？",
        "第2题：请选择最合适的词语填入空白。",
        "第3题：时间正在流逝，请选择一个方向。"
    };

    private readonly string[,] optionBank = new string[,]
    {
        { "A. 13", "B. 31", "C. 103", "D. 301" },
        { "A. 总是", "B. 从不", "C. 也许", "D. 都不是" },
        { "A. 左", "B. 右", "C. 中间", "D. 跳过" }
    };

    void Start()
    {
        if (postVAS1STAI != null)
        {
            postVAS1STAI.OnCompleted.AddListener(CompletePostVAS1STAI);
            postVAS1STAI.OnCancelled.AddListener(OnPostVAS1STAICancelled);
        }
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        if (environmentControl == null)
            environmentControl = FindObjectOfType<Environment_control>();

        InitializeChineseFont();

        EnsureEventSystemExists();

        BuildRuntimeMenuUI();

        if (buildUIOnStart && examCanvas == null)
            BuildRuntimeExamUI();

        if (wrongAnswerCanvas == null)
            BuildWrongAnswerUI();

        BuildRuntimeVASUI();

        EnsureInvisibleWatermarks();

        EnsureTabletopPaperExists();

        CacheRuntimeReferences();
        CaptureExamCanvasBasePosition();
        BindMenuButtons();
        BindOptionButtons();
        LocalizeExistingUI();

        SetCanvasActive(examCanvas, false);
        SetCanvasActive(wrongAnswerCanvas, false);
        SetCanvasActive(menuCanvas, false);
        ShowVAS(VASStage.T0);

        if (tabletopPaper != null)
            tabletopPaper.SetActive(false);
    }

    public void ResumeAfterHall()
    {
        enabled = true;
        if (vasOptions != null) ShowVAS(VASStage.T0);
    }

    void Update()
    {
        if (!examStarted)
            return;

        if (examFinished || waitingForRetry)
            return;

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            TimeOut();
        }

        UpdateTimerText();
    }

    public void StartExamFromMenu()
    {
        if (!t0Completed)
        {
            ShowVAS(VASStage.T0);
            return;
        }

        SetCanvasActive(menuCanvas, false);

        EnsureTabletopPaperExists();

        if (tabletopPaper != null)
            tabletopPaper.SetActive(true);

        paperReady = true;
        examStarted = false;
        examFinished = false;
        waitingForRetry = false;

        SetCanvasActive(examCanvas, false);
        SetCanvasActive(wrongAnswerCanvas, false);
    }

    public void BeginExamFromPaper()
    {
        if (!paperReady || examStarted || tabletopPaper == null)
            return;

        if (playerCamera != null && Vector3.Distance(playerCamera.position, tabletopPaper.transform.position) > paperClickDistance)
            return;

        if (examCanvas == null)
        {
            BuildRuntimeExamUI();
            CacheRuntimeReferences();
            BindOptionButtons();
        }

        SetCanvasActive(wrongAnswerCanvas, false);

        SetCanvasActive(examCanvas, true);
        tabletopPaper.SetActive(false);
        examStarted = true;
        BeginExam();
    }

    public void ExitExperience()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void BeginExam()
    {
        remainingTime = timeLimit;
        examFinished = false;
        waitingForRetry = false;
        currentQuestionIndex = 0;

        ShowQuestion(currentQuestionIndex);

        UpdateTimerText();
    }

    public void ChooseWrongAnswer(int optionIndex)
    {
        if (examFinished || waitingForRetry)
            return;

        if (environmentControl != null)
            environmentControl.emotionalIndex = Mathf.Clamp01(wrongAnswerEmotion + currentQuestionIndex * 0.2f + Random.Range(0f, 0.15f));

        PlayWrongAnswerHaptics();

        ShowWrongAnswerUI();

        if (allowRetryAfterWrongAnswer)
        {
            StartCoroutine(WrongAnswerRetryRoutine());
        }
        else
        {
            examFinished = true;
            SetButtonsInteractable(false);
            if (promptLabel != null)
                promptLabel.text = "回答错误。\n请重新检查你的选择。";
        }
    }

    private System.Collections.IEnumerator WrongAnswerRetryRoutine()
    {
        waitingForRetry = true;
        SetButtonsInteractable(false);

        if (promptLabel != null)
            promptLabel.text = "回答错误。\n手柄反馈出现波动……";

        yield return StartCoroutine(SimulateControllerAndSystemDelays());

        if (!examFinished)
        {
            SetCanvasActive(wrongAnswerCanvas, false);

            currentQuestionIndex++;
            if (currentQuestionIndex >= questionBank.Length)
            {
                FinishAllQuestionsWrong();
            }
            else
            {
                waitingForRetry = false;
                ShowQuestion(currentQuestionIndex);
            }
        }
    }

    private void FinishAllQuestionsWrong()
    {
        examFinished = true;
        waitingForRetry = false;
        SetButtonsInteractable(false);

        if (promptLabel != null)
            promptLabel.text = "答题已完成。\n请先完成第二次焦虑评分。";

        if (questionLabel != null)
        {
            questionLabel.text = "答题结束";
            questionLabel.color = Color.red;
            questionLabel.fontSize = 58;
        }

        ShowVAS(VASStage.T1);
    }

    private System.Collections.IEnumerator SimulateControllerAndSystemDelays()
    {
        XRRayInteractor[] rayInteractors = FindObjectsOfType<XRRayInteractor>();
        for (int i = 0; i < 1; i++)
        {
            SetRayInteractorsEnabled(rayInteractors, false);
            if (promptLabel != null)
                promptLabel.text = "回答错误。\n手柄暂时无响应……";
            yield return new WaitForSeconds(Random.Range(controllerStallMin, controllerStallMax));
            SetRayInteractorsEnabled(rayInteractors, true);
        }

        for (int i = 0; i < 2; i++)
        {
            if (promptLabel != null)
                promptLabel.text = "系统响应延迟…… " + (i + 1) + "/2";
            yield return new WaitForSeconds(systemDelay);
        }
    }

    private void SetRayInteractorsEnabled(XRRayInteractor[] rayInteractors, bool enabled)
    {
        if (rayInteractors == null)
            return;

        foreach (XRRayInteractor ray in rayInteractors)
        {
            if (ray != null)
                ray.enabled = enabled;
        }
    }

    private void CreateCompletionTeleportButton()
    {
        if (teleportButtonCreated || examCanvas == null)
            return;

        Button button = CreateMenuButton(examCanvas.transform, "Teleport Anchor -1 Button", "进入疗愈场景", new Vector2(0f, -235f));
        button.onClick.AddListener(TeleportToAnchorMinus2);
        teleportButtonCreated = true;
    }

    private void BindTeleportAnchorMinus1()
    {
        if (teleportAnchorMinus1 == null)
            teleportAnchorMinus1 = FindTeleportAnchor("Teleport Anchor -1", "Teleport Anchor (1)", "Teleport Anchor");
        if (teleportAnchorMinus2 == null)
            teleportAnchorMinus2 = FindTeleportAnchor("Teleport Anchor -2", "Teleport Anchor (2)");

        if (teleportAnchorMinus1 == null)
            return;

        XRSimpleInteractable interactable = teleportAnchorMinus1.GetComponent<XRSimpleInteractable>();
        if (interactable == null)
            interactable = teleportAnchorMinus1.gameObject.AddComponent<XRSimpleInteractable>();
        interactable.selectEntered.RemoveListener(OnTeleportAnchorMinus1Selected);
        interactable.selectEntered.AddListener(OnTeleportAnchorMinus1Selected);
    }

    private Transform FindTeleportAnchor(string primaryName, string alternateName, string fallbackName = null)
    {
        GameObject found = GameObject.Find(primaryName);
        if (found == null && !string.IsNullOrEmpty(alternateName))
            found = GameObject.Find(alternateName);
        if (found == null && !string.IsNullOrEmpty(fallbackName))
            found = GameObject.Find(fallbackName);
        return found != null ? found.transform : null;
    }

    private void OnTeleportAnchorMinus1Selected(SelectEnterEventArgs args)
    {
        TeleportToAnchorMinus2();
    }

    public void TeleportToAnchorMinus2()
    {
        if (!t1Completed)
        {
            ShowVAS(VASStage.T1);
            return;
        }

        if (postVAS1STAI != null && !postVAS1STAICompleted)
        {
            ShowPostVAS1STAI();
            return;
        }

        if (teleportAnchorMinus2 == null)
            teleportAnchorMinus2 = FindTeleportAnchor("Teleport Anchor -2", "Teleport Anchor (2)");
        if (xrOrigin == null)
        {
            GameObject originObject = GameObject.Find("XR Origin (XR Rig)");
            if (originObject == null)
                originObject = GameObject.Find("XR Origin");
            if (originObject != null)
                xrOrigin = originObject.transform;
        }

        if (teleportAnchorMinus2 == null || xrOrigin == null)
            return;

        Transform cameraTransform = playerCamera != null ? playerCamera : Camera.main != null ? Camera.main.transform : null;
        Vector3 cameraOffset = cameraTransform != null ? cameraTransform.position - xrOrigin.position : Vector3.zero;
        xrOrigin.position = teleportAnchorMinus2.position - new Vector3(cameraOffset.x, 0f, cameraOffset.z);
        xrOrigin.rotation = Quaternion.Euler(0f, teleportAnchorMinus2.eulerAngles.y, 0f);
        SetCanvasActive(examCanvas, false);
    }

    private void TimeOut()
    {
        examFinished = true;
        waitingForRetry = false;
        SetButtonsInteractable(false);

        if (environmentControl != null)
            environmentControl.emotionalIndex = timeoutEmotion;

        if (promptLabel != null)
            promptLabel.text = "答题时间结束。\n请完成第二次焦虑评分。";

        UpdateTimerText();
        ShowVAS(VASStage.T1);
    }

    private void UpdateTimerText()
    {
        if (timerLabel != null)
            timerLabel.text = "剩余时间：" + Mathf.CeilToInt(remainingTime) + "秒  |  题目 " + Mathf.Clamp(currentQuestionIndex + 1, 1, questionBank.Length) + "/" + questionBank.Length;
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (optionButtons == null)
            return;

        foreach (Button button in optionButtons)
        {
            if (button != null)
                button.interactable = interactable;
        }
    }

    private void SetCanvasActive(Canvas canvas, bool active)
    {
        if (canvas != null)
            canvas.gameObject.SetActive(active);
    }

    private void ShowQuestion(int questionIndex)
    {
        waitingForRetry = false;

        if (promptLabel != null)
            promptLabel.text = promptText + "\n试卷编号：" + Random.Range(1000, 9999);

        if (questionLabel != null)
            questionLabel.text = questionBank[Mathf.Clamp(questionIndex, 0, questionBank.Length - 1)];

        if (examCanvas != null && hasExamCanvasBasePosition)
            examCanvas.transform.position = examCanvasBasePosition;

        if (optionButtons != null)
        {
            int[] order = new int[] { 0, 1, 2, 3 };
            for (int i = 0; i < order.Length; i++)
            {
                int swapIndex = Random.Range(i, order.Length);
                int temp = order[i];
                order[i] = order[swapIndex];
                order[swapIndex] = temp;
            }

            for (int i = 0; i < optionButtons.Length; i++)
            {
                int optionIndex = i;
                Button button = optionButtons[i];
                if (button == null)
                    continue;

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => ChooseWrongAnswer(optionIndex));
                button.interactable = true;

                TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                    label.text = optionBank[Mathf.Clamp(questionIndex, 0, questionBank.Length - 1), order[i]];
            }
        }

        UpdateTimerText();
    }

    private void CaptureExamCanvasBasePosition()
    {
        if (examCanvas == null || hasExamCanvasBasePosition)
            return;

        examCanvasBasePosition = examCanvas.transform.position;
        hasExamCanvasBasePosition = true;
    }

    private void InitializeChineseFont()
    {
        if (chineseSourceFont == null || runtimeChineseFont != null)
            return;

        runtimeChineseFont = TMP_FontAsset.CreateFontAsset(chineseSourceFont);
        if (runtimeChineseFont == null)
        {
            Debug.LogError("无法创建中文 TMP 字体资源。", this);
            return;
        }

        runtimeChineseFont.name = "考试界面中文字体（运行时）";
        runtimeChineseFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
    }

    private void ApplyChineseFont(TextMeshProUGUI label)
    {
        if (label != null && runtimeChineseFont != null)
            label.font = runtimeChineseFont;
    }

    private void LocalizeExistingUI()
    {
        if (menuCanvas != null)
        {
            SetLabel(menuCanvas.transform, "Title", "考试任务");
            SetLabel(menuCanvas.transform, "Instruction", "完成焦虑评分后，点击开始并前往试卷。\n使用射线和扳机进行选择。" );
            SetButtonLabel(menuCanvas.transform, "Start Button", "开始");
            SetButtonLabel(menuCanvas.transform, "Exit Button", "退出");
        }

        if (timerLabel != null) timerLabel.text = "剩余时间：90秒";
        if (promptLabel != null) promptLabel.text = promptText;
        if (questionLabel != null) questionLabel.text = questionText;

        if (optionButtons != null)
        {
            for (int i = 0; i < optionButtons.Length; i++)
            {
                TextMeshProUGUI label = optionButtons[i] != null ? optionButtons[i].GetComponentInChildren<TextMeshProUGUI>(true) : null;
                if (label != null)
                    label.text = optionTexts != null && i < optionTexts.Length ? optionTexts[i] : "____";
            }
        }

        foreach (TextMeshProUGUI label in GetComponentsInChildren<TextMeshProUGUI>(true))
            ApplyChineseFont(label);

        EnsureQuestionReadability();
    }

    private void SetLabel(Transform root, string objectName, string value)
    {
        TextMeshProUGUI label = FindTMP(root, objectName);
        if (label != null)
            label.text = value;
    }

    private void SetButtonLabel(Transform root, string buttonName, string value)
    {
        Transform button = root.Find(buttonName);
        TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        if (label != null)
            label.text = value;
    }

    private void EnsureQuestionReadability()
    {
        if (questionLabel == null)
            return;

        questionLabel.fontSize = 42f;
        questionLabel.fontStyle = FontStyles.Bold;
        questionLabel.color = new Color(0.06f, 0.07f, 0.08f, 1f);
        questionLabel.outlineColor = new Color32(255, 255, 255, 220);
        questionLabel.outlineWidth = 0.12f;
        questionLabel.enableWordWrapping = true;
        questionLabel.raycastTarget = false;
        questionLabel.rectTransform.sizeDelta = new Vector2(810f, 105f);

        Transform existing = questionLabel.transform.parent.Find("Question Background");
        if (existing == null)
        {
            GameObject backgroundObject = new GameObject("Question Background");
            backgroundObject.transform.SetParent(questionLabel.transform.parent, false);
            RectTransform rect = backgroundObject.AddComponent<RectTransform>();
            rect.anchoredPosition = questionLabel.rectTransform.anchoredPosition;
            rect.sizeDelta = new Vector2(840f, 118f);
            Image image = backgroundObject.AddComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.9f);
            image.raycastTarget = false;
            backgroundObject.transform.SetSiblingIndex(questionLabel.transform.GetSiblingIndex());
        }
        questionLabel.transform.SetAsLastSibling();
    }

    private void PlayWrongAnswerHaptics()
    {
        foreach (XRBaseController controller in FindObjectsOfType<XRBaseController>())
        {
            if (controller != null && controller.isActiveAndEnabled)
                controller.SendHapticImpulse(0.55f, 0.18f);
        }
    }

    private void BuildRuntimeVASUI()
    {
        if (vasCanvas != null)
            return;

        GameObject root = new GameObject("焦虑 VAS 评分 UI");
        root.transform.SetParent(transform, false);
        vasCanvas = root.AddComponent<Canvas>();
        vasCanvas.renderMode = RenderMode.WorldSpace;
        vasCanvas.worldCamera = Camera.main;
        root.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 16f;
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform canvasRect = root.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(900f, 520f);
        root.transform.localScale = Vector3.one * 0.0015f;
        PlaceCanvas(root.transform);

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.96f, 0.94f, 0.88f, 0.98f);

        vasStageLabel = CreateTMP(root.transform, "VAS Stage", new Vector2(0f, 190f), new Vector2(780f, 55f), 30, new Color(0.25f, 0.32f, 0.24f, 1f), "T0 · 考试前");
        TextMeshProUGUI question = CreateTMP(root.transform, "VAS Question", new Vector2(0f, 115f), new Vector2(820f, 75f), 40, Color.black, "此时此刻，你感到多大程度的焦虑？");
        question.fontStyle = FontStyles.Bold;

        vasOptions = new ClearMood.FourPointAnxietyOptions(root.transform, question.font,
            new Vector2(0f, -38f), () =>
            {
                if (vasConfirmButton == null) return;
                vasConfirmButton.interactable = vasOptions != null && vasOptions.HasResponse;
                vasConfirmButton.GetComponentInChildren<TextMeshProUGUI>().text = "确认";
            });

        vasConfirmButton = CreateMenuButton(root.transform, "VAS Confirm Button", "确认", new Vector2(0f, -210f));
        vasConfirmButton.onClick.AddListener(ConfirmVAS);
        vasConfirmButton.interactable = false;
        EnsureInvisibleWatermark(vasCanvas);
        SetCanvasActive(vasCanvas, false);
    }



    private void ShowVAS(VASStage stage)
    {
        if (stage == VASStage.T0 && t0Completed)
            return;
        if (stage == VASStage.T1 && t1Completed)
            return;
        if (vasCanvas == null)
            BuildRuntimeVASUI();

        currentVASStage = stage;
        if (!hasOriginalVASPosition)
        {
            originalVASPosition = vasCanvas.transform.position;
            hasOriginalVASPosition = true;
        }
        Vector3 position = stage == VASStage.T0 ? initialVASPosition : originalVASPosition;
        if (stage == VASStage.T0 && menuCanvas != null)
            position.y = menuCanvas.transform.position.y;
        vasCanvas.transform.position = position;
        vasOptions.ResetSelection();
        vasShownAt = Time.realtimeSinceStartupAsDouble;
        vasStageLabel.text = stage == VASStage.T0 ? "T0 · 考试前" : "T1 · 考试后";
        SetCanvasActive(menuCanvas, false);
        SetCanvasActive(examCanvas, false);
        SetCanvasActive(wrongAnswerCanvas, false);
        SetCanvasActive(vasCanvas, true);
    }

    private void ConfirmVAS()
    {
        if (currentVASStage == VASStage.None || vasOptions == null || !vasOptions.HasResponse ||
            !vasCanvas.gameObject.activeInHierarchy) return;
        int value = vasOptions.Value;
        if (!VASPolarBridgeLogger.RecordFourPoint(currentVASStage.ToString(), value,
            ExperimentSessionId, Time.realtimeSinceStartupAsDouble - vasShownAt))
        {
            vasConfirmButton.GetComponentInChildren<TextMeshProUGUI>().text = "保存失败，重试";
            return;
        }
        vasOptions.SetInteractable(false);
        vasConfirmButton.interactable = false;
        if (currentVASStage == VASStage.T0)
        {
            T0AnxietyVAS = value;
            t0Completed = true;
            SetCanvasActive(vasCanvas, false);
            SetCanvasActive(menuCanvas, true);
            Debug.Log("T0 四点焦虑评分：" + T0AnxietyVAS, this);
        }
        else if (currentVASStage == VASStage.T1)
        {
            T1AnxietyVAS = value;
            t1Completed = true;
            SetCanvasActive(vasCanvas, false);
            Debug.Log("T1 四点焦虑评分：" + T1AnxietyVAS, this);
            currentVASStage = VASStage.None;
            if (postVAS1STAI != null) ShowPostVAS1STAI();
            else CompletePostVAS1STAI();
        }
        currentVASStage = VASStage.None;
    }

    public void ShowPostVAS1STAI()
    {
        if (!t1Completed || postVAS1STAI == null || postVAS1STAICompleted) return;
        LockQuestionnaireTeleport();
        SetCanvasActive(menuCanvas, false);
        SetCanvasActive(examCanvas, false);
        SetCanvasActive(wrongAnswerCanvas, false);
        SetCanvasActive(vasCanvas, false);
        postVAS1STAI.BeginAfterVAS1(ExperimentSessionId, T1AnxietyVAS,
            ClearMood.FourPointAnxietyOptions.InstrumentVersion);
    }

    private void CompletePostVAS1STAI()
    {
        if (postVAS1STAI != null && !postVAS1STAI.IsCompleted) return;
        if (postVAS1STAICompleted) return;
        postVAS1STAICompleted = true;
        RestoreQuestionnaireTeleport();
        SetCanvasActive(examCanvas, true);
        if (promptLabel != null) promptLabel.text = "感受记录已完成。\n现在可以进入疗愈场景。";
        Transform resumeButton = examCanvas != null ? examCanvas.transform.Find("Resume STAI Button") : null;
        if (resumeButton != null) resumeButton.gameObject.SetActive(false);
        CreateCompletionTeleportButton();
        BindTeleportAnchorMinus1();
    }

    private void OnPostVAS1STAICancelled()
    {
        if (!isActiveAndEnabled || postVAS1STAICompleted) return;
        SetCanvasActive(examCanvas, true);
        if (promptLabel != null) promptLabel.text = "问卷已退出，已有记录已保留。";
        if (!staiResumeButtonCreated && examCanvas != null)
        {
            CreateMenuButton(examCanvas.transform, "Resume STAI Button", "重新填写", new Vector2(0f, -235f))
                .onClick.AddListener(ShowPostVAS1STAI);
            staiResumeButtonCreated = true;
        }
    }

    private void LockQuestionnaireTeleport()
    {
        if (lockedTeleportProviders != null) return;
        lockedTeleportProviders = FindObjectsOfType<TeleportationProvider>(true);
        teleportProviderEnabledStates = new bool[lockedTeleportProviders.Length];
        for (int i = 0; i < lockedTeleportProviders.Length; i++)
        {
            teleportProviderEnabledStates[i] = lockedTeleportProviders[i].enabled;
            lockedTeleportProviders[i].enabled = false;
        }
    }

    private void RestoreQuestionnaireTeleport()
    {
        if (lockedTeleportProviders == null) return;
        for (int i = 0; i < lockedTeleportProviders.Length; i++)
            if (lockedTeleportProviders[i] != null)
                lockedTeleportProviders[i].enabled = teleportProviderEnabledStates[i];
        lockedTeleportProviders = null;
        teleportProviderEnabledStates = null;
    }

    private void OnDestroy()
    {
        if (postVAS1STAI != null)
        {
            postVAS1STAI.OnCompleted.RemoveListener(CompletePostVAS1STAI);
            postVAS1STAI.OnCancelled.RemoveListener(OnPostVAS1STAICancelled);
        }
        RestoreQuestionnaireTeleport();
    }

    private void BuildRuntimeMenuUI()
    {
        if (menuCanvas != null)
            return;

        GameObject root = new GameObject("Start Menu UI");
        root.transform.SetParent(transform, false);

        menuCanvas = root.AddComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.WorldSpace;
        menuCanvas.worldCamera = Camera.main;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform canvasRect = root.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(800f, 500f);
        root.transform.localScale = Vector3.one * 0.0018f;
        EnsureInvisibleWatermark(menuCanvas);

        PlaceCanvas(root.transform);

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.96f, 0.92f, 0.82f, 0.97f);

        CreateTMP(root.transform, "Title", new Vector2(0f, 130f), new Vector2(680f, 90f), 48, Color.black, "考试任务");
        CreateTMP(root.transform, "Instruction", new Vector2(0f, 50f), new Vector2(680f, 70f), 28, Color.black, "点击开始，走到试卷前，再点击高亮的试卷。\n使用射线和扳机进行选择。");

        Button startButton = CreateMenuButton(root.transform, "Start Button", "开始", new Vector2(0f, -55f));

        Button exitButton = CreateMenuButton(root.transform, "Exit Button", "退出", new Vector2(0f, -145f));

        BindMenuButtons();
    }

    private void BuildRuntimeExamUI()
    {
        GameObject root = new GameObject("Exam Paper UI");
        root.transform.SetParent(transform, false);

        examCanvas = root.AddComponent<Canvas>();
        examCanvas.renderMode = RenderMode.WorldSpace;
        examCanvas.worldCamera = Camera.main;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform canvasRect = root.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(900f, 650f);
        root.transform.localScale = Vector3.one * 0.0015f;
        EnsureInvisibleWatermark(examCanvas);

        PlaceCanvas(root.transform);

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.96f, 0.92f, 0.82f, 0.96f);

        timerLabel = CreateTMP(root.transform, "Timer", new Vector2(0f, 260f), new Vector2(760f, 70f), 42, new Color(0.65f, 0.05f, 0.04f, 1f), "剩余时间：90秒");
        promptLabel = CreateTMP(root.transform, "Prompt", new Vector2(0f, 165f), new Vector2(780f, 95f), 34, Color.black, promptText);
        questionLabel = CreateTMP(root.transform, "Question", new Vector2(0f, 55f), new Vector2(780f, 70f), 32, Color.black, questionText);

        optionButtons = new Button[4];
        float startY = -60f;
        for (int i = 0; i < optionButtons.Length; i++)
        {
            optionButtons[i] = CreateOptionButton(root.transform, i, new Vector2(0f, startY - i * 82f));
        }

        BindOptionButtons();
    }

    private void BuildGeneratedTabletopPaper()
    {
        GameObject root = new GameObject("Clickable Highlighted Exam Paper");
        root.transform.SetParent(transform, false);
        tabletopPaper = root;

        if (deskAnchor != null)
        {
            root.transform.position = deskAnchor.position + deskAnchor.forward * 0.05f + Vector3.up * 0.035f;
            root.transform.rotation = deskAnchor.rotation;
        }
        else if (playerCamera != null)
        {
            root.transform.position = playerCamera.position + playerCamera.forward * 1.05f + Vector3.down * 0.55f;
            root.transform.rotation = Quaternion.Euler(0f, playerCamera.eulerAngles.y, 0f);
        }
        else
        {
            root.transform.position = new Vector3(0f, 0.75f, 1.0f);
            root.transform.rotation = Quaternion.identity;
        }

        GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "Paper Body";
        paper.transform.SetParent(root.transform, false);
        paper.transform.localScale = new Vector3(0.48f, 0.012f, 0.68f);
        paper.transform.localPosition = Vector3.zero;

        ApplyPaperMaterialHighlight(paper);

        XRSimpleInteractable interactable = paper.AddComponent<XRSimpleInteractable>();
        interactable.selectEntered.AddListener(_ => BeginExamFromPaper());

        GameObject labelCanvasObject = new GameObject("Paper Label Canvas");
        labelCanvasObject.transform.SetParent(root.transform, false);
        labelCanvasObject.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        labelCanvasObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        labelCanvasObject.transform.localScale = Vector3.one * 0.001f;

        Canvas labelCanvas = labelCanvasObject.AddComponent<Canvas>();
        labelCanvas.renderMode = RenderMode.WorldSpace;
        labelCanvas.worldCamera = Camera.main;

        RectTransform rect = labelCanvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(420f, 560f);
        labelCanvasObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 10f;
        EnsureInvisibleWatermark(labelCanvas);

        CreateTMP(labelCanvasObject.transform, "Paper Text", new Vector2(0f, 90f), new Vector2(360f, 200f), 34, Color.black, "考试试卷\n\n点击开始答题");
        CreateTMP(labelCanvasObject.transform, "Paper Hint", new Vector2(0f, -130f), new Vector2(360f, 120f), 24, new Color(0.25f, 0.1f, 0.05f, 1f), "限时90秒\n共3题");
    }

    private bool EnsureTabletopPaperExists()
    {
        if (tabletopPaper != null)
        {
            SetupPaperInteractionAndHighlight();
            return true;
        }

        if (!scenePaperSearchCompleted)
        {
            scenePaperSearchCompleted = true;
            if (FindExistingScenePaper())
            {
                SetupPaperInteractionAndHighlight();
                return true;
            }
        }

        if (tabletopPaper == null)
            BuildGeneratedTabletopPaper();

        SetupPaperInteractionAndHighlight();
        return tabletopPaper != null;
    }

    private bool FindExistingScenePaper()
    {
        GameObject asciiNamePaper = GameObject.Find("试卷 (2)");
        if (asciiNamePaper != null)
        {
            tabletopPaper = asciiNamePaper;
            return true;
        }

        GameObject fullWidthNamePaper = GameObject.Find("试卷（2）");
        if (fullWidthNamePaper != null)
        {
            tabletopPaper = fullWidthNamePaper;
            return true;
        }

        GameObject gsPlat = GameObject.Find("GSPlat");
        if (gsPlat != null)
        {
            Transform[] children = gsPlat.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == "试卷 (2)" || child.name == "试卷（2）")
                {
                    tabletopPaper = child.gameObject;
                    return true;
                }
            }
        }

        return false;
    }

    private void SetupPaperInteractionAndHighlight()
    {
        if (tabletopPaper == null)
            return;

        if (paperInteractionReady)
            return;

        Collider collider = tabletopPaper.GetComponent<Collider>();
        if (collider == null)
        {
            BoxCollider boxCollider = tabletopPaper.AddComponent<BoxCollider>();
            Renderer renderer = tabletopPaper.GetComponent<Renderer>();
            if (renderer != null)
            {
                Bounds localBounds = TransformBoundsToLocal(tabletopPaper.transform, renderer.bounds);
                boxCollider.center = localBounds.center;
                boxCollider.size = localBounds.size;
            }
            collider = boxCollider;
        }

        XRSimpleInteractable interactable = tabletopPaper.GetComponent<XRSimpleInteractable>();
        if (interactable == null)
            interactable = tabletopPaper.AddComponent<XRSimpleInteractable>();

        interactable.selectEntered.RemoveAllListeners();
        interactable.selectEntered.AddListener(_ => BeginExamFromPaper());

        RemoveRuntimePaperHighlight(tabletopPaper.transform);
        ApplyPaperMaterialHighlight(tabletopPaper);

        paperInteractionReady = true;
    }

    private void RemoveRuntimePaperHighlight(Transform paper)
    {
        if (paper == null)
            return;

        Transform highlight = paper.Find("Runtime Paper Highlight");
        if (highlight != null)
            Destroy(highlight.gameObject);
    }

    private void ApplyPaperMaterialHighlight(GameObject paperObject)
    {
        Renderer renderer = paperObject != null ? paperObject.GetComponent<Renderer>() : null;
        if (renderer == null)
            return;

        Material material = renderer.material;
        material.color = new Color(1f, 0.94f, 0.68f, 1f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", new Color(0.55f, 0.38f, 0.08f, 1f));
    }

    private Bounds TransformBoundsToLocal(Transform target, Bounds worldBounds)
    {
        Vector3 min = worldBounds.min;
        Vector3 max = worldBounds.max;
        Vector3[] points = new Vector3[]
        {
            new Vector3(min.x, min.y, min.z),
            new Vector3(min.x, min.y, max.z),
            new Vector3(min.x, max.y, min.z),
            new Vector3(min.x, max.y, max.z),
            new Vector3(max.x, min.y, min.z),
            new Vector3(max.x, min.y, max.z),
            new Vector3(max.x, max.y, min.z),
            new Vector3(max.x, max.y, max.z)
        };

        Bounds localBounds = new Bounds(target.InverseTransformPoint(points[0]), Vector3.zero);
        for (int i = 1; i < points.Length; i++)
            localBounds.Encapsulate(target.InverseTransformPoint(points[i]));

        return localBounds;
    }

    private void BuildWrongAnswerUI()
    {
        GameObject root = new GameObject("Wrong Answer UI");
        root.transform.SetParent(transform, false);

        wrongAnswerCanvas = root.AddComponent<Canvas>();
        wrongAnswerCanvas.renderMode = RenderMode.WorldSpace;
        wrongAnswerCanvas.worldCamera = Camera.main;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 10f;
        root.AddComponent<GraphicRaycaster>();
        root.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform canvasRect = root.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(620f, 260f);
        root.transform.localScale = Vector3.one * 0.0015f;
        EnsureInvisibleWatermark(wrongAnswerCanvas);

        PlaceCanvas(root.transform);
        root.transform.position += Vector3.up * 0.12f;

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);

        CreateTMP(root.transform, "Wrong Title", new Vector2(0f, 45f), new Vector2(540f, 80f), 42, new Color(0.65f, 0.05f, 0.04f, 1f), "回答错误");
        CreateTMP(root.transform, "Wrong Message", new Vector2(0f, -45f), new Vector2(540f, 90f), 30, Color.black, "该选项不正确。\n请重新选择。");

        root.SetActive(false);
    }

    private void PlaceCanvas(Transform canvasTransform)
    {
        if (deskAnchor != null)
        {
            canvasTransform.position = deskAnchor.position + deskAnchor.forward * 0.08f + Vector3.up * 0.08f;
            canvasTransform.rotation = deskAnchor.rotation * Quaternion.Euler(65f, 0f, 0f);
            return;
        }

        if (playerCamera != null)
        {
            canvasTransform.position = playerCamera.position + playerCamera.forward * 1.15f + Vector3.down * 0.15f;
            Vector3 lookDirection = canvasTransform.position - playerCamera.position;
            canvasTransform.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
            return;
        }

        canvasTransform.position = new Vector3(0f, 1.2f, 1.2f);
        canvasTransform.rotation = Quaternion.identity;
    }

    private TextMeshProUGUI CreateTMP(Transform parent, string name, Vector2 anchoredPosition, Vector2 size, int fontSize, Color color, string text)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        ApplyChineseFont(label);
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = true;

        return label;
    }

    private Button CreateOptionButton(Transform parent, int index, Vector2 anchoredPosition)
    {
        GameObject go = new GameObject("Option " + (char)('A' + index));
        go.transform.SetParent(parent, false);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(700f, 62f);

        Image image = go.AddComponent<Image>();
        image.color = new Color(1.0f, 0.98f, 0.92f, 0.98f);

        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1.0f, 0.98f, 0.92f, 0.98f);
        colors.highlightedColor = new Color(1f, 0.88f, 0.55f, 1f);
        colors.pressedColor = new Color(0.95f, 0.72f, 0.42f, 1f);
        colors.disabledColor = new Color(0.75f, 0.70f, 0.62f, 0.75f);
        button.colors = colors;

        TextMeshProUGUI label = CreateTMP(go.transform, "Label", Vector2.zero, new Vector2(660f, 56f), 30, Color.black,
            optionTexts != null && index < optionTexts.Length ? optionTexts[index] : "____");
        label.alignment = TextAlignmentOptions.MidlineLeft;

        return button;
    }

    private Button CreateMenuButton(Transform parent, string name, string labelText, Vector2 anchoredPosition)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = new Vector2(360f, 70f);

        Image image = go.AddComponent<Image>();
        image.color = new Color(1.0f, 0.98f, 0.92f, 0.98f);

        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(1.0f, 0.98f, 0.92f, 0.98f);
        colors.highlightedColor = new Color(1f, 0.88f, 0.55f, 1f);
        colors.pressedColor = new Color(0.95f, 0.72f, 0.42f, 1f);
        colors.disabledColor = new Color(0.75f, 0.70f, 0.62f, 0.75f);
        button.colors = colors;

        CreateTMP(go.transform, "Label", Vector2.zero, new Vector2(330f, 60f), 34, Color.black, labelText);

        return button;
    }

    private void CacheRuntimeReferences()
    {
        if (timerLabel == null && examCanvas != null)
            timerLabel = FindTMP(examCanvas.transform, "Timer");
        if (promptLabel == null && examCanvas != null)
            promptLabel = FindTMP(examCanvas.transform, "Prompt");
        if (questionLabel == null && examCanvas != null)
            questionLabel = FindTMP(examCanvas.transform, "Question");

        if ((optionButtons == null || optionButtons.Length == 0) && examCanvas != null)
        {
            optionButtons = new Button[4];
            for (int i = 0; i < optionButtons.Length; i++)
            {
                Transform option = examCanvas.transform.Find("Option " + (char)('A' + i));
                if (option != null)
                    optionButtons[i] = option.GetComponent<Button>();
            }
        }
    }

    private TextMeshProUGUI FindTMP(Transform root, string name)
    {
        foreach (TextMeshProUGUI label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (label.name == name)
                return label;
        }

        return null;
    }

    private void BindMenuButtons()
    {
        if (menuCanvas == null)
            return;

        Button[] buttons = menuCanvas.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            if (button.name == "Start Button")
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(StartExamFromMenu);
                button.interactable = true;
            }
            else if (button.name == "Exit Button")
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(ExitExperience);
                button.interactable = true;
            }
        }
    }

    private void BindOptionButtons()
    {
        if (optionButtons == null)
            return;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            int index = i;
            Button button = optionButtons[i];
            if (button == null)
                continue;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => ChooseWrongAnswer(index));
        }
    }

    private void ShowWrongAnswerUI()
    {
        if (wrongAnswerCanvas == null)
            BuildWrongAnswerUI();

        EnsureInvisibleWatermark(wrongAnswerCanvas);
        SetCanvasActive(wrongAnswerCanvas, true);
    }

    private void EnsureInvisibleWatermarks()
    {
        EnsureInvisibleWatermark(menuCanvas);
        EnsureInvisibleWatermark(examCanvas);
        EnsureInvisibleWatermark(wrongAnswerCanvas);
    }

    private void EnsureInvisibleWatermark(Canvas canvas)
    {
        if (canvas == null)
            return;

        AIInvisibleWatermark watermark = canvas.GetComponent<AIInvisibleWatermark>();
        if (watermark == null)
            watermark = canvas.gameObject.AddComponent<AIInvisibleWatermark>();

        watermark.EnsureWatermark();
    }

    private void EnsureEventSystemExists()
    {
        EventSystem eventSystem = FindObjectOfType<EventSystem>();
        if (eventSystem != null)
        {
            if (eventSystem.GetComponent<XRUIInputModule>() == null)
                eventSystem.gameObject.AddComponent<XRUIInputModule>();
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<XRUIInputModule>();
    }
}
